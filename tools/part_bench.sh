#!/usr/bin/env bash
# The test bench's report for one part (change 0028): tools/part_bench.sh PART_ID [OUT_DIR]
# PART_ID is the part's id (base/hard-disk/hd40); OUT_DIR defaults to changes/0028-part-test-bench/reports/<id with / as ->/. Writes OUT_DIR/report.md: the part's size against its slot,
# its slots, what it plugs into, the power it draws, the pretend PC's answer at each start-up stage, and the machine check's marks. The pretend PC is the first job's machine.
# Four pictures of the part alone (alone_front/left/right/above.png, 640x480) are drawn first by tests/InEngine/Frames/PartBenchPicturesTest under xvfb (software GL) with the Dummy audio driver (from
# tests/InEngine/.runsettings.frames), as tools/part_pictures.sh does, and linked in the report. Then the part in place in the first job's machine, cover off: tools/part_pictures.sh (change 0030, called
# unchanged) draws it from its four views into OUT_DIR/in_place (view_1..4.png, 640x480), which the report links as well; a part the first job's machine does not hold, or tools/part_views.json has no views for, gets a
# line in the report saying there are no in-place pictures, and the command still exits 0. It opens no window you can see and plays no sound. It only reads the part. Heavy: run it through ~/.local/bin/heavy. Exit 0 whenever the report was written, whatever its marks; 1 for an id with no part; 2 for
# arguments or files it cannot read. A laptop check, not part of `make check` or CI.
set -euo pipefail
cd "$(dirname "$0")/.."
[ "$#" -ge 1 ] && [ "$#" -le 2 ] || { echo "usage: tools/part_bench.sh PART_ID [OUT_DIR]" >&2; exit 2; }
id="$1"
out="${2:-changes/0028-part-test-bench/reports/${id//\//-}}"
out_abs="$(realpath -m "$out")"
mkdir -p "$out_abs"
export PART_BENCH_ID="$id" PART_BENCH_OUT="$out_abs"
# the Godot build: GODOT_BIN as `make` sets it, else the one in .tools/ for the version in tools/godot/version.env (the one place the version lives)
godot_version="$(sed -n 's/^GODOT_VERSION=//p' tools/godot/version.env)"
export GODOT_BIN="${GODOT_BIN:-$PWD/.tools/godot/Godot_v${godot_version}_mono_linux_x86_64/Godot_v${godot_version}_mono_linux.x86_64}"
dotnet build tests/InEngine/PcShop.Game.Tests.csproj -c Debug -m:2 -nodeReuse:false -nologo -v q
xvfb-run -a -s "-screen 0 2048x1536x24" dotnet test tests/InEngine/PcShop.Game.Tests.csproj -c Debug --no-build --settings tests/InEngine/.runsettings.frames --filter "FullyQualifiedName~PartBenchPicturesTest"
dotnet build tools/PartBench/src/PcShop.PartBench.csproj -c Debug -m:2 -nodeReuse:false -nologo -v q
tool=(dotnet tools/PartBench/src/bin/Debug/net8.0/PartBenchTool.dll --rules src/Game/data/machine_rules.json --parts src/Game/assets/parts --parts tests/InEngine/Fixtures/parts --job src/Game/data/first_job.json --views tools/part_views.json)
rm -rf "$out_abs/in_place"
# the part's node name in the first job's machine (what part_pictures.sh takes), empty when the part is not in it or has no views
node="$("${tool[@]}" --node-only "$id")"
if [ -n "$node" ]; then
  tools/part_pictures.sh "$node" "$out_abs/in_place"
else
  echo "part_bench.sh: no in-place pictures for $id (not in the first job's machine, or no views for it)"
fi
exec "${tool[@]}" --out "$out" "$id"
