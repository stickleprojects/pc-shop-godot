#!/usr/bin/env bash
# make bench PART=<id>: the test bench's window (change 0028) for one part, for example PART=base/hard-disk/hd40. The part alone on the bench: turn it with a left drag, step through the
# start-up checks with Right and Left (or Space); it shows nothing else. A live window is exclusive on the shared laptop, so, like tools/play.sh, it takes the CPU lock and the quiet marker.
# Never run by CI, and not part of `make check`; ask Kieron before opening it.
set -euo pipefail
cd "$(dirname "$0")/.."
godot="${GODOT_BIN:-godot}"
run="${XDG_RUNTIME_DIR:-/tmp}"
marker="$run/cpu-quiet"
if [ -z "${PART:-}" ]; then
  echo "bench: name the part, for example make bench PART=base/hard-disk/hd40" >&2
  exit 2
fi
if [ -e "$marker" ]; then
  echo "bench: refusing, a quiet marker is up: $(cat "$marker")" >&2
  exit 75
fi
exec 9>"$run/heavy-cpu.lock"
if ! flock -w 540 9; then
  echo "bench: gave up after 9 minutes waiting for $run/heavy-cpu.lock" >&2
  exit 75
fi
trap 'rm -f "$marker"' EXIT
echo "$(date -Is) pc-shop make bench: the part test bench window" > "$marker"
"$godot" --path src/Game res://scenes/part_bench_window.tscn -- --part "$PART"
