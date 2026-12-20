#!/usr/bin/env bash
# Tests for tools/orphan_check.py (0009-test-orphan-nodes): a run with no orphan reports passes, a run where any test
# reported orphan nodes fails naming each such test and its count, and a missing or empty results file never passes.
# Usage: tools/tests/orphan_check_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
check="$root/tools/orphan_check.py"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# A TRX file as the test adapter writes it, with one UnitTestResult per argument: "name|its stderr text".
trx() {
  local out="$1" entry name text
  shift
  {
    echo '<?xml version="1.0" encoding="utf-8"?>'
    echo '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Results>'
    for entry in "$@"; do
      name="${entry%%|*}"
      text="${entry#*|}"
      echo "<UnitTestResult testName=\"$name\" outcome=\"Passed\"><Output><StdErr>$text</StdErr></Output></UnitTestResult>"
    done
    echo '</Results></TestRun>'
  } >"$out"
}

leak() { echo "Warning:&#xA;    Detected &lt;$1&gt; orphan nodes during test execution!"; }

clean_run_passes() {
  local out
  trx "$tmp/clean.trx" "Suite.A|" "Suite.B|some other output"
  out="$(python3 -I "$check" "$tmp/clean.trx" 2>&1)" || { echo "non-zero exit: $out"; return 1; }
}

leaking_run_fails_naming_each_test() {
  local out rc
  trx "$tmp/leak.trx" "Suite.Clean|" "Suite.One|$(leak 161)" "Suite.Two|$(leak 161) $(leak 322)"
  out="$(python3 -I "$check" "$tmp/leak.trx" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1: $out"; return 1; }
  grep -q 'Suite.One: 161 orphan nodes during test execution' <<<"$out" || { echo "Suite.One not named with 161: $out"; return 1; }
  grep -q 'Suite.Two: 322 orphan nodes' <<<"$out" || { echo "Suite.Two not named with its largest count: $out"; return 1; }
  ! grep -q 'Suite.Clean' <<<"$out" || { echo "a clean test was named: $out"; return 1; }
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

# Two test projects (change 0031): a leak in either file fails, and a project that ran nothing fails unless the run was filtered.
a_leak_in_the_second_file_fails() {
  local out rc
  trx "$tmp/clean.trx" "Suite.A|"
  trx "$tmp/leak.trx" "Suite.One|$(leak 161)"
  out="$(python3 -I "$check" "$tmp/clean.trx" "$tmp/leak.trx" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1: $out"; return 1; }
}

one_empty_file_of_two_fails_unless_filtered() {
  local rc
  trx "$tmp/clean.trx" "Suite.A|"
  trx "$tmp/none.trx"
  python3 -I "$check" "$tmp/clean.trx" "$tmp/none.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
  local out
  out="$(python3 -I "$check" --filtered "$tmp/clean.trx" "$tmp/none.trx" 2>&1)" || { echo "a filtered run with one empty file failed: $out"; return 1; }
  grep -q 'skipped .*none.trx' <<<"$out" || { echo "the skipped file is not named: $out"; return 1; }
  python3 -I "$check" --filtered "$tmp/none.trx" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "nothing ran at all: exit $rc, wanted 2"; return 1; }
}

for c in a_leak_in_the_second_file_fails one_empty_file_of_two_fails_unless_filtered clean_run_passes leaking_run_fails_naming_each_test missing_results_fail empty_results_fail; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
