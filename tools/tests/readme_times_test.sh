#!/usr/bin/env bash
# Guard for 0021-test-speed AC13: the README's test speed table gives, for each row, a before and an after time with the command and the
# machine they were both measured with (one command and one machine for the pair, so the two numbers can be compared), and a row with
# no command or no machine fails. A row whose after time is still PENDING (the CI run of the PR) is reported, and fails with --final,
# which is run before the PR is marked ready. README points at another file (used by this guard's own test of itself).
# Usage: tools/tests/readme_times_test.sh [--final]
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
readme="${README:-$root/README.md}"
final=0
[ "${1:-}" = "--final" ] && final=1

mapfile -t rows < <(awk '/^### Test speed/{on=1; next} /^### /{on=0} on && /^\| /' "$readme" | grep -vE '^\| (What|---)')
if [ "${#rows[@]}" -eq 0 ]; then
  echo "readme times guard failed: no rows in the README's Test speed table"
  exit 1
fi

failed=0
pending=0
for row in "${rows[@]}"; do
  IFS='|' read -r _ what before after command machine _ <<<"$row"
  trim() { sed -E 's/^[[:space:]]+|[[:space:]]+$//g' <<<"$1"; }
  what="$(trim "$what")"
  before="$(trim "$before")"
  after="$(trim "$after")"
  command="$(trim "$command")"
  machine="$(trim "$machine")"
  [ -n "$command" ] || { echo "FAIL $what: no command"; failed=1; }
  [ -n "$machine" ] || { echo "FAIL $what: no machine"; failed=1; }
  grep -qE '^[0-9]+(\.[0-9]+)? s$' <<<"$before" || { echo "FAIL $what: the before time '$before' is not a number of seconds"; failed=1; }
  if [ "$after" = "PENDING" ]; then
    echo "PENDING $what: the after time is not yet filled from the CI log"
    pending=1
  else
    grep -qE '^[0-9]+(\.[0-9]+)? s$' <<<"$after" || { echo "FAIL $what: the after time '$after' is not a number of seconds"; failed=1; }
  fi
done

[ "$failed" -eq 0 ] || exit 1
if [ "$pending" -eq 1 ] && [ "$final" -eq 1 ]; then
  echo "readme times guard failed (--final): an after time is still PENDING"
  exit 1
fi
echo "readme times guard: ${#rows[@]} rows, each with a command, a machine and both times"
