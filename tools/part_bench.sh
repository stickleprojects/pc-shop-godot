#!/usr/bin/env bash
# The test bench's report for one part (change 0028): tools/part_bench.sh PART_ID [OUT_DIR]
# PART_ID is the part's id (base/hard-disk/hd40); OUT_DIR defaults to changes/0028-part-test-bench/reports/<id with / as ->/. Writes OUT_DIR/report.md: the part's size against its slot,
# its slots, what it plugs into, the power it draws, the pretend PC's answer at each start-up stage, and the machine check's marks. The pretend PC is the first job's machine.
# Facts only for now: no pictures. It opens no window and plays no sound. It only reads the part. Exit 0 whenever the report was written, whatever its marks; 1 for an id with no part; 2 for
# arguments or files it cannot read. A laptop check, not part of `make check` or CI.
set -euo pipefail
cd "$(dirname "$0")/.."
[ "$#" -ge 1 ] && [ "$#" -le 2 ] || { echo "usage: tools/part_bench.sh PART_ID [OUT_DIR]" >&2; exit 2; }
id="$1"
out="${2:-changes/0028-part-test-bench/reports/${id//\//-}}"
dotnet build tools/PartBench/PcShop.PartBench.csproj -c Debug -m:2 -nodeReuse:false -nologo -v q
exec dotnet tools/PartBench/bin/Debug/net8.0/PartBenchTool.dll --rules data/machine_rules.json --parts assets/parts --parts tests/Game/Fixtures/parts --job data/first_job.json --out "$out" "$id"
