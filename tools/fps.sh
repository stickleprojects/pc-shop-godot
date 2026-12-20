#!/usr/bin/env bash
# make fps: the frame-rate benchmark (AC22) in a real window on the laptop's GPU.
# A timing run is exclusive on this shared laptop (the global CLAUDE.md, "Shared CPU on this
# laptop"): it refuses while another quiet marker is up, takes the heavy-cpu.lock, writes the
# marker for the run and removes it afterwards, whatever happens.
set -euo pipefail
cd "$(dirname "$0")/.."
godot="${GODOT_BIN:-godot}"
run="${XDG_RUNTIME_DIR:-/tmp}"
marker="$run/cpu-quiet"
if [ -e "$marker" ]; then
  echo "fps: refusing, a quiet marker is up: $(cat "$marker")" >&2
  exit 75
fi
exec 9>"$run/heavy-cpu.lock"
if ! flock -w 540 9; then
  echo "fps: gave up after 9 minutes waiting for $run/heavy-cpu.lock" >&2
  exit 75
fi
echo "$(date -Is) pc-shop make fps: frame-rate benchmark (needs the real GPU)" > "$marker"
trap 'rm -f "$marker"' EXIT
"$godot" --rendering-driver opengl3 --path src/Game res://scenes/fps_bench.tscn 2>&1 | grep -v '^\s*$'
