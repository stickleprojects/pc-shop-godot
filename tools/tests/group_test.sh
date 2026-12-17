#!/usr/bin/env bash
# Tests for tools/group.sh (0021-test-speed): a banner before the command, a timing line after it, the command's exit status kept.
# Usage: tools/tests/group_test.sh
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
group="$root/tools/group.sh"
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

banner_then_output_then_timing() {
  local out
  out="$("$group" "group 9: demo" echo hello 2>&1)" || { echo "non-zero exit: $out"; return 1; }
  [ "$(sed -n 1p <<<"$out")" = "== group 9: demo ==" ] || { echo "no banner first: $out"; return 1; }
  [ "$(sed -n 2p <<<"$out")" = hello ] || { echo "the command's output is not second: $out"; return 1; }
  grep -qE '^== group 9: demo: done in [0-9]+ s ==$' <<<"$out" || { echo "no timing line: $out"; return 1; }
}

failing_command_keeps_its_status() {
  local out rc
  out="$("$group" "group 9: demo" bash -c 'exit 7' 2>&1)"
  rc=$?
  [ "$rc" -eq 7 ] || { echo "exit $rc, wanted 7: $out"; return 1; }
  grep -qE '^== group 9: demo: FAILED \(exit 7\) after [0-9]+ s ==$' <<<"$out" || { echo "no failure line: $out"; return 1; }
}

no_command_is_a_usage_error() {
  local rc
  "$group" "only a name" >/dev/null 2>&1
  rc=$?
  [ "$rc" -eq 2 ] || { echo "exit $rc, wanted 2"; return 1; }
}

for c in banner_then_output_then_timing failing_command_keeps_its_status no_command_is_a_usage_error; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
