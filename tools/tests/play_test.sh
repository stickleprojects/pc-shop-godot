#!/usr/bin/env bash
# tools/play.sh with a fake Godot: the job it plays has no faults, the real job is left alone, and nothing is left behind.
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/game/tools" "$tmp/game/src/Game/data" "$tmp/run"
cp "$root/tools/play.sh" "$tmp/game/tools/"
cp "$root/src/Game/data/first_job.json" "$tmp/game/src/Game/data/"
cat > "$tmp/godot" <<'FAKE'
#!/bin/sh
cp src/Game/override.cfg "$SEEN/override.cfg" 2>/dev/null
cp build/playtest_job.json "$SEEN/job.json" 2>/dev/null
cp "$XDG_RUNTIME_DIR/cpu-quiet" "$SEEN/marker"
exit "${FAKE_EXIT:-0}"
FAKE
chmod +x "$tmp/godot"
failures=0
check() { if [ "$2" = "$3" ]; then echo "PASS $1"; else echo "FAIL $1: expected '$3', got '$2'"; failures=$((failures + 1)); fi; }
play() { # name, then NAME=value settings
  seen="$tmp/$1"; mkdir -p "$seen"; shift
  env -u JOB SEEN="$seen" GODOT_BIN="$tmp/godot" XDG_RUNTIME_DIR="$tmp/run" "$@" "$tmp/game/tools/play.sh" >"$seen/out" 2>&1
}
left() { find "$tmp/game/src/Game/override.cfg" "$tmp/run/cpu-quiet" 2>/dev/null | wc -l; }

play easy; check "a fault-free game starts" "$?" 0
check "only the faults differ from the real job" "$(python3 -I - "$tmp/game/src/Game/data/first_job.json" "$seen/job.json" <<'PY'
import json
import sys

real, easy = (json.load(open(path, encoding="utf-8")) for path in sys.argv[1:])


def card(job):
    """The graphics card's entry: the motherboard's ISA slot in the case's tree (machine.build)."""
    return job["machine"]["build"]["slots"]["slot.motherboard"]["slots"]["slot.isa.1"]


faults = card(real).pop("faults")
print(bool(faults) and card(easy).pop("faults") == [] and real == easy)
PY
)" True
check "the game is pointed at that job" "$(grep -cF "shop/data_path=\"$(realpath "$tmp/game")/build/playtest_job.json\"" "$seen/override.cfg")" 1
check "the quiet marker is up while it runs" "$(grep -c 'make play' "$seen/marker")" 1
check "nothing is left behind" "$(left)" 0
check "the real job is untouched" "$(cmp "$root/src/Game/data/first_job.json" "$tmp/game/src/Game/data/first_job.json" && echo same)" same
play crash FAKE_EXIT=3; check "a crash is passed on" "$?" 3
check "nothing is left behind after a crash" "$(left)" 0
play real JOB=src/Game/data/first_job.json; check "a named job starts" "$?" 0
check "the game is pointed at the named job" "$(grep -cF "shop/data_path=\"$(realpath "$tmp/game")/src/Game/data/first_job.json\"" "$seen/override.cfg")" 1
play missing JOB=src/Game/data/none.json; check "a job file that isn't there stops it" "$?" 1
check "nothing is left behind after that" "$(left)" 0
echo "someone else" > "$tmp/run/cpu-quiet"
play busy; check "another marker stops it" "$?" 75
check "the other marker stays" "$(cat "$tmp/run/cpu-quiet")" "someone else"
exit "$((failures > 0))"
