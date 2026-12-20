#!/usr/bin/env bash
# Tests the machine check command (0027 AC12, tools/MachineCheck/src):
# - the shipped jobs exit 0, print the drive cage's note and none for the hard disk;
# - a job with a drive wider than its bay (the cage's 3.5-inch slot) exits non-zero and prints the problem naming the part, the slot and both widths;
# - the same drive made as wide as the bay passes, and a part taken from a folder outside the game is read like a shipped one;
# - a case from a folder outside the game whose two slots overlap fails, and the same case with room passes;
# - a part whose piece names a node its model lacks is unreadable, and the same piece on a node it has passes;
# - with no job, a part no job uses is checked;
# - wrong arguments and an unreadable rules file exit 2.
# The too-wide drive is made here: a part.json and a tiny model.glb (the box of the drive) in a temporary folder, and a copy of the first job that names it.
# Usage: tools/tests/machine_check_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

cd "$root" || exit 1
dotnet build tools/MachineCheck/src/PcShop.MachineCheck.csproj -c Debug -m:2 -nologo -v q >"$tmp/build.out" 2>&1 || { echo "FAIL build: $(cat "$tmp/build.out")"; exit 1; }
tool="$root/tools/MachineCheck/src/bin/Debug/net8.0/MachineCheckTool.dll"
rules="$root/src/Game/data/machine_rules.json"

# A drive part of the given width, in metres, in the folder $1 as test/hard-disk/$2: its part.json (a hard disk, as the shipped one) and its model.glb
# (one box: the width across, 0.152 deep the way the bay points and 0.035 high, the shipped drive's own other sizes).
make_drive() {
  local folder="$1" name="$2" width="$3"
  mkdir -p "$folder/test/hard-disk/$name"
  cat >"$folder/test/hard-disk/$name/part.json" <<JSON
{ "name": "Test drive", "fits": "drive-3.5", "megabytes": 40 }
JSON
  python3 -I - "$folder/test/hard-disk/$name/model.glb" "$width" <<'PY'
import json, struct, sys
path, width = sys.argv[1], float(sys.argv[2])
doc = {
    "nodes": [{"name": "drive", "mesh": 0}],
    "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}],
    "accessors": [{"min": [-width / 2, -0.079, -0.0177], "max": [width / 2, 0.073, 0.0177]}],
}
text = json.dumps(doc).encode()
text += b" " * (-len(text) % 4)
data = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(text)) + struct.pack("<II", len(text), 0x4E4F534A) + text
open(path, "wb").write(data)
PY
}

# A copy of the first job that fits the part test/hard-disk/$1 in place of the shipped hard disk.
job_with() {
  sed "s|base/hard-disk/hd40|test/hard-disk/$1|" "$root/src/Game/data/first_job.json" >"$tmp/$1.json"
  echo "$tmp/$1.json"
}

# A case in the folder $1 as test/case/$2, with a power supply slot and two 5.25-inch drive slots $3 metres apart along x (a bay is 0.150 m wide), and a job that builds just it with the first job's motherboard, power supply and hard disk.
make_case() {
  local folder="$1" name="$2" apart="$3"
  mkdir -p "$folder/test/case/$name"
  cat >"$folder/test/case/$name/part.json" <<JSON
{ "name": "Test case", "noiseReductionDb": 4.5, "slots": [ { "point": "slot.motherboard", "takes": "motherboard" }, { "point": "slot.power_supply", "takes": "power-supply" }, { "point": "slot.left", "takes": "drive-5.25" }, { "point": "slot.right", "takes": "drive-5.25" } ] }
JSON
  python3 -I - "$folder/test/case/$name/model.glb" "$apart" <<'PY'
import json, struct, sys
path, apart = sys.argv[1], float(sys.argv[2])
quarter = 0.7071068
doc = {
    "nodes": [{"name": "body", "mesh": 0},
              {"name": "slot.motherboard", "translation": [0, 9, 0]},
              {"name": "slot.power_supply", "translation": [0, 5, 0]},
              {"name": "slot.left", "rotation": [quarter, 0, 0, quarter]},
              {"name": "slot.right", "translation": [apart, 0, 0], "rotation": [quarter, 0, 0, quarter]}],
    "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}],
    "accessors": [{"min": [0, 0, 0], "max": [1, 1, 1]}],
}
text = json.dumps(doc).encode()
text += b" " * (-len(text) % 4)
data = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(text)) + struct.pack("<II", len(text), 0x4E4F534A) + text
open(path, "wb").write(data)
PY
  python3 -I - "$root/src/Game/data/first_job.json" "$tmp/$name.json" "test/case/$name" <<'PY'
import json, sys
job = json.load(open(sys.argv[1]))
first = job["machine"]["build"]["slots"]
supply = first["slot.power_supply"]
job["machine"]["build"] = {"part": sys.argv[3], "slots": {"slot.motherboard": first["slot.motherboard"], "slot.power_supply": supply, "slot.left": first["slot.bay_525_upper"]}}
json.dump(job, open(sys.argv[2], "w"))
PY
}

make_drive "$tmp/wide" wide 0.170
make_case "$tmp/crowded" crowded 0.050
make_case "$tmp/roomy" roomy 1.000
make_drive "$tmp/snug" snug 0.1016

jobs=()
for j in src/Game/data/*_job.json; do jobs+=(--job "$j"); done
out="$(dotnet "$tool" --rules "$rules" --parts src/Game/assets/parts "${jobs[@]}" 2>&1)"
status=$?
[ "$status" -eq 0 ] && grep -q '^note: base/drive-cage/cage525 (in slot.bay_525_upper of base/case/at-desktop) is larger than the standard size' <<<"$out" && ! grep -q '^note: base/hard-disk' <<<"$out"
report shipped_jobs_pass_print_the_cages_note_and_none_for_the_hard_disk $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/wide" --parts src/Game/assets/parts --job "$(job_with wide)" 2>&1)"
status=$?
[ "$status" -eq 1 ] && grep -q "^error: test/hard-disk/wide (in slot.drive_35 of base/drive-cage/cage525) is too big for 'slot.drive_35': its width is 0.170 m, and the opening of a 'drive-3.5' slot allows 0.102 m" <<<"$out"
report a_drive_wider_than_its_bay_fails_and_is_named $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/snug" --parts src/Game/assets/parts --job "$(job_with snug)" 2>&1)"
status=$?
[ "$status" -eq 0 ] && ! grep -q '^error' <<<"$out"
report a_drive_as_wide_as_its_bay_from_a_folder_outside_the_game_passes $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/crowded" --parts src/Game/assets/parts --job "$tmp/crowded.json" 2>&1)"
status=$?
[ "$status" -eq 1 ] && grep -q "^error: test/case/crowded its slots 'slot.left' and 'slot.right' have openings that overlap" <<<"$out"
report overlapping_slots_in_a_case_from_a_folder_outside_the_game_fail $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/roomy" --parts src/Game/assets/parts --job "$tmp/roomy.json" 2>&1)"
status=$?
[ "$status" -eq 0 ] && ! grep -q '^error' <<<"$out"
report slots_with_room_in_a_case_from_a_folder_outside_the_game_pass $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts src/Game/assets/parts --job "$(job_with wide)" 2>&1)"
status=$?
[ "$status" -eq 2 ] && grep -q 'no such part' <<<"$out"
report a_part_missing_from_every_folder_is_unreadable $? "exit $status: $out"

out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/crowded" 2>&1)"
status=$?
[ "$status" -eq 1 ] && grep -q "^error: test/case/crowded its slots 'slot.left' and 'slot.right' have openings that overlap" <<<"$out"
report with_no_job_the_parts_alone_are_checked $? "exit $status: $out"

# A drive like the snug one that also holds a piece at the node $2 (its model has one node, "drive"), in a part of its own named test/hard-disk/$3.
make_piece_drive() {
  local folder="$1" node="$2" name="$3"
  make_drive "$folder" "$name" 0.1016
  cat >"$folder/test/hard-disk/$name/part.json" <<JSON
{ "name": "Test drive", "fits": "drive-3.5", "megabytes": 40, "pieces": [ { "node": "$node", "name": "Piece", "removable": false, "slots": [ { "point": "slot.piece", "takes": "drive-3.5" } ] } ] }
JSON
}

make_piece_drive "$tmp/lost" nowhere lost
out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/lost" --parts src/Game/assets/parts --job "$(job_with lost)" 2>&1)"
status=$?
[ "$status" -eq 2 ] && grep -q "'pieces\[0\].node' is 'nowhere', which is not a node of the part's model" <<<"$out"
report a_piece_on_a_node_the_model_lacks_is_unreadable_naming_the_key $? "exit $status: $out"

make_piece_drive "$tmp/found" drive found
out="$(dotnet "$tool" --rules "$rules" --parts "$tmp/found" --parts src/Game/assets/parts --job "$(job_with found)" 2>&1)"
status=$?
[ "$status" -ne 2 ] && ! grep -q 'not a node' <<<"$out"
report a_piece_on_a_node_the_model_has_is_read $? "exit $status: $out"

dotnet "$tool" --parts src/Game/assets/parts >"$tmp/usage.out" 2>&1
status=$?
[ "$status" -eq 2 ] && grep -q '^Usage:' "$tmp/usage.out"
report wrong_arguments_exit_2_with_the_usage $? "exit $status: $(cat "$tmp/usage.out")"

echo '{ "slotTypes": {} }' >"$tmp/bad_rules.json"
out="$(dotnet "$tool" --rules "$tmp/bad_rules.json" --parts src/Game/assets/parts --job src/Game/data/first_job.json 2>&1)"
status=$?
[ "$status" -eq 2 ] && grep -q "'slotTypes' must hold at least one slot type" <<<"$out"
report a_bad_rules_file_exits_2_naming_the_key $? "exit $status: $out"

[ "$failures" -eq 0 ]
