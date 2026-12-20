#!/usr/bin/env bash
# The flaky-test check for make audio (0010-flaky-tone-check, AC1 and AC2): runs tools/tests/audio_test.sh N times in a row and
# fails if any run fails, so a check that passes only most of the time is caught. Each run starts its own private PulseAudio
# with one null sink (audio_test.sh), so nothing reaches the speakers. A failing run's reports/audio/ is kept in
# reports/audio-repeat/<run>/ for the tests' findings and the recordings.
# Heavy: run it through ~/.local/bin/heavy, and it stops early if the shared laptop's quiet marker appears.
# Usage: tools/tests/audio_repeat.sh [N] (default 20; GODOT names the Godot .NET build, as for make audio)
set -uo pipefail

root="$(cd "${BASH_SOURCE[0]%/*}/../.." && pwd)"
runs="${1:-20}"
[[ "$runs" =~ ^[1-9][0-9]*$ ]] || { echo "audio_repeat: N must be a positive whole number, not '$runs'" >&2; exit 2; }

kept="$root/reports/audio-repeat"
rm -rf "$kept"
mkdir -p "$kept"
passed=0
failed=0
for run in $(seq 1 "$runs"); do
  if [ -n "${XDG_RUNTIME_DIR:-}" ] && [ -f "$XDG_RUNTIME_DIR/cpu-quiet" ]; then
    echo "audio_repeat: the CPU quiet marker appeared, so stopping after $((run - 1)) run(s)" >&2
    break
  fi
  if "$root/tools/tests/audio_test.sh" >"$kept/run.out" 2>&1; then
    passed=$((passed + 1))
    echo "run $run: passed ($(tail -n 1 "$kept/run.out"))"
  else
    failed=$((failed + 1))
    mkdir -p "$kept/$run"
    cp -r "$root/reports/audio/." "$kept/$run/"
    mv "$kept/run.out" "$kept/$run/run.out"
    echo "run $run: FAILED: $(grep -E '^audio_test:|Error Message|Failed [A-Z]' "$kept/$run/run.out" | tr '\n' ' ')"
  fi
done
rm -f "$kept/run.out"

echo "audio_repeat: $passed passed, $failed failed, of $((passed + failed)) run(s)"
[ "$failed" -eq 0 ] && [ "$passed" -eq "$runs" ]
