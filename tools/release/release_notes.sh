#!/usr/bin/env bash
# Prints the release notes: every PR title (on stdin) grouped as Breaking changes, Features, Bug fixes and Other changes,
# the branch when it isn't main, then how-to-run.md with <version> filled in. The Release body, RELEASE-NOTES.txt in each zip
# and (with --how-to-run, which prints only that part) HOW-TO-RUN.txt all come from here.
# Refuses (exit 1) when how-to-run.md lacks either zip's name, either OS's run step or either SmartScreen phrase.
# Usage: tools/release/release_notes.sh <version> [branch] <titles   or   tools/release/release_notes.sh --how-to-run <version>
# HOW_TO_RUN_FILE overrides the file (tests).
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
how_to_run="${HOW_TO_RUN_FILE:-$here/how-to-run.md}"
# shellcheck source=tools/release/run_steps.sh
source "$here/run_steps.sh"

only_how=0
if [ "${1:-}" = "--how-to-run" ]; then only_how=1; shift; fi
version="${1:?usage: release_notes.sh <version> [branch]}"
branch="${2:-main}"

for needed in "${run_steps[@]}"; do
  if ! grep -qF -- "$needed" "$how_to_run"; then
    echo "release_notes: $how_to_run lacks '$needed'" >&2
    exit 1
  fi
done

how="$(sed "s/<version>/$version/g" "$how_to_run")"
if [ "$only_how" -eq 1 ]; then
  printf '%s\n' "$how"
  exit 0
fi

breaking=() features=() fixes=() other=()
while IFS= read -r title; do
  [ -n "$title" ] || continue
  if [[ "$title" =~ ^[a-zA-Z]+(\([^\)]*\))?!: ]] || [[ "$title" == *"BREAKING CHANGE"* ]]; then breaking+=("$title")
  elif [[ "$title" =~ ^feat(\([^\)]*\))?: ]]; then features+=("$title")
  elif [[ "$title" =~ ^fix(\([^\)]*\))?: ]]; then fixes+=("$title")
  else other+=("$title"); fi
done

section() { # heading, titles...
  local heading="$1"; shift
  [ "$#" -gt 0 ] || return 0
  printf '## %s\n\n' "$heading"
  printf -- '- %s\n' "$@"
  printf '\n'
}

printf '# PC Shop %s\n\n' "$version"
if [ "$branch" != "main" ]; then printf 'Built from the branch %s, not main.\n\n' "\`$branch\`"; fi
section "Breaking changes" "${breaking[@]}"
section "Features" "${features[@]}"
section "Bug fixes" "${fixes[@]}"
section "Other changes" "${other[@]}"
printf '%s\n' "$how"
