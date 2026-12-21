#!/usr/bin/env bash
# Guard for 0021-test-speed AC18: no file in tests/InEngine outside tests/InEngine/FirstJob, tests/InEngine/Frames and tests/InEngine/Playtest (the feature playtest suite, which make test and CI leave out, so a longer shipped job cannot slow them) names the shipped first job file or
# ShopLoader.DefaultDataPath, so every other in-engine test runs on the fixed test job (tests/InEngine/Fixtures/test_job.json) and a longer
# shipped job cannot slow or change them. JOB_ROOT points at another tree (used by this guard's own test of itself).
# Usage: tools/tests/test_job_guard_test.sh
set -uo pipefail
root="${JOB_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
bad="$(cd "$root/tests/InEngine" && grep -rnE 'first_job\.json|DefaultDataPath' --include='*.cs' --exclude-dir=.godot . | grep -vE '^\./(FirstJob|Frames|Playtest)/' || true)"
if [ -n "$bad" ]; then
  echo "test-job guard failed: these files name the shipped first job (only FirstJob, Frames and Playtest may):"
  echo "$bad"
  exit 1
fi
[ -f "$root/tests/InEngine/Fixtures/test_job.json" ] || { echo "test-job guard failed: tests/InEngine/Fixtures/test_job.json is missing"; exit 1; }
echo "test-job guard: only FirstJob, Frames and Playtest name the shipped first job; the test job exists"
