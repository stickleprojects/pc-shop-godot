#!/usr/bin/env bash
# Tests for tools/test_times.py (0021-test-speed, AC11): a fast run passes and lists the slowest tests, a slow run fails showing
# the time and the limit and listing the slowest tests, and a missing, empty or unlimited-key case never passes quietly.
# Usage: tools/tests/test_times_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
check="$root/tools/test_times.py"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# A TRX file as the test adapter writes it, with one UnitTestResult per argument: "name|duration".
trx() {
  local out="$1" entry
  shift
  {
    echo '<?xml version="1.0" encoding="utf-8"?>'
    echo '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Times start="2026-12-17T10:00:00.0000000+00:00" finish="2026-12-17T10:01:30.0000000+00:00" /><Results>'
    for entry in "$@"; do
      echo "<UnitTestResult testName=\"${entry%%|*}\" duration=\"${entry#*|}\" outcome=\"Passed\" />"
    done
    echo '</Results></TestRun>'
  } >"$out"
}

# A limits file with one key, "run", limited to $2 seconds.
limits() {
  printf '{"run":[{"date":"2026-12-17","limit_seconds":%s,"measured_seconds":1,"reason":"test"}]}\n' "$2" >"$1"
}

inside_the_limit_passes() {
  local out
  trx "$tmp/fast.trx" "Suite.A|00:00:01.5000000" "Suite.B|00:00:02.0000000"
  limits "$tmp/limits.json" 10
  out="$(python3 -I "$check" "$tmp/fast.trx" run --file "$tmp/limits.json" 2>&1)" || { echo "non-zero exit: $out"; return 1; }
  grep -q 'total 3.5 s' <<<"$out" || { echo "no total: $out"; return 1; }
  grep -q 'inside the limit 10 s' <<<"$out" || { echo "no limit line: $out"; return 1; }
}

over_the_limit_fails_with_time_limit_and_slowest() {
  local out rc
  trx "$tmp/slow.trx" "Suite.Quick|00:00:00.1000000" "Suite.Sleeper|00:00:12.0000000" "Suite.Middle|00:00:03.0000000"
  limits "$tmp/limits.json" 10
  out="$(python3 -I "$check" "$tmp/slow.trx" run --file "$tmp/limits.json" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1: $out"; return 1; }
  grep -q 'total 15.1 s is over the limit 10 s' <<<"$out" || { echo "no time and limit: $out"; return 1; }
  [ "$(grep -n 'Suite.Sleeper' <<<"$out" | head -1 | cut -d: -f1)" -lt "$(grep -n 'Suite.Middle' <<<"$out" | head -1 | cut -d: -f1)" ] || { echo "slowest not listed first: $out"; return 1; }
}

no_key_lists_without_a_limit() {
  local out
  trx "$tmp/any.trx" "Suite.A|00:10:00.0000000"
  out="$(python3 -I "$check" "$tmp/any.trx" 2>&1)" || { echo "non-zero exit: $out"; return 1; }
  grep -q 'Suite.A' <<<"$out" || { echo "test not listed: $out"; return 1; }
}

only_the_15_slowest_are_listed() {
  local out entries=() n
  for n in $(seq 1 20); do entries+=("Suite.T$n|00:00:0$((n % 9)).0000000"); done
  trx "$tmp/many.trx" "${entries[@]}"
  out="$(python3 -I "$check" "$tmp/many.trx" 2>&1)" || { echo "non-zero exit: $out"; return 1; }
  [ "$(grep -c '^ *[0-9.]* s  Suite' <<<"$out")" -eq 15 ] || { echo "not 15 lines: $out"; return 1; }
}

missing_results_fail() {
  local rc
  python3 -I "$check" "$tmp/nowhere.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

empty_results_fail() {
  local rc
  trx "$tmp/empty.trx"
  python3 -I "$check" "$tmp/empty.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

unknown_key_fails() {
  local rc
  trx "$tmp/ok.trx" "Suite.A|00:00:01.0000000"
  limits "$tmp/limits.json" 10
  python3 -I "$check" "$tmp/ok.trx" other --file "$tmp/limits.json" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

# Two test projects (change 0031): the limit covers their total, and a project that ran nothing fails unless the run was filtered.
several_files_are_added_together() {
  local out rc
  trx "$tmp/one.trx" "Suite.A|00:00:06.0000000"
  trx "$tmp/two.trx" "Suite.B|00:00:06.0000000"
  limits "$tmp/limits.json" 10
  out="$(python3 -I "$check" "$tmp/one.trx" "$tmp/two.trx" run --file "$tmp/limits.json" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1: $out"; return 1; }
  grep -q 'total 12.0 s is over the limit 10 s' <<<"$out" || { echo "not the total of both: $out"; return 1; }
}

one_empty_file_of_two_fails_unless_filtered() {
  local rc
  trx "$tmp/one.trx" "Suite.A|00:00:01.0000000"
  trx "$tmp/none.trx"
  python3 -I "$check" "$tmp/one.trx" "$tmp/none.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
  local out
  out="$(python3 -I "$check" --filtered "$tmp/one.trx" "$tmp/none.trx" 2>&1)" || { echo "a filtered run with one empty file failed: $out"; return 1; }
  grep -q 'skipped .*none.trx' <<<"$out" || { echo "the skipped file is not named: $out"; return 1; }
  python3 -I "$check" --filtered "$tmp/none.trx" "$tmp/nowhere.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "nothing ran at all: exit $rc, wanted 2"; return 1; }
}

for c in several_files_are_added_together one_empty_file_of_two_fails_unless_filtered inside_the_limit_passes over_the_limit_fails_with_time_limit_and_slowest no_key_lists_without_a_limit only_the_15_slowest_are_listed missing_results_fail empty_results_fail unknown_key_fails; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
