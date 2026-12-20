#!/usr/bin/env bash
# Tests for tools/pr_check.sh and `make check-pr`: small git repos with real merge commits, no network, no Godot.
# Prints PASS/FAIL per case and exits non-zero if any case fails. Usage: tools/tests/pr_check_test.sh
# Its repos go in a new folder under $TMPDIR; run.sh points that at its own temporary folder, which it clears.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
script="$root/tools/pr_check.sh"
light="lint test-tools coverage validate exec-bits"
tmp="$(mktemp -d)"
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

g() { git -C "$repo" -c user.name=test -c user.email=test@example.invalid -c commit.gpgsign=false -c core.hooksPath=/dev/null "$@"; }

# A repo on main with one game file, and a PR branch checked out from it.
new_repo() {
  repo="$(mktemp -d "$tmp/repo.XXXX")"
  g init -q -b main
  mkdir -p "$repo/src/Core"
  printf 'class Shop { int a; int b; int c; }\n' >"$repo/src/Core/Jobs/Shop.cs"
  # A file that stays: with none, git takes a moved Shop.cs for a move of the whole folder, and the merge stops.
  echo stays >"$repo/src/Core/Stays.cs"
  g add -A
  g commit -q -m base
  g checkout -q -b pr
}

# Commits the PR branch and merges it into main, as GitHub does for a PR's run. main moves on first, with a game
# file of its own, which must not count as the PR's.
merge_pr() {
  g add -A
  g commit -q -m pr
  g checkout -q main
  echo main >"$repo/src/Core/OnMain.cs"
  g add -A
  g commit -q -m "main moves on"
  g merge -q --no-ff -m merge pr
}

expect() { # name, wanted targets, text the reason must hold, event (pull_request unless given)
  local got rc
  got="$(cd "$repo" && GITHUB_EVENT_NAME="${4:-pull_request}" "$script" 2>"$tmp/why")"
  rc=$?
  if [ "$rc" -eq 0 ] && [ "$got" = "$2" ] && grep -qF -- "$3" "$tmp/why"; then
    report "$1" 0 ""
  else
    report "$1" 1 "exit $rc, printed '$got' (wanted '$2'), reason: $(cat "$tmp/why")"
  fi
}

pr_changes() { # name, wanted targets, text the reason must hold, files...
  local name="$1" want="$2" why="$3" file
  shift 3
  new_repo
  for file in "$@"; do
    mkdir -p "$(dirname "$repo/$file")"
    echo changed >>"$repo/$file"
  done
  merge_pr
  expect "$name" "$want" "$why"
}

pr_changes pipeline_is_light "$light" "only workflow files" .sdlc/scripts/a.sh .claude/settings.json
pr_changes workflow_with_documents_is_light "$light" "only workflow files" .github/workflows/audio.yml docs/a.md changes/0001-a/plan.md README.md
pr_changes workflow_is_light "$light" "only workflow files" .github/workflows/audio.yml
# The same repo outside a PR's run: in doubt, the full check.
expect not_a_pull_request_is_full check "not a pull_request run" push

for file in src/Core/New.cs tests/InEngine/New.cs src/Game/assets/models/a.glb src/Game/data/first_job.json src/Game/scenes/main.tscn tools/a.sh \
  .github/actions/setup-stack/action.yml .sdlc-local/hooks/a.sh Makefile src/Game/project.godot src/Analyzers/README.md new_folder/a.txt; do
  pr_changes "full_for_$file" check "$file" "$file"
done
pr_changes workflow_with_game_code_is_full check src/Core/Jobs/Shop.cs .github/workflows/audio.yml src/Core/Jobs/Shop.cs

new_repo
mkdir -p "$repo/.claude"
g mv src/Core/Jobs/Shop.cs .claude/Shop.cs
merge_pr
expect game_code_moved_to_a_light_folder_is_full check src/Core/Jobs/Shop.cs

new_repo
mkdir -p "$repo/.github/workflows"
echo a >"$repo/.github/workflows/audio.yml"
g add -A
g commit -q -m pr
expect not_a_merge_is_full check "not GitHub's merge"

new_repo
g commit -q --allow-empty -m pr
g checkout -q main
g merge -q --no-ff -m merge pr
expect nothing_changed_is_full check "no file changed"

repo="$tmp/not_a_repo"
mkdir -p "$repo"
export GIT_CEILING_DIRECTORIES="$tmp"
expect outside_git_is_full check "not GitHub's merge"
unset GIT_CEILING_DIRECTORIES

# make check-pr runs what the script prints, and fails when a target or the script fails.
stub() {
  printf '#!/bin/sh\n%s\n' "$1" >"$tmp/stub"
  chmod +x "$tmp/stub"
}
check_pr() { make -s -C "$root" check-pr PR_CHECK="$tmp/stub" 2>&1; }

runs_the_targets() {
  local out
  stub 'echo exec-bits'
  out="$(check_pr)" || { echo "non-zero exit: $out"; return 1; }
  # A target that only exists if make was given it: its name in make's error shows it was run.
  stub 'echo exec-bits no-such-target'
  out="$(check_pr)"
  grep -q "no-such-target" <<<"$out" || { echo "the second target was not run: $out"; return 1; }
}

fails_with_a_failing_target() {
  stub 'echo no-such-target'
  if check_pr >/dev/null; then echo "passed with a target that fails"; return 1; fi
}

fails_with_a_failing_script() {
  stub 'echo exec-bits; exit 3'
  if check_pr >/dev/null; then echo "passed though the script failed"; return 1; fi
  stub 'exit 0'
  if check_pr >/dev/null; then echo "passed though the script named no target"; return 1; fi
}

# Every target the script can print is a real one.
targets_exist() {
  local db target
  db="$(make -C "$root" -pRrq 2>/dev/null || true)"
  for target in $light check; do
    grep -qE "^$target:" <<<"$db" || { echo "the Makefile has no '$target'"; return 1; }
  done
}

# 0023: a documents-only PR runs validate and the core tests (some of them check documents), and nothing slower.
check_docs_runs_validate_and_the_core_tests() {
  local would_run
  would_run="$(make -n -C "$root" check-docs 2>&1)" || { echo "non-zero exit: $would_run"; return 1; }
  grep -q 'sdlc.cli check' <<<"$would_run" || { echo "validate would not run: $would_run"; return 1; }
  grep -q 'dotnet test tests/Core/' <<<"$would_run" || { echo "the core tests would not run: $would_run"; return 1; }
  if grep -q 'dotnet test tests/InEngine/PcShop.Game.Tests.csproj' <<<"$would_run"; then echo "the Godot tests would run: $would_run"; return 1; fi
}

for c in runs_the_targets fails_with_a_failing_target fails_with_a_failing_script targets_exist check_docs_runs_validate_and_the_core_tests; do
  out="$("$c" 2>&1)"
  report "$c" $? "$out"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
