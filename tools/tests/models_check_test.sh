#!/usr/bin/env bash
# Tests tools/models_check.sh and tools/make_blend.sh. Against the real src/Game/assets/parts and src/Game/assets/props the check passes; against a copy
# with one .glb changed it must fail and name that file; against a copy with a .glb missing it must fail and name it: for a part
# (src/Game/assets/parts/*/*/*/model.glb) and for a prop (src/Game/assets/props/*/model.glb) alike. `make blend` writes one file in which every part and prop is a
# collection (AC12).
# Needs Blender (several builds), so run it through heavy: `heavy tools/tests/models_check_test.sh`.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
check="$root/tools/models_check.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

expects() { # name, wanted exit, wanted text, actual exit, output
  if [ "$4" -ne "$2" ]; then
    report "$1" 1 "exit $4, wanted $2: $5"
  elif [ -n "$3" ] && ! grep -qF "$3" <<<"$5"; then
    report "$1" 1 "the output does not say '$3': $5"
  else
    report "$1" 0 ""
  fi
}

out="$("$check" 2>&1)"
rc=$?
report passes_on_the_committed_models "$rc" "exit $rc: $out"

# the parts: one byte appended to a model.glb, and one missing, in copies of the folder (the check takes the folders to look at)
mkdir -p "$tmp/parts_tampered" "$tmp/parts_missing"
cp -r "$root/src/Game/assets/parts/." "$tmp/parts_tampered/"
cp -r "$root/src/Game/assets/parts/." "$tmp/parts_missing/"
printf 'x' >>"$tmp/parts_tampered/base/hard-disk/hd40/model.glb"
out="$("$check" "$tmp/parts_tampered" 2>&1)"
expects fails_on_a_changed_part_model 1 'base/hard-disk/hd40: model.glb differs' $? "$out"
rm "$tmp/parts_missing/base/hard-disk/hd40/model.glb"
out="$("$check" "$tmp/parts_missing" 2>&1)"
expects fails_on_a_missing_part_model 1 'base/hard-disk/hd40 has a build.py but no committed model.glb' $? "$out"

# the props: the same, in copies that are called props, as the folder is
mkdir -p "$tmp/t/props" "$tmp/m/props"
cp -r "$root/src/Game/assets/props/." "$tmp/t/props/"
cp -r "$root/src/Game/assets/props/." "$tmp/m/props/"
printf 'x' >>"$tmp/t/props/parts-box/model.glb"
out="$("$check" "$tmp/t/props" 2>&1)"
expects fails_on_a_changed_prop_model 1 'props/parts-box: model.glb differs' $? "$out"
rm "$tmp/m/props/bench/model.glb"
out="$("$check" "$tmp/m/props" 2>&1)"
expects fails_on_a_missing_prop_model 1 'props/bench has a build.py but no committed model.glb' $? "$out"

# make blend: one file, every part and prop in a collection of its own
if ! out="$("$root/tools/make_blend.sh" "$tmp/models.blend" 2>&1)"; then
  report writes_one_blend_with_every_part_and_prop 1 "make_blend failed: $out"
else
  names="$(blender -b "$tmp/models.blend" --python-expr 'import bpy; print("COLLECTIONS:" + ",".join(sorted(c.name for c in bpy.data.collections)))' 2>&1 | sed -n 's/^COLLECTIONS://p')"
  want="$(cd "$root/src/Game/assets" && { find parts -name build.py -printf '%h\n' | sed 's#^parts/##'; find props -name build.py -printf '%h\n'; } | LC_ALL=C sort | paste -sd,)"
  if [ -z "$names" ]; then
    report writes_one_blend_with_every_part_and_prop 1 "the file did not open"
  elif [ "$(tr ',' '\n' <<<"$names" | LC_ALL=C sort | paste -sd,)" != "$want" ]; then
    report writes_one_blend_with_every_part_and_prop 1 "its collections are $names, wanted $want"
  else
    report writes_one_blend_with_every_part_and_prop 0 ""
  fi
fi

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
