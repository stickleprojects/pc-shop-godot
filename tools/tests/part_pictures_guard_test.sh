#!/usr/bin/env bash
# Guard for 0030-recognisable-parts AC17: the picture script keeps its virtual display (xvfb-run, so no window is seen) and runs the frame suite with
# .runsettings.frames, whose Godot parameters keep `--audio-driver Dummy` (so no sound is heard) and no `--headless` (the frames need a real renderer).
# PICTURES_ROOT points at another tree (used by this guard's own test of itself). Usage: tools/tests/part_pictures_guard_test.sh
set -uo pipefail
root="${PICTURES_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
script="$root/tools/part_pictures.sh"
settings="$root/tests/InEngine/.runsettings.frames"
status=0
fail() { echo "$1"; status=1; }
[ -f "$script" ] || { echo "no $script"; exit 1; }
[ -f "$settings" ] || { echo "no $settings"; exit 1; }
grep -Eq '^xvfb-run .*dotnet test' "$script" || fail "$script: the test is not run under xvfb-run"
grep -q -- '--settings tests/InEngine/.runsettings.frames' "$script" || fail "$script: the test does not use .runsettings.frames"
grep -q '<Parameters>.*--audio-driver Dummy' "$settings" || fail "$settings: Parameters lack --audio-driver Dummy"
if grep -q '<Parameters>.*--headless' "$settings"; then fail "$settings: Parameters hold --headless (a frame needs a real renderer)"; fi
exit "$status"
