#!/usr/bin/env bash
# Tests the way the models are kept (0019 AC11 and AC13), with git only (no Blender):
# - no .blend file is tracked, .gitignore covers them, and the old script (tools/make_models_blend.py) and exporter (tools/export_gltf.py) are gone;
# - every folder with a build.py under src/Game/assets/parts, src/Game/assets/props and the test library (tests/InEngine/Fixtures/parts) has each .glb it makes (model.glb, and the case's cover.glb), each with its
#   .import file, tracked; and every tracked .glb stands in a folder with a build.py;
# - two branches that change the Python, data and model of two different parts merge without a conflict.
# The faults are planted in a copy of the tracked files, in a temporary git repository, and each must be caught and named.
# Usage: tools/tests/part_folders_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# Run in the top of a git repository: prints each problem on a line, and fails if there is one.
check_tree() {
  local problems=0 tracked script folder glb
  tracked="$(git ls-files)"
  while IFS= read -r file; do
    echo "$file is tracked: a .blend is never committed (make blend writes build/models.blend)"
    problems=1
  done < <(grep -E '\.blend1?$' <<<"$tracked")
  grep -qxF '*.blend' .gitignore 2>/dev/null || { echo ".gitignore does not cover *.blend"; problems=1; }
  for old in tools/make_models_blend.py tools/export_gltf.py; do
    if grep -qxF "$old" <<<"$tracked"; then echo "$old is tracked: the models are drawn by each folder's build.py now"; problems=1; fi
  done
  while IFS= read -r script; do
    folder="$(dirname "$script")"
    for glb in model.glb $(grep -o '"[A-Za-z_0-9]*\.glb"' "$script" | tr -d '"'); do
      for file in "$folder/$glb" "$folder/$glb.import"; do
        grep -qxF "$file" <<<"$tracked" || { echo "$file is not tracked, and $script makes it"; problems=1; }
      done
    done
  done < <(grep -E '^(src/Game/assets/parts|tests/InEngine/Fixtures/parts)/[^/]+/[^/]+/[^/]+/build\.py$|^src/Game/assets/props/[^/]+/build\.py$' <<<"$tracked")
  while IFS= read -r glb; do
    grep -qxF "$(dirname "$glb")/build.py" <<<"$tracked" || { echo "$glb is a model outside any part's or prop's folder"; problems=1; }
  done < <(grep -E '\.glb$' <<<"$tracked")
  return "$problems"
}

out="$(cd "$root" && check_tree 2>&1)"
report the_tracked_tree_is_in_order $? "$out"

# a copy of the tracked files as a repository of its own, to plant faults in
copy="$tmp/copy"
mkdir -p "$copy"
(cd "$root" && git ls-files -z | xargs -0 -I{} cp --parents {} "$copy" 2>/dev/null)
git -C "$copy" init -q -b main
git -C "$copy" config user.email t@example.com
git -C "$copy" config user.name t
git -C "$copy" config commit.gpgsign false
git -C "$copy" add -A
git -C "$copy" commit -q -m copy
out="$(cd "$copy" && check_tree 2>&1)"
report the_copy_is_in_order $? "$out"

planted() { # name, text the output must hold: the copy has the fault, check_tree must fail and say it
  local out rc
  out="$(cd "$copy" && check_tree 2>&1)"
  rc=$?
  if [ "$rc" -eq 0 ]; then report "$1" 1 "the fault was not caught"
  elif ! grep -qF "$2" <<<"$out"; then report "$1" 1 "the output does not say '$2': $out"
  else report "$1" 0 ""; fi
  git -C "$copy" reset -q --hard
  git -C "$copy" clean -q -fd
}

git -C "$copy" rm -q --cached src/Game/assets/props/bench/model.glb
planted catches_an_untracked_prop_model src/Game/assets/props/bench/model.glb
git -C "$copy" rm -q --cached src/Game/assets/parts/base/case/at-desktop/cover.glb.import
planted catches_an_untracked_import_file src/Game/assets/parts/base/case/at-desktop/cover.glb.import
git -C "$copy" rm -q --cached src/Game/assets/parts/base/fan/f80/model.glb
planted catches_an_untracked_part_model src/Game/assets/parts/base/fan/f80/model.glb
echo x >"$copy/models.blend"
git -C "$copy" add -f models.blend
planted catches_a_tracked_blend models.blend
echo x >"$copy/tools/make_models_blend.py"
git -C "$copy" add tools/make_models_blend.py
planted catches_the_old_script tools/make_models_blend.py
sed -i '/\.blend/d' "$copy/.gitignore"
git -C "$copy" add .gitignore
planted catches_a_gitignore_without_blend '.gitignore does not cover'
mkdir -p "$copy/src/Game/assets/stray"
echo x >"$copy/src/Game/assets/stray/model.glb"
git -C "$copy" add src/Game/assets/stray
planted catches_a_model_outside_a_folder src/Game/assets/stray/model.glb

# AC13: two branches change two parts, each its own Python, data and model, and merge
git -C "$copy" checkout -q -b change-disk
disk=src/Game/assets/parts/base/hard-disk/hd40
printf '# a change\n' >>"$copy/$disk/build.py"
printf '\n' >>"$copy/$disk/part.json"
printf 'x' >>"$copy/$disk/model.glb"
git -C "$copy" commit -q -am "change the disk"
git -C "$copy" checkout -q main
git -C "$copy" checkout -q -b change-fan
fan=src/Game/assets/parts/base/fan/f80
printf '# a change\n' >>"$copy/$fan/build.py"
printf '\n' >>"$copy/$fan/part.json"
printf 'x' >>"$copy/$fan/model.glb"
git -C "$copy" commit -q -am "change the fan"
if ! out="$(git -C "$copy" merge --no-edit change-disk 2>&1)"; then
  report two_branches_changing_two_parts_merge 1 "the merge conflicted: $out"
else
  outside="$(git -C "$copy" diff --name-only main HEAD | grep -vE "^($disk|$fan)/" || true)"
  if [ -z "$outside" ]; then report two_branches_changing_two_parts_merge 0 ""
  else report two_branches_changing_two_parts_merge 1 "files outside the two parts' folders changed: $outside"; fi
fi

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
