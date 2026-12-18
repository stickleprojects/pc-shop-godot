#!/usr/bin/env bash
# The test bench's report for one part (change 0028): tools/part_bench.sh PART_ID [OUT_DIR]
# PART_ID is the part's id (base/hard-disk/hd40); OUT_DIR defaults to changes/0028-part-test-bench/reports/<id with / as ->/. Writes OUT_DIR/report.md: the part's size against its slot,
# its slots, what it plugs into, the power it draws, the pretend PC's answer at each start-up stage, and the machine check's marks. The pretend PC is the first job's machine.
# Four pictures of the part alone (alone_front/left/right/above.png, 640x480) are drawn first by tests/Game/Frames/PartBenchPicturesTest under xvfb (software GL) with the Dummy audio driver (from
# .runsettings.frames), as tools/part_pictures.sh does, and linked in the report. It opens no window you can see and plays no sound. It only reads the part. Heavy: run it through ~/.local/bin/heavy. Exit 0 whenever the report was written, whatever its marks; 1 for an id with no part; 2 for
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
dotnet build PcShop.csproj -c Debug -m:2 -nodeReuse:false -nologo -v q
xvfb-run -a -s "-screen 0 2048x1536x24" dotnet test PcShop.csproj -c Debug --no-build --settings .runsettings.frames --filter "FullyQualifiedName~PartBenchPicturesTest"
dotnet build tools/PartBench/PcShop.PartBench.csproj -c Debug -m:2 -nodeReuse:false -nologo -v q
exec dotnet tools/PartBench/bin/Debug/net8.0/PartBenchTool.dll --rules data/machine_rules.json --parts assets/parts --parts tests/Game/Fixtures/parts --job data/first_job.json --out "$out" "$id"
