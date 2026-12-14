#!/usr/bin/env bash
# Prints the next version (no leading v) from PR titles on stdin, one per line.
# With no [last-version] it prints 0.1.0. Otherwise the highest bump wins: a "!" before the colon or the words
# BREAKING CHANGE give major, feat gives minor, fix gives patch, and the lower numbers reset.
# Other types (intent, spec, plan, chore, ci, docs...) don't bump; with nothing that does it exits 1: nothing to release.
# The last version is the highest v* tag in the repo, on any branch. Usage: tools/release/next_version.sh [last-version] <titles
set -euo pipefail

last="${1:-}"
last="${last#v}"
titles="$(cat)"
if [ -z "$last" ]; then
  echo "0.1.0"
  exit 0
fi
if ! [[ "$last" =~ ^([0-9]+)\.([0-9]+)\.([0-9]+)$ ]]; then
  echo "next_version: '$last' is not major.minor.patch" >&2
  exit 2
fi
major="${BASH_REMATCH[1]}" minor="${BASH_REMATCH[2]}" patch="${BASH_REMATCH[3]}"

bump="none"
while IFS= read -r title; do
  if [[ "$title" =~ ^[a-zA-Z]+(\([^\)]*\))?!: ]] || [[ "$title" == *"BREAKING CHANGE"* ]]; then
    bump=major
  elif [[ "$title" =~ ^feat(\([^\)]*\))?: ]] && [ "$bump" != major ]; then
    bump=minor
  elif [[ "$title" =~ ^fix(\([^\)]*\))?: ]] && [ "$bump" = none ]; then
    bump="patch"
  fi
done <<<"$titles"

case "$bump" in
  major) echo "$((major + 1)).0.0" ;;
  minor) echo "$major.$((minor + 1)).0" ;;
  patch) echo "$major.$minor.$((patch + 1))" ;;
  *) echo "next_version: nothing to release (no feat, fix or breaking title since v$last)" >&2; exit 1 ;;
esac
