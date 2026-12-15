#!/usr/bin/env bash
# make audio (AC22, R17): checks the game's real audio path, SoundPlayer -> AudioStreamWAV -> the PulseAudio driver -> a sound server.
# It never plays to the laptop's speakers, by construction: it starts a PRIVATE PulseAudio daemon of its own (its own runtime dir and
# socket, no default.pa so no ALSA or desktop modules, one null sink and nothing else) and points Godot and parec at that socket with
# PULSE_SERVER. It refuses to start Godot unless PULSE_SERVER is that socket and the server has exactly that one sink.
# The driver scene plays a fixed test sequence (tests/Game/Fixtures/audio_sequence.json); parec records the null sink's monitor;
# tools/tone_check must find the sequence's tones and the click, with the log's lines agreeing. Then the self-test: the driver plays
# nothing (--silent) and tone_check must FAIL, or the check proves nothing. A missing tool FAILS the run, it is never skipped.
# Unproven on CI's runner until the first PR run: it starts the daemon the way plan.md says (pulseaudio, then a null sink).
# Heavy: run it through ~/.local/bin/heavy. Usage: tools/tests/audio_test.sh (GODOT names the Godot .NET build; make sets it)
set -uo pipefail

root="$(cd "${BASH_SOURCE[0]%/*}/../.." && pwd)"
sink=pcshop_audio_test
# parec asks for a short record latency. With PulseAudio's default record buffering the null sink runs at its 2 s maximum latency
# and renders up to 2 s ahead; Godot's stream, joining part-way through, then waited for the sink's next wake-up before any of
# its audio was played, and the game stopped mixing for over a second (0010-flaky-tone-check). Chosen, not derived: short enough
# that the sink wakes often, long enough that parec, on a busy machine, keeps up.
record_latency_msec=20

fail() { echo "audio_test: $*" >&2; exit 1; }

for tool in pulseaudio pactl parec xvfb-run dotnet; do
  command -v "$tool" >/dev/null 2>&1 || fail "'$tool' is missing: install pulseaudio, pulseaudio-utils, xvfb and the .NET SDK (tools/ci_packages.sh lists them)"
done
[ -n "${GODOT:-}" ] && [ -x "$GODOT" ] || fail "GODOT must name the Godot .NET build (make audio sets it)"

work="$(mktemp -d)"
out="$root/reports/audio"
mkdir -p "$out"
runtime="$work/run"
mkdir -p "$runtime" "$work/state"
socket="$runtime/native"
daemon_pid=""
parec_pid=""

cleanup() {
  [ -z "$parec_pid" ] || kill "$parec_pid" 2>/dev/null
  [ -z "$daemon_pid" ] || kill "$daemon_pid" 2>/dev/null
  rm -rf "$work"
}
trap cleanup EXIT

# The private daemon: -n skips default.pa, so only the modules named here are loaded.
unset PULSE_SINK PULSE_SOURCE PULSE_RUNTIME_PATH
XDG_RUNTIME_DIR="$runtime" PULSE_STATE_PATH="$work/state" PULSE_CONFIG_PATH="$work/state" \
  pulseaudio -n --daemonize=no --exit-idle-time=-1 --log-target=stderr \
  --load="module-native-protocol-unix socket=$socket auth-anonymous=1" \
  --load="module-null-sink sink_name=$sink" >"$out/pulseaudio.log" 2>&1 &
daemon_pid=$!
export PULSE_SERVER="unix:$socket"

ready=""
for _ in $(seq 1 50); do
  if pactl info >/dev/null 2>&1; then ready=yes; break; fi
  kill -0 "$daemon_pid" 2>/dev/null || fail "the private pulseaudio exited; see $out/pulseaudio.log"
  sleep 0.2
done
[ -n "$ready" ] || fail "the private pulseaudio did not answer on $socket; see $out/pulseaudio.log"

# Nothing may be reachable but the null sink.
[ "$PULSE_SERVER" = "unix:$socket" ] || fail "PULSE_SERVER is not the private socket"
sinks="$(pactl list short sinks | awk '{print $2}')"
[ "$sinks" = "$sink" ] || fail "the private server has other sinks than $sink: $sinks"

dotnet build "$root/PcShop.csproj" -c Debug -nodeReuse:false -m:2 >"$out/build.log" 2>&1 || fail "the game did not build; see $out/build.log"
dotnet build "$root/tools/tone_check/PcShop.ToneCheck.csproj" -nodeReuse:false -m:2 -o "$work/tone_check" >>"$out/build.log" 2>&1 || fail "tone_check did not build; see $out/build.log"

# One run of the driver: $1 is the run's name, the rest are the driver's user arguments.
play() {
  local name="$1"
  shift
  [ "$PULSE_SERVER" = "unix:$socket" ] || fail "PULSE_SERVER changed; refusing to start Godot"
  parec -d "$sink.monitor" --latency-msec="$record_latency_msec" --file-format=wav --format=s16le --rate=44100 --channels=1 "$out/$name.wav" &
  parec_pid=$!
  xvfb-run -a "$GODOT" --path "$root" --audio-driver PulseAudio res://tests/Game/Support/audio_driver.tscn -- "$@" >"$out/$name.log" 2>&1
  local rc=$?
  kill -INT "$parec_pid" 2>/dev/null
  wait "$parec_pid" 2>/dev/null
  parec_pid=""
  [ "$rc" -eq 0 ] || fail "the driver scene exited with $rc ($name); see $out/$name.log"
}

check() {
  dotnet "$work/tone_check/ToneCheckTool.dll" \
    "$root/tests/Game/Fixtures/audio_sequence.json" "$out/$1.wav" "$root/assets/sounds/click.wav" "$out/$1.log"
}

play sequence
check sequence || fail "the recording of the test sequence did not pass tone_check"

play silent --silent
if check silent >"$out/silent_check.log" 2>&1; then
  fail "the self-test failed: tone_check passed a run that played nothing, so it proves nothing"
fi
echo "audio_test: the sequence passed, and a silent run failed as it should"
