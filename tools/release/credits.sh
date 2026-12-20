#!/usr/bin/env bash
# Prints CREDITS.txt: one entry per src/Game/assets/**/README.md, named from the game's folder, with that README's text. Fails (exit 1) naming any README that
# gives neither a "Made for this project" statement nor all three of the Source, Author and Licence lines.
# Usage: tools/release/credits.sh [repo-root]
set -euo pipefail

root="${1:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
game="$root/src/Game"
mapfile -t readmes < <(cd "$game" && find assets -name README.md | sort)
[ "${#readmes[@]}" -gt 0 ] || { echo "credits: no assets/**/README.md found under $game" >&2; exit 1; }

bad=0
for r in "${readmes[@]}"; do
  f="$game/$r"
  if grep -qiF 'made for this project' "$f"; then continue; fi
  for field in Source Author Licence; do
    if ! grep -qE "^[-*] \*\*$field:\*\*" "$f"; then
      echo "credits: $r lacks a '- **$field:**' line" >&2
      bad=1
    fi
  done
done
[ "$bad" -eq 0 ] || exit 1

echo "PC Shop: credits for the assets"
for r in "${readmes[@]}"; do
  printf '\n==== %s ====\n\n' "$r"
  cat "$game/$r"
done
