#!/usr/bin/env bash
# Draws every part and prop into one Blender file to look at them together: runs tools/models/make_blend.py headless over src/Game/assets/parts and
# src/Game/assets/props (or the folders given) and writes build/models.blend (or OUT). Needs Blender, so run it through heavy: `heavy make blend`.
# The file is never committed (*.blend is git-ignored): the models' source is each folder's build.py.
# Usage: tools/make_blend.sh [OUT.blend [DIR...]]    (BLENDER overrides the blender on the PATH)
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
out="${1:-$root/build/models.blend}"
[ "$#" -gt 0 ] && shift
if [ "$#" -gt 0 ]; then dirs=("$@"); else dirs=("$root/src/Game/assets/parts" "$root/src/Game/assets/props"); fi
blender="${BLENDER:-blender}"
command -v "$blender" >/dev/null 2>&1 || { echo "make_blend: '$blender' is not on the PATH (set BLENDER)"; exit 2; }
for d in "${dirs[@]}"; do
  [ -d "$d" ] || { echo "make_blend: $d is not a folder"; exit 2; }
done
mkdir -p "$(dirname "$out")"
export PCSHOP_TOOLS="$root/tools"
log="$(mktemp)"
trap 'rm -f "$log"' EXIT
if ! "$blender" -b --factory-startup --python "$root/tools/models/make_blend.py" -- "$out" "${dirs[@]}" >"$log" 2>&1 || [ ! -f "$out" ]; then
  echo "make_blend: the build failed:"
  tail -20 "$log"
  exit 1
fi
grep '^make_blend:' "$log"
