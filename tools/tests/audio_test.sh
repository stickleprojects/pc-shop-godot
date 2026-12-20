#!/usr/bin/env bash
# make audio (AC22, R17): checks the game's real audio path by running the in-engine tests of the Audio category
# (tests/InEngine/Audio/AudioPathTest.cs), which play, record and judge. This script does only what GdUnit4Net cannot (change 0031):
# the private PulseAudio server. It never plays to the laptop's speakers, by construction: its own runtime dir and socket, no
# default.pa so no ALSA or desktop modules, one null sink and nothing else, and Godot and parec are pointed at that socket with
# PULSE_SERVER. The suite refuses to play unless the server has exactly that sink. A missing tool FAILS the run, it is never skipped.
# Heavy: run it through ~/.local/bin/heavy. Usage: tools/tests/audio_test.sh (GODOT names the Godot .NET build; make sets it)
set -uo pipefail

root="$(cd "${BASH_SOURCE[0]%/*}/../.." && pwd)"
sink=pcshop_audio_test
# The backstop on the whole run, which takes under a minute: GdUnit4Net stops Godot when it passes. Chosen, not derived.
session_limit_msec=180000

fail() { echo "audio_test: $*" >&2; exit 1; }

for tool in pulseaudio pactl parec dotnet; do
  command -v "$tool" >/dev/null 2>&1 || fail "'$tool' is missing: install pulseaudio, pulseaudio-utils and the .NET SDK (tools/ci_packages.sh lists them)"
done
[ -n "${GODOT:-}" ] && [ -x "$GODOT" ] || fail "GODOT must name the Godot .NET build (make audio sets it)"

work="$(mktemp -d)"
out="$root/reports/audio"
mkdir -p "$out"
runtime="$work/run"
mkdir -p "$runtime" "$work/state"
socket="$runtime/native"
daemon_pid=""

cleanup() {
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
export PULSE_SERVER="unix:$socket" AUDIO_TEST_SINK="$sink" GODOT_BIN="$GODOT"

ready=""
for _ in $(seq 1 50); do
  if pactl info >/dev/null 2>&1; then ready=yes; break; fi
  kill -0 "$daemon_pid" 2>/dev/null || fail "the private pulseaudio exited; see $out/pulseaudio.log"
  sleep 0.2
done
[ -n "$ready" ] || fail "the private pulseaudio did not answer on $socket; see $out/pulseaudio.log"

project="$root/tests/InEngine/PcShop.Game.Tests.csproj"
dotnet build "$project" -c Debug -nodeReuse:false -m:2 >"$out/build.log" 2>&1 || fail "the tests did not build; see $out/build.log"
# The engine settings are given here, not in a .runsettings file: a committed file that names a real audio driver could be used
# without the private server (tools/tests/audio_driver_guard_test.sh). The headless display needs no X server.
dotnet test "$project" -c Debug --no-build --settings "$root/tests/InEngine/.runsettings" --filter "TestCategory=Audio" \
  --logger "trx;LogFileName=$out/audio.trx" --logger "console;verbosity=normal" -- \
  "GdUnit4.Parameters=--display-driver headless --audio-driver PulseAudio --verbose" \
  "RunConfiguration.TestSessionTimeout=$session_limit_msec" 2>&1 | tee "$out/test.log"
[ "${PIPESTATUS[0]}" -eq 0 ] || fail "the audio tests failed; see $out/test.log"
# A filter that matches nothing passes: it must have run tests.
grep -Eq "Passed: +[1-9]|Total tests: +[1-9]" "$out/test.log" || fail "no audio test ran; see $out/test.log"
echo "audio_test: the sequence passed over the whirr, the whirr alone was steady, a silent run failed both checks, and a stalled server was given up on"
