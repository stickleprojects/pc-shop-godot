#!/usr/bin/env bash
# Tests for tools/time_limits.py (0021-test-speed, AC20): the committed file is valid, the last entry is the limit in force,
# and an entry with no reason, no measured time, no date or a bad limit fails the check.
# Usage: tools/tests/time_limits_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tool="$root/tools/time_limits.py"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

committed_file_is_valid() {
  local out
  out="$(python3 -I "$tool" check 2>&1)" || { echo "$out"; return 1; }
}

last_entry_is_in_force() {
  local out
  cat >"$tmp/two.json" <<'JSON'
{"k":[{"date":"2026-12-01","limit_seconds":10,"measured_seconds":5,"reason":"first"},
      {"date":"2026-12-17","limit_seconds":20,"measured_seconds":9,"reason":"the first job gained 20 steps"}]}
JSON
  out="$(python3 -I "$tool" get k "$tmp/two.json" 2>&1)" || { echo "non-zero exit: $out"; return 1; }
  [ "$out" = 20 ] || { echo "printed '$out', wanted 20"; return 1; }
}

unknown_key_fails() {
  local rc
  python3 -I "$tool" get nothing "$tmp/two.json" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

bad_entry_fails() { # one invalid entry per case
  local case entry out rc
  for case in no_reason no_measured no_date bad_limit empty_reason empty_list; do
    case "$case" in
      no_reason) entry='{"date":"2026-12-17","limit_seconds":10,"measured_seconds":5}' ;;
      no_measured) entry='{"date":"2026-12-17","limit_seconds":10,"reason":"why"}' ;;
      no_date) entry='{"limit_seconds":10,"measured_seconds":5,"reason":"why"}' ;;
      bad_limit) entry='{"date":"2026-12-17","limit_seconds":-1,"measured_seconds":5,"reason":"why"}' ;;
      empty_reason) entry='{"date":"2026-12-17","limit_seconds":10,"measured_seconds":5,"reason":"  "}' ;;
      empty_list) entry='' ;;
    esac
    echo "{\"k\":[$entry]}" >"$tmp/bad.json"
    out="$(python3 -I "$tool" check "$tmp/bad.json" 2>&1)"
    rc=$?
    [ "$rc" -eq 1 ] || { echo "$case: exit $rc, wanted 1: $out"; return 1; }
  done
}

unreadable_file_fails() {
  local rc
  python3 -I "$tool" check "$tmp/nowhere.json" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

# AC20: a time limit is written in tests/time_limits.json and read by tools/time_limits.py, tools/test_times.py and
# tests/Core/EngineSpeedTests.cs and tests/Core/Cables/RoutingTimeTests.cs, and appears nowhere else in the Makefile, tools/ or tests/ (the tests of those readers excepted).
# LIMITS_ROOT points at another tree (used by this guard's own test of itself).
limit_literals_outside() { # the root to search; prints each offending line
  local base="$1"
  (cd "$base" && grep -rnIE -e '--limit' -e '(^|[^_a-zA-Z])limit_seconds' -e '[lL]imit[A-Za-z]*(Seconds|Secs)[[:space:]]*(=|:[[:space:]])[[:space:]]*[0-9]' -e '(Seconds|Secs)[A-Za-z]*Limit[[:space:]]*(=|:[[:space:]])[[:space:]]*[0-9]' \
    Makefile tools tests --exclude-dir=bin --exclude-dir=obj --exclude-dir=.godot 2>/dev/null |
    grep -vE '^(tests/time_limits\.json|tools/time_limits\.py|tools/test_times\.py|tests/Core/EngineSpeedTests\.cs|tests/Core/Cables/RoutingTimeTests\.cs|tools/tests/time_limits_test\.sh|tools/tests/test_times_test\.sh):' || true)
}

no_limit_outside_the_file_and_its_readers() {
  local found
  found="$(limit_literals_outside "${LIMITS_ROOT:-$root}")"
  [ -z "$found" ] || { echo "a time limit is written outside tests/time_limits.json and its readers:"; echo "$found"; return 1; }
}

the_limit_guard_catches_a_literal() {
  local fake="$tmp/fake" found
  mkdir -p "$fake/tools" "$fake/tests"
  : >"$fake/Makefile"
  echo 'python3 tools/test_times.py x.trx run --limit 120' >"$fake/tools/run_it.sh"
  found="$(limit_literals_outside "$fake")"
  [ -n "$found" ] || { echo "the guard did not see a --limit in tools/run_it.sh"; return 1; }
  rm "$fake/tools/run_it.sh"
  echo 'private const double TimeLimitSeconds = 120;' >"$fake/tests/Slow.cs"
  found="$(limit_literals_outside "$fake")"
  [ -n "$found" ] || { echo "the guard did not see a limit constant in tests/Slow.cs"; return 1; }
  rm "$fake/tests/Slow.cs"
  found="$(limit_literals_outside "$fake")"
  [ -z "$found" ] || { echo "the guard flagged a clean tree: $found"; return 1; }
}

for c in committed_file_is_valid last_entry_is_in_force unknown_key_fails bad_entry_fails unreadable_file_fails no_limit_outside_the_file_and_its_readers the_limit_guard_catches_a_literal; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
