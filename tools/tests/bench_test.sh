#!/usr/bin/env bash
# tools/bench.sh with a fake Godot (no window is opened): it needs a part, it names the part to the game, the quiet marker is up while it runs and gone after, and another marker stops it.
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/game/tools" "$tmp/run"
cp "$root/tools/bench.sh" "$tmp/game/tools/"
cat > "$tmp/godot" <<'FAKE'
#!/bin/sh
echo "$@" > "$SEEN/args"
cp "$XDG_RUNTIME_DIR/cpu-quiet" "$SEEN/marker"
exit "${FAKE_EXIT:-0}"
FAKE
chmod +x "$tmp/godot"
failures=0
check() { if [ "$2" = "$3" ]; then echo "PASS $1"; else echo "FAIL $1: expected '$3', got '$2'"; failures=$((failures + 1)); fi; }
bench() { # name, then NAME=value settings
  seen="$tmp/$1"; mkdir -p "$seen"; shift
  env -u PART SEEN="$seen" GODOT_BIN="$tmp/godot" XDG_RUNTIME_DIR="$tmp/run" "$@" "$tmp/game/tools/bench.sh" >"$seen/out" 2>&1
}

bench none; check "no part stops it" "$?" 2
bench ok PART=base/hard-disk/hd40; check "a part opens the window" "$?" 0
check "the game is told the part" "$(grep -c -- '--part base/hard-disk/hd40' "$seen/args")" 1
check "the window is the bench's scene" "$(grep -c 'part_bench_window.tscn' "$seen/args")" 1
check "the quiet marker is up while it runs" "$(grep -c 'make bench' "$seen/marker")" 1
check "no marker is left" "$(find "$tmp/run/cpu-quiet" 2>/dev/null | wc -l)" 0
bench crash PART=x FAKE_EXIT=3; check "a crash is passed on" "$?" 3
echo "someone else" > "$tmp/run/cpu-quiet"
bench busy PART=x; check "another marker stops it" "$?" 75
check "the other marker stays" "$(cat "$tmp/run/cpu-quiet")" "someone else"
exit "$((failures > 0))"
