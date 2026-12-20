#!/usr/bin/env bash
# make audio (AC22, R17): checks the game's real audio path, SoundPlayer -> AudioStreamWAV -> the PulseAudio driver -> a sound server.
# It never plays to the laptop's speakers, by construction: it starts a PRIVATE PulseAudio daemon of its own (its own runtime dir and
# socket, no default.pa so no ALSA or desktop modules, one null sink and nothing else) and points Godot and parec at that socket with
# PULSE_SERVER. It refuses to start Godot unless PULSE_SERVER is that socket and the server has exactly that one sink.
# The driver scene plays a fixed test sequence (tests/InEngine/Fixtures/audio_sequence.json); parec records the null sink's monitor;
# tools/tone_check must find the sequence's tones and the click over the fan's whirr (which plays under all of it), with the log's lines
# agreeing and the beep clear of the whirr. A second run plays the whirr alone for several loops (--whirr), and tone_check --whirr must find
# it unbroken and steady. Then the self-test: the driver plays nothing (--silent) in both modes and tone_check must FAIL both, or the check
# proves nothing. Then the stalls: with the sink suspended, before the first
# sound and during it, the driver must give up with its message, and a Godot that hangs must be stopped. A missing tool FAILS the run, it is never skipped.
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
# The backstop on one Godot run: the driver gives up by itself well before this (AudioDriver.cs). Chosen, not derived: a run takes
# about 5 s, and the driver's own limits add up to under 25 s, so this leaves room for a slow start on a busy machine.
godot_limit_seconds=60
kill_after_seconds=5
timed_out=124
stalled_exit_code=5 # AudioDriver.StalledExitCode

fail() { echo "audio_test: $*" >&2; exit 1; }

for tool in pulseaudio pactl parec xvfb-run setsid timeout pgrep dotnet; do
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
driver_group=""
suspender_pid=""

cleanup() {
  stop_driver
  [ -z "$suspender_pid" ] || kill "$suspender_pid" 2>/dev/null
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

dotnet build "$root/tests/InEngine/PcShop.Game.Tests.csproj" -c Debug -nodeReuse:false -m:2 >"$out/build.log" 2>&1 || fail "the game did not build; see $out/build.log"
dotnet build "$root/tools/tone_check/PcShop.ToneCheck.csproj" -nodeReuse:false -m:2 -o "$work/tone_check" >>"$out/build.log" 2>&1 || fail "tone_check did not build; see $out/build.log"

# Waits a few seconds for a driver run's process group to be gone.
driver_gone() {
  for _ in $(seq 1 25); do
    kill -0 -- "-$driver_group" 2>/dev/null || return 0
    sleep 0.2
  done
  return 1
}

# Ends whatever is left of a driver run's process group (timeout, xvfb-run, Xvfb, Godot): asks first, then kills.
stop_driver() {
  [ -n "$driver_group" ] || return 0
  kill -TERM -- "-$driver_group" 2>/dev/null
  if ! driver_gone; then
    kill -KILL -- "-$driver_group" 2>/dev/null
    driver_gone || echo "audio_test: processes of group $driver_group would not end" >&2
  fi
  driver_group=""
}

# One recorded run of the driver: $1 is the run's name, the rest are the driver's user arguments. Returns Godot's exit code, or
# $timed_out, with a message, when it was still running after $godot_limit_seconds. Nothing it started is left running.
record() {
  local name="$1" rc
  shift
  [ "$PULSE_SERVER" = "unix:$socket" ] || fail "PULSE_SERVER changed; refusing to start Godot"
  parec -d "$sink.monitor" --latency-msec="$record_latency_msec" --file-format=wav --format=s16le --rate=44100 --channels=1 "$out/$name.wav" &
  parec_pid=$!
  # setsid gives the run a process group of its own, whose id is this pid, so stop_driver reaches Xvfb and Godot too. TMPDIR is
  # where xvfb-run keeps its files: a killed one does not remove them, and $work always goes.
  TMPDIR="$work" setsid timeout --kill-after="$kill_after_seconds" "$godot_limit_seconds" \
    xvfb-run -a "$GODOT" --path "$root/tests/InEngine" --audio-driver PulseAudio res://Support/audio_driver.tscn -- "$@" >"$out/$name.log" 2>&1 &
  driver_group=$!
  wait "$driver_group"
  rc=$?
  stop_driver
  kill -INT "$parec_pid" 2>/dev/null
  wait "$parec_pid" 2>/dev/null
  parec_pid=""
  # 124: timeout ended it; 137: it ignored that, and was killed.
  if [ "$rc" -eq 124 ] || [ "$rc" -eq 137 ]; then
    echo "audio_test: Godot was still running after $godot_limit_seconds s ($name), so it was stopped; see $out/$name.log" >&2
    return "$timed_out"
  fi
  return "$rc"
}

# A run that must succeed.
play() {
  record "$@" || fail "the driver scene exited with $? ($1); see $out/$1.log"
}

# A run that must give up by itself, with the driver's own message, because the sink takes no audio: $1 is the run's name, $2 what the
# driver must say it waited for. The caller suspends the sink.
expect_stall() {
  local rc
  record "$1"
  rc=$?
  pactl suspend-sink "$sink" 0 || fail "could not resume $sink"
  [ "$rc" -eq "$stalled_exit_code" ] || fail "a stalled sound server: the driver exited with $rc, wanted $stalled_exit_code ($1); see $out/$1.log"
  grep -Eq "AudioDriver: gave up after [0-9.]+ s waiting for $2" "$out/$1.log" || fail "a stalled sound server: the driver did not say it waited for $2; see $out/$1.log"
}

check() {
  dotnet "$work/tone_check/ToneCheckTool.dll" \
    "$root/tests/InEngine/Fixtures/audio_sequence.json" "$out/$1.wav" "$root/src/Game/assets/sounds/click.wav" "$root/src/Game/assets/sounds/fan.wav" "$out/$1.log"
}

check_whirr() {
  dotnet "$work/tone_check/ToneCheckTool.dll" --whirr "$root/src/Game/assets/sounds/fan.wav" "$out/$1.wav"
}

play sequence
check sequence || fail "the recording of the test sequence did not pass tone_check"

play silent --silent
if check silent >"$out/silent_check.log" 2>&1; then
  fail "the self-test failed: tone_check passed a run that played nothing, so it proves nothing"
fi

play whirr --whirr
check_whirr whirr || fail "the recording of the whirr alone did not pass tone_check --whirr"

play silent_whirr --whirr --silent
if check_whirr silent_whirr >"$out/silent_whirr_check.log" 2>&1; then
  fail "the self-test failed: tone_check --whirr passed a run that played nothing, so it proves nothing"
fi

pactl suspend-sink "$sink" 1 || fail "could not suspend $sink"
expect_stall stalled_lead "the sound server to take the game's audio"

rm -f "$out/stalled_beep.log" # an earlier run's log would set the suspender off at once
(
  until grep -q '^\[sound\] beep' "$out/stalled_beep.log" 2>/dev/null; do sleep 0.05; done
  pactl suspend-sink "$sink" 1
) &
suspender_pid=$!
expect_stall stalled_beep "the sound 'beep.video' to finish"
wait "$suspender_pid"
suspender_pid=""

# The backstop: a stand-in for Godot that never ends and ignores the polite signal. It notes its own pid and its Xvfb's.
cat >"$work/hung_godot" <<'HUNG'
#!/usr/bin/env bash
trap '' TERM
{ echo "$$"; pgrep -g 0 Xvfb; } >"$HUNG_PIDS"
while :; do sleep 1; done
HUNG
chmod +x "$work/hung_godot"
export HUNG_PIDS="$work/hung_pids"
GODOT="$work/hung_godot" godot_limit_seconds=3 record hung 2>"$out/hung.err"
rc=$?
[ "$rc" -eq "$timed_out" ] || fail "a hung Godot: the run returned $rc, wanted $timed_out"
grep -q "Godot was still running after 3 s (hung)" "$out/hung.err" || fail "a hung Godot: no message; see $out/hung.err"
[ "$(wc -l <"$HUNG_PIDS")" -eq 2 ] || fail "a hung Godot: the stand-in did not find its own pid and one Xvfb"
while read -r pid; do
  ! kill -0 "$pid" 2>/dev/null || fail "a hung Godot: process $pid was left running"
done <"$HUNG_PIDS"
[ -z "$(pgrep -P $$ parec)" ] || fail "a hung Godot: parec was left running"

echo "audio_test: the stalled and hung runs were stopped with their messages"
echo "audio_test: the sequence passed over the whirr, the whirr alone was steady, and a silent run failed both checks as it should"
