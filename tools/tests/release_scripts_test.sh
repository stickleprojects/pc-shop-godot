#!/usr/bin/env bash
# Tests for tools/release/{pr_titles,next_version,release_notes,credits}.sh and the committed notices: offline, with fixture
# git repos and fixture asset folders in a temp dir. Prints PASS/FAIL per case; exits non-zero if any fails.
# Usage: tools/tests/release_scripts_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
rel="$root/tools/release"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() {
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}
run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

# A fixture repo. g runs git there with a fixed identity.
g() { git -C "$repo" -c user.name=t -c user.email=t@example.com -c commit.gpgsign=false -c tag.gpgsign=false "$@"; }
new_repo() { # name: sets $repo, with one root commit on main
  repo="$tmp/$1"
  git init -q -b main "$repo"
  g commit -q --allow-empty -m root
}
merge_pr() { # title: a merge commit on the current branch whose body's first line is the PR title
  local n="${prn:=0}"
  prn=$((n + 1))
  g switch -q -c "pr$prn"
  g commit -q --allow-empty -m "work $prn"
  g switch -q -
  g merge -q --no-ff -m "Merge pull request #$prn from o/pr$prn" -m "$1" "pr$prn"
}

next() { printf '%s\n' "$2" | "$rel/next_version.sh" "$1"; } # last, titles

nv_fix() { [ "$(next 1.2.3 'fix(x): a')" = "1.2.4" ] || { echo "fix is not a patch"; return 1; }; }
nv_feat() { [ "$(next 1.2.3 'feat: a')" = "1.3.0" ] || { echo "feat is not a minor, with patch reset"; return 1; }; }
nv_bang() { [ "$(next 1.2.3 'feat(x)!: a')" = "2.0.0" ] || { echo "feat! is not a major, with the lower numbers reset"; return 1; }; }
nv_breaking_words() { [ "$(next v1.2.3 $'fix: a\nchore: BREAKING CHANGE to the saves')" = "2.0.0" ] || { echo "BREAKING CHANGE is not a major"; return 1; }; }
nv_mixed() { [ "$(next 1.2.3 $'fix: a\nfeat: b\nchore: c\nfix: d')" = "1.3.0" ] || { echo "mixed does not take the highest"; return 1; }; }
nv_none_refused() {
  local out rc
  out="$(next 1.2.3 $'chore: a\nplan(0007): b\ndocs: c' 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1"; return 1; }
  grep -q 'nothing to release' <<<"$out" || { echo "no message: $out"; return 1; }
}
nv_no_tag() { [ "$(next '' 'chore: a')" = "0.1.0" ] || { echo "no tag is not 0.1.0"; return 1; }; }
nv_bad_last() { ! next 1.2 'fix: a' >/dev/null 2>&1 || { echo "a bad last version was accepted"; return 1; }; }

pt_since_tag() {
  new_repo since
  merge_pr "feat: one"
  g tag v0.1.0
  merge_pr "fix: two"
  merge_pr "chore: three"
  [ "$(cd "$repo" && "$rel/pr_titles.sh")" = $'fix: two\nchore: three' ] || { echo "wrong titles: $(cd "$repo" && "$rel/pr_titles.sh")"; return 1; }
}
pt_no_tag() {
  new_repo notag
  merge_pr "feat: one"
  merge_pr "fix: two"
  [ "$(cd "$repo" && "$rel/pr_titles.sh")" = $'feat: one\nfix: two' ] || { echo "not all titles when there is no tag"; return 1; }
}
pt_ignores_non_merges() {
  new_repo plain
  g commit -q --allow-empty -m "feat: a direct commit"
  merge_pr "fix: only this"
  [ "$(cd "$repo" && "$rel/pr_titles.sh")" = "fix: only this" ] || { echo "a non-merge commit was listed"; return 1; }
}
pt_tag_on_another_branch() {
  new_repo other
  merge_pr "feat: on main"
  g switch -q -c release-branch
  g commit -q --allow-empty -m "release work"
  g tag v0.5.0
  g switch -q main
  merge_pr "fix: after"
  # v0.5.0 is the highest tag but not reachable from main. "feat: on main" is inside it, so it is already released:
  # only "fix: after" is new, and the version is v0.5.0's patch bump.
  local top
  top="$(g tag --list 'v*' --sort=-v:refname | head -n 1)"
  [ "$top" = "v0.5.0" ] || { echo "highest tag not v0.5.0"; return 1; }
  [ "$(cd "$repo" && "$rel/pr_titles.sh")" = "fix: after" ] || { echo "titles do not match the highest tag's base: $(cd "$repo" && "$rel/pr_titles.sh")"; return 1; }
  [ "$(cd "$repo" && "$rel/pr_titles.sh" | "$rel/next_version.sh" "$top")" = "0.5.1" ] || { echo "bump level comes from already released PRs"; return 1; }
}
pt_explicit_since() {
  new_repo explicit
  merge_pr "feat: one"
  g tag v0.1.0
  merge_pr "fix: two"
  [ "$(cd "$repo" && "$rel/pr_titles.sh" v0.1.0)" = "fix: two" ] || { echo "explicit since-tag ignored"; return 1; }
}

rn_titles_grouped() {
  local out
  out="$(printf '%s\n' 'feat: a feature' 'fix: a fix' 'chore: a chore' 'feat!: a break' | "$rel/release_notes.sh" 0.3.0)" || { echo "non-zero exit"; return 1; }
  for want in '# PC Shop 0.3.0' '## Features' '- feat: a feature' '## Bug fixes' '- fix: a fix' '## Other changes' '- chore: a chore' '## Breaking changes' '- feat!: a break' \
    'pc-shop-0.3.0-windows-x86_64.zip' 'pc-shop-0.3.0-linux-x86_64.zip' 'More info' 'Run anyway' 'chmod +x'; do
    grep -qF -- "$want" <<<"$out" || { echo "notes lack '$want'"; return 1; }
  done
  ! grep -q 'Built from the branch' <<<"$out" || { echo "main named as a branch"; return 1; }
}
rn_names_branch() {
  local out
  out="$(echo 'fix: a' | "$rel/release_notes.sh" 0.3.0 some/branch)"
  grep -qF "Built from the branch \`some/branch\`" <<<"$out" || { echo "branch not named: $out"; return 1; }
}
rn_how_to_run_only() {
  local out
  out="$("$rel/release_notes.sh" --how-to-run 0.3.0 </dev/null)"
  grep -qF 'pc-shop-0.3.0-windows-x86_64.zip' <<<"$out" || { echo "no zip name"; return 1; }
  ! grep -q '^# PC Shop' <<<"$out" || { echo "title present in how-to-run only"; return 1; }
}
rn_refuses_each_missing_part() {
  local part f rc
  for part in 'windows-x86_64.zip' 'linux-x86_64.zip' 'PcShop.exe' 'chmod +x' 'More info' 'Run anyway'; do
    f="$tmp/how-$RANDOM.md"
    grep -vF -- "$part" "$rel/how-to-run.md" >"$f"
    # drop the whole line holding the part, so nothing else on it can satisfy another check by accident
    HOW_TO_RUN_FILE="$f" "$rel/release_notes.sh" 0.3.0 </dev/null >/dev/null 2>"$tmp/err"
    rc=$?
    [ "$rc" -eq 1 ] || { echo "without '$part': exit $rc, wanted 1"; return 1; }
    grep -qF -- "lacks" "$tmp/err" || { echo "without '$part': no message"; return 1; }
  done
}

# assets fixtures
assets_ok() { # dir
  mkdir -p "$1/src/Game/assets/a" "$1/src/Game/assets/b"
  printf '# A\n\n- **Source:** http://x\n- **Author:** Y\n- **Licence:** MIT\n' >"$1/src/Game/assets/a/README.md"
  printf '# B\n\n- **Made for this project, not sourced.** drawn by us\n' >"$1/src/Game/assets/b/README.md"
}
cr_ok() {
  assets_ok "$tmp/cr-ok"
  local out
  out="$("$rel/credits.sh" "$tmp/cr-ok")" || { echo "non-zero exit"; return 1; }
  local want
  for want in 'assets/a/README.md' 'assets/b/README.md' 'Licence:** MIT'; do
    grep -qF -- "$want" <<<"$out" || { echo "an entry is missing ($want): $out"; return 1; }
  done
}
cr_missing_field() {
  local field out rc
  for field in Source Author Licence; do
    assets_ok "$tmp/cr-$field"
    sed -i "/\*\*$field:\*\*/d" "$tmp/cr-$field/src/Game/assets/a/README.md"
    out="$("$rel/credits.sh" "$tmp/cr-$field" 2>&1)"
    rc=$?
    [ "$rc" -eq 1 ] || { echo "without $field: exit $rc, wanted 1"; return 1; }
    grep -q "assets/a/README.md lacks a '- \*\*$field:\*\*' line" <<<"$out" || { echo "without $field: message: $out"; return 1; }
  done
}
cr_no_readmes() { mkdir -p "$tmp/cr-none/src/Game/assets"; ! "$rel/credits.sh" "$tmp/cr-none" >/dev/null 2>&1 || { echo "no READMEs accepted"; return 1; }; }
cr_real_assets() { "$rel/credits.sh" >/dev/null 2>"$tmp/err" || { echo "the real assets fail: $(cat "$tmp/err")"; return 1; }; }

notices_present() {
  local d="$rel/notices"
  grep -q 'Permission is hereby granted, free of charge' "$d/LICENSE.txt" || { echo "LICENSE.txt lacks the MIT text"; return 1; }
  grep -q 'Copyright (c) 2014-present Godot Engine contributors' "$d/LICENSE.txt" || { echo "LICENSE.txt lacks the copyright line"; return 1; }
  grep -q '^Format: ' "$d/COPYRIGHT.txt" || { echo "COPYRIGHT.txt is not Godot's"; return 1; }
  local f
  for f in LICENSE.txt COPYRIGHT.txt; do
    grep -qF "godotengine/godot/4.7.2-stable/$f" "$d/README.md" || { echo "README lacks the source URL of $f"; return 1; }
  done
}

for c in nv_fix nv_feat nv_bang nv_breaking_words nv_mixed nv_none_refused nv_no_tag nv_bad_last \
  pt_since_tag pt_no_tag pt_ignores_non_merges pt_tag_on_another_branch pt_explicit_since \
  rn_titles_grouped rn_names_branch rn_how_to_run_only rn_refuses_each_missing_part \
  cr_ok cr_missing_field cr_no_readmes cr_real_assets notices_present; do
  run_case "$c"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
