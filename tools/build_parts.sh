#!/usr/bin/env bash
# Builds the model of every part that has its own folder, assets/parts/<library>/<kind>/<model>/: runs the folder's build.py in Blender
# (headless) and either writes model.glb (and any other .glb it makes, the case's cover.glb) next to it (the default) or, with --check, compares what it makes with the committed model.glb, byte for byte,
# naming each part that differs or has no model. Needs Blender, which CI has not, so run it through heavy: `heavy tools/build_parts.sh [--check] [PARTS_DIR]`.
# `make models-check` runs the check. BLENDER overrides the blender on the PATH.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mode="write"
if [ "${1:-}" = "--check" ]; then mode=check; shift; fi
parts="${1:-$root/assets/parts}"
blender="${BLENDER:-blender}"
command -v "$blender" >/dev/null 2>&1 || { echo "build_parts: '$blender' is not on the PATH (set BLENDER)"; exit 2; }
[ -d "$parts" ] || { echo "build_parts: $parts is not a folder"; exit 2; }

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
export PCSHOP_TOOLS="$root/tools" # where a build.py finds tools/models/shared.py, wherever its own folder is

failures=0
count=0
while IFS= read -r script; do
  folder="$(dirname "$script")"
  id="${folder#"$parts"/}"
  count=$((count + 1))
  out="$tmp/$id"
  if ! "$blender" -b --factory-startup --python "$script" -- "$out" >"$tmp/blender.log" 2>&1 || [ ! -f "$out/model.glb" ]; then
    echo "build_parts: $id: build.py failed:"
    tail -15 "$tmp/blender.log"
    failures=$((failures + 1))
    continue
  fi
  # every .glb the build makes (model.glb, and the case's cover.glb) is a file of the part's folder
  for made in "$out"/*.glb; do
    name="$(basename "$made")"
    if [ "$mode" = write ]; then
      cp "$made" "$folder/$name"
      echo "build_parts: $id: wrote $name"
    elif [ ! -f "$folder/$name" ]; then
      echo "build_parts: $id has a build.py but no committed $name"
      failures=$((failures + 1))
    elif ! cmp -s "$made" "$folder/$name"; then
      echo "build_parts: $id: $name differs from what build.py makes"
      failures=$((failures + 1))
    fi
  done
done < <(find "$parts" -mindepth 4 -maxdepth 4 -name build.py | LC_ALL=C sort)

[ "$count" -gt 0 ] || { echo "build_parts: no build.py under $parts"; exit 2; }
if [ "$failures" -eq 0 ]; then
  echo "build_parts: $count part(s) ok"
else
  echo "build_parts: $failures of $count part(s) failed"
  exit 1
fi
