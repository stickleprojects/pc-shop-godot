#!/usr/bin/env bash
# Guard for 0021-test-speed AC18: no file in tests/Game outside tests/Game/FirstJob and tests/Game/Frames names the shipped first job file or
# ShopLoader.DefaultDataPath, so every other in-engine test runs on the fixed test job (tests/Game/Fixtures/test_job.json) and a longer
# shipped job cannot slow or change them. JOB_ROOT points at another tree (used by this guard's own test of itself).
# Usage: tools/tests/test_job_guard_test.sh
set -uo pipefail
root="${JOB_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
bad="$(cd "$root/tests/Game" && grep -rnE 'first_job\.json|DefaultDataPath' --include='*.cs' . | grep -vE '^\./(FirstJob|Frames)/' || true)"
if [ -n "$bad" ]; then
  echo "test-job guard failed: these files name the shipped first job (only FirstJob and Frames may):"
  echo "$bad"
  exit 1
fi
[ -f "$root/tests/Game/Fixtures/test_job.json" ] || { echo "test-job guard failed: tests/Game/Fixtures/test_job.json is missing"; exit 1; }
echo "test-job guard: only FirstJob and Frames name the shipped first job; the test job exists"
