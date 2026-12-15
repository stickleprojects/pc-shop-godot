#!/usr/bin/env bash
# Prints the PR title of every PR merged since the last release, one per line, oldest first.
# PRs merge with merge commits, and the title is the first line of the merge commit's body.
# The range starts at the newest v* tag reachable from HEAD (all history when there is none), or at [since-tag] when given.
# Run it inside the repository, on the branch being released. Usage: tools/release/pr_titles.sh [since-tag]
set -euo pipefail

since="${1:-}"
if [ -z "$since" ]; then
  since="$(git tag --merged HEAD --list 'v*' --sort=-v:refname | head -n 1)"
fi
range="HEAD"
[ -z "$since" ] || range="$since..HEAD"

git rev-list --first-parent --merges --reverse "$range" | while read -r commit; do
  git show -s --format=%b "$commit" | sed -n '1{/./p}'
done
