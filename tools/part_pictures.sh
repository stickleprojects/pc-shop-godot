#!/usr/bin/env bash
# The pictures for the stereotype check (change 0026, AC27): tools/part_pictures.sh PART_ID OUT_DIR
# Set PART_PICTURES_VIEWS=above (low parts on the board) or front (the floppy drive) for other views. PART_ID is the part's node name in the first job's machine (hard_disk, drive_cage). Writes four 640x480 pictures of the part in place, cover off, labels hidden,
# the part marked by the game's own highlight, as view_N.png under neutral names, and mapping.txt (which view each name is). Real rendering under xvfb (software GL)
# with the Dummy audio driver: it opens no window you can see and plays nothing. Heavy: run it through ~/.local/bin/heavy, after reading $XDG_RUNTIME_DIR/cpu-quiet.
set -euo pipefail
cd "$(dirname "$0")/.."
[ "$#" -eq 2 ] || { echo "usage: tools/part_pictures.sh PART_ID OUT_DIR" >&2; exit 2; }
out="$(realpath -m "$2")"
export PART_PICTURES_ID="$1" PART_PICTURES_OUT="$out"
export GODOT_BIN="${GODOT_BIN:-$PWD/.tools/godot/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64}"
dotnet build PcShop.csproj -c Debug -m:2 -nodeReuse:false
xvfb-run -a -s "-screen 0 2048x1536x24" dotnet test PcShop.csproj -c Debug --no-build --settings .runsettings.frames --filter "FullyQualifiedName~PartPicturesTest"
