#!/usr/bin/env bash
# Builds the model of every part that has its own folder, src/Game/assets/parts/<library>/<kind>/<model>/, and of every prop, src/Game/assets/props/<name>/: runs the folder's build.py in Blender
# (headless) and either writes model.glb (and any other .glb it makes, the case's cover.glb) next to it (the default) or, with --check, compares what it makes with the committed model.glb, byte for byte,
# naming each part that differs or has no model. Needs Blender, which CI has not, so run it through heavy: `heavy tools/build_parts.sh [--check] [DIR...]`.
# With no DIR it does src/Game/assets/parts and src/Game/assets/props; a prop is named props/<name>. `make models-check` runs the check. BLENDER overrides the blender on the PATH.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mode="write"
if [ "${1:-}" = "--check" ]; then mode=check; shift; fi
if [ "$#" -gt 0 ]; then dirs=("$@"); else dirs=("$root/src/Game/assets/parts" "$root/src/Game/assets/props"); fi
blender="${BLENDER:-blender}"
command -v "$blender" >/dev/null 2>&1 || { echo "build_parts: '$blender' is not on the PATH (set BLENDER)"; exit 2; }
for parts in "${dirs[@]}"; do
  [ -d "$parts" ] || { echo "build_parts: $parts is not a folder"; exit 2; }
done

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
export PCSHOP_TOOLS="$root/tools" # where a build.py finds tools/models/shared.py, wherever its own folder is

failures=0
count=0
build_one() { # the build.py's path, the id to name it by
  local script="$1" id="$2" folder out made name
  folder="$(dirname "$script")"
  count=$((count + 1))
  out="$tmp/$id"
  if ! "$blender" -b --factory-startup --python "$script" -- "$out" >"$tmp/blender.log" 2>&1 || [ ! -f "$out/model.glb" ]; then
    echo "build_parts: $id: build.py failed:"
    tail -15 "$tmp/blender.log"
    failures=$((failures + 1))
    return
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
}

for parts in "${dirs[@]}"; do
  prefix=""
  [ "$(basename "$parts")" = props ] && prefix="props/"
  while IFS= read -r script; do
    folder="$(dirname "$script")"
    build_one "$script" "$prefix${folder#"$parts"/}"
  done < <(find "$parts" -name build.py | LC_ALL=C sort)
done

[ "$count" -gt 0 ] || { echo "build_parts: no build.py under the folders given"; exit 2; }
if [ "$failures" -eq 0 ]; then
  echo "build_parts: $count part(s) ok"
else
  echo "build_parts: $failures of $count part(s) failed"
  exit 1
fi
