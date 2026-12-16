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

for c in committed_file_is_valid last_entry_is_in_force unknown_key_fails bad_entry_fails unreadable_file_fails; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
