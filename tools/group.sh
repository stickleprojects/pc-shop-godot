#!/usr/bin/env bash
# Runs a command between a banner and a timing line, so a long log shows which group is running and what it cost
# (0021-test-speed). The command's exit status is the wrapper's. Usage: tools/group.sh <name> <command...>
set -uo pipefail
if [ "$#" -lt 2 ]; then
  echo "usage: tools/group.sh <name> <command...>" >&2
  exit 2
fi
name="$1"
shift
echo "== $name =="
start="$(date +%s)"
"$@"
status=$?
elapsed=$(($(date +%s) - start))
if [ "$status" -eq 0 ]; then
  echo "== $name: done in ${elapsed} s =="
else
  echo "== $name: FAILED (exit $status) after ${elapsed} s =="
fi
exit "$status"
