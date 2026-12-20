#!/usr/bin/env bash
# Fails if tools/part_bench.sh stops drawing its pictures as tools/part_pictures.sh does: under xvfb-run (no window you can see), through .runsettings.frames, which
# carries `--audio-driver Dummy` (no sound; audio_driver_guard_test.sh checks that file), and with the bench's environment variables set (change 0028).
# Usage: tools/tests/part_bench_script_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
script="$root/tools/part_bench.sh"
status=0
need() {
  if ! grep -q -- "$1" "$script"; then
    echo "part_bench.sh: lacks $1"
    status=1
  fi
}
need 'xvfb-run'
need '--settings tests/InEngine/.runsettings.frames'
need 'PartBenchPicturesTest'
need 'PART_BENCH_ID'
need 'PART_BENCH_OUT'
need 'tools/part_pictures.sh'
grep -q '<Parameters>.*--audio-driver Dummy' "$root/tests/InEngine/.runsettings.frames" || { echo "tests/InEngine/.runsettings.frames lacks --audio-driver Dummy"; status=1; }
exit "$status"
