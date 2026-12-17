#!/usr/bin/env bash
# Tests tools/models_check.sh: against the real assets/models it passes; against a copy with one .glb changed
# it must fail and name that file; against a copy with a .glb missing it must fail and name it. The same for the parts
# (assets/parts/*/*/*/model.glb, rebuilt from each folder's build.py): a changed model.glb and a missing one are each named.
# Needs Blender (two exports), so run it through heavy: `heavy tools/tests/models_check_test.sh`.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
check="$root/tools/models_check.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

out="$("$check" 2>&1)"
rc=$?
report passes_on_the_committed_models "$rc" "exit $rc: $out"

# one byte appended to one .glb, and a copy of the rest
mkdir -p "$tmp/tampered"
cp "$root"/assets/models/*.glb "$root/assets/models/models.blend" "$tmp/tampered/"
printf 'x' >>"$tmp/tampered/parts_box.glb"
out="$("$check" "$tmp/tampered" 2>&1)"
rc=$?
if [ "$rc" -ne 1 ]; then
  report fails_on_a_changed_glb 1 "exit $rc, wanted 1: $out"
elif ! grep -q 'parts_box.glb differs' <<<"$out"; then
  report fails_on_a_changed_glb 1 "the output does not name parts_box.glb: $out"
else
  report fails_on_a_changed_glb 0 ""
fi

# a committed .glb missing
mkdir -p "$tmp/missing"
cp "$root"/assets/models/*.glb "$root/assets/models/models.blend" "$tmp/missing/"
rm "$tmp/missing/bench.glb"
out="$("$check" "$tmp/missing" 2>&1)"
rc=$?
if [ "$rc" -ne 1 ]; then
  report fails_on_a_missing_glb 1 "exit $rc, wanted 1: $out"
elif ! grep -q 'bench.glb is exported from models.blend but not committed' <<<"$out"; then
  report fails_on_a_missing_glb 1 "the output does not name bench.glb: $out"
else
  report fails_on_a_missing_glb 0 ""
fi

# a part's model.glb changed, in a copy of the parts folder (PARTS_DIR points the check at it)
mkdir -p "$tmp/parts_tampered"
cp -r "$root/assets/parts/." "$tmp/parts_tampered/"
printf 'x' >>"$tmp/parts_tampered/base/hard-disk/hd40/model.glb"
out="$(PARTS_DIR="$tmp/parts_tampered" "$check" 2>&1)"
rc=$?
if [ "$rc" -ne 1 ]; then
  report fails_on_a_changed_part_model 1 "exit $rc, wanted 1: $out"
elif ! grep -q 'base/hard-disk/hd40: model.glb differs' <<<"$out"; then
  report fails_on_a_changed_part_model 1 "the output does not name the part: $out"
else
  report fails_on_a_changed_part_model 0 ""
fi

# a part's model.glb missing
mkdir -p "$tmp/parts_missing"
cp -r "$root/assets/parts/." "$tmp/parts_missing/"
rm "$tmp/parts_missing/base/hard-disk/hd40/model.glb"
out="$(PARTS_DIR="$tmp/parts_missing" "$check" 2>&1)"
rc=$?
if [ "$rc" -ne 1 ]; then
  report fails_on_a_missing_part_model 1 "exit $rc, wanted 1: $out"
elif ! grep -q 'base/hard-disk/hd40 has a build.py but no committed model.glb' <<<"$out"; then
  report fails_on_a_missing_part_model 1 "the output does not name the part: $out"
else
  report fails_on_a_missing_part_model 0 ""
fi

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
