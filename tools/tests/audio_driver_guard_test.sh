#!/usr/bin/env bash
# Fails if any .runsettings* file starts Godot without `--audio-driver Dummy`: a test run that plays sound
# would come out of the speakers (15 Dec 2026). Only `make audio`, through its private sound server, may play.
# Usage: tools/tests/audio_driver_guard_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
status=0
shopt -s nullglob
files=("$root"/tests/InEngine/.runsettings*)
[ "${#files[@]}" -gt 0 ] || { echo "no .runsettings files found"; exit 1; }
for f in "${files[@]}"; do
  if ! grep -q '<Parameters>.*--audio-driver Dummy' "$f"; then
    echo "$f: Parameters lack --audio-driver Dummy"
    status=1
  fi
done
exit "$status"
