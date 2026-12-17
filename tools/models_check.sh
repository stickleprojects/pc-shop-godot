#!/usr/bin/env bash
# Proves the committed .glb files match assets/models/models.blend: exports the blend headless with
# tools/export_gltf.py into a temp folder and byte-compares every .glb with the one in assets/models.
# Names each file that differs or is missing on either side, and exits non-zero. Needs Blender (the
# CI runners have none), so run it through heavy: `heavy make models-check`.
#
# It also rebuilds every part that has its own folder (assets/parts/*/*/*/build.py, tools/build_parts.sh --check) and compares its model.glb.
#
# Usage: tools/models_check.sh [MODELS_DIR]    (BLENDER overrides the blender on the PATH; PARTS_DIR the parts folder, empty for none)
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
models="${1:-$root/assets/models}"
blender="${BLENDER:-blender}"
command -v "$blender" >/dev/null 2>&1 || { echo "models-check: '$blender' is not on the PATH (set BLENDER)"; exit 2; }
[ -f "$models/models.blend" ] || { echo "models-check: $models/models.blend is missing"; exit 2; }

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
"$blender" -b "$models/models.blend" --python "$root/tools/export_gltf.py" -- "$tmp/export" >"$tmp/blender.log" 2>&1 \
  || { echo "models-check: the export failed:"; tail -20 "$tmp/blender.log"; exit 2; }

failures=0
shopt -s nullglob
for exported in "$tmp"/export/*.glb; do
  name="$(basename "$exported")"
  if [ ! -f "$models/$name" ]; then
    echo "models-check: $name is exported from models.blend but not committed"
    failures=$((failures + 1))
  elif ! cmp -s "$exported" "$models/$name"; then
    echo "models-check: $name differs from the export of models.blend"
    failures=$((failures + 1))
  fi
done
for committed in "$models"/*.glb; do
  name="$(basename "$committed")"
  if [ ! -f "$tmp/export/$name" ]; then
    echo "models-check: $name is committed but models.blend does not export it"
    failures=$((failures + 1))
  fi
done

if [ "$failures" -eq 0 ]; then
  echo "models-check: every .glb matches models.blend"
else
  echo "models-check: $failures file(s) do not match"
  exit 1
fi

parts="${PARTS_DIR-$root/assets/parts}"
if [ -n "$parts" ]; then
  "$root/tools/build_parts.sh" --check "$parts"
fi
