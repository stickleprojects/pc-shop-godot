#!/usr/bin/env bash
# Prints the PR title of every PR merged since the last release, one per line, oldest first.
# PRs merge with merge commits, and the title is the first line of the merge commit's body.
# The range is every merge in HEAD's history that no v<major>.<minor>.<patch> tag contains, on any branch (all history when
# there is none), so it matches the base next_version.sh bumps: the highest such tag in the repo. With [since-tag] it is
# since that tag only.
# Run it inside the repository, on the branch being released. Usage: tools/release/pr_titles.sh [since-tag]
set -euo pipefail

since="${1:-}"
if [ -n "$since" ]; then
  range=("$since..HEAD")
else
  range=(HEAD)
  while read -r tag; do
    [ -z "$tag" ] || range+=("^$tag^{commit}")
  done < <(git tag --list 'v*' | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' || true)
fi

git rev-list --first-parent --merges --reverse "${range[@]}" | while read -r commit; do
  git show -s --format=%b "$commit" | sed -n '1{/./p}'
done
