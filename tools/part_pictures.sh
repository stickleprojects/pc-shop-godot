#!/usr/bin/env bash
# The pictures for the recognisable-parts check (change 0030): tools/part_pictures.sh PART_ID OUT_DIR [CONTROL_ID]
# PART_ID is the part's node name in the first job's machine (hard_disk, drive_cage, ...). Writes four 640x480 pictures of the part in place, cover off, labels hidden,
# from the four views of tools/part_views.json, the part marked by the game's own tint on its own meshes only (not the edge outline), as view_N.png and mapping.txt
# (which view each file is, and why it was chosen). With CONTROL_ID the same views are taken with that control part marked instead, into OUT_DIR/control.
# Real rendering under xvfb (software GL) with the Dummy audio driver: it opens no window you can see and plays nothing. Heavy: run it through ~/.local/bin/heavy,
# after reading $XDG_RUNTIME_DIR/cpu-quiet.
set -euo pipefail
cd "$(dirname "$0")/.."
{ [ "$#" -eq 2 ] || [ "$#" -eq 3 ]; } || { echo "usage: tools/part_pictures.sh PART_ID OUT_DIR [CONTROL_ID]" >&2; exit 2; }
out="$(realpath -m "$2")"
export PART_PICTURES_ID="$1" PART_PICTURES_OUT="$out"
if [ "$#" -eq 3 ]; then
  export PART_PICTURES_MARK="$3" PART_PICTURES_OUT="$out/control"
else
  unset PART_PICTURES_MARK
fi
# the Godot build: GODOT_BIN as `make` sets it, else the one in .tools/ for the version in tools/godot/version.env (the one place the version lives)
godot_version="$(sed -n 's/^GODOT_VERSION=//p' tools/godot/version.env)"
export GODOT_BIN="${GODOT_BIN:-$PWD/.tools/godot/Godot_v${godot_version}_mono_linux_x86_64/Godot_v${godot_version}_mono_linux.x86_64}"
dotnet build tests/InEngine/PcShop.Game.Tests.csproj -c Debug -m:2 -nodeReuse:false
xvfb-run -a -s "-screen 0 2048x1536x24" dotnet test tests/InEngine/PcShop.Game.Tests.csproj -c Debug --no-build --settings tests/InEngine/.runsettings.frames --filter "FullyQualifiedName~PartPicturesTest"
