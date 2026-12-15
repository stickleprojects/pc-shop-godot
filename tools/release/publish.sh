#!/usr/bin/env bash
# Publishes the release: `gh release create v<version> --target <sha> [--prerelease] --notes-file <notes> <zips>`, where gh
# creates the tag (so nothing is tagged unless this runs), then reads the Release back and fails if the tag, the
# pre-release flag, either zip or the notes in the body are wrong.
# Usage: tools/release/publish.sh <version> <sha> <true|false: pre-release> <notes-file> <windows-zip> <linux-zip>
# Needs gh (authenticated through GH_TOKEN) and jq. GH_REPO may name the repository (otherwise gh uses the checkout's).
set -euo pipefail

version="${1:?usage: publish.sh <version> <sha> <true|false> <notes-file> <windows-zip> <linux-zip>}"
sha="${2:?missing the commit sha}"
prerelease="${3:?missing the pre-release flag (true or false)}"
notes="${4:?missing the notes file}"
win_zip="${5:?missing the Windows zip}"
linux_zip="${6:?missing the Linux zip}"
tag="v$version"

die() { echo "publish: $1" >&2; exit 1; }
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || die "'$version' is not major.minor.patch"
[[ "$sha" =~ ^[0-9a-f]{40}$ ]] || die "'$sha' is not a full 40-hex commit sha"
case "$prerelease" in true | false) ;; *) die "the pre-release flag must be true or false, not '$prerelease'" ;; esac
[ -s "$notes" ] || die "notes file '$notes' is missing or empty"
[ -f "$win_zip" ] || die "no such zip $win_zip"
[ -f "$linux_zip" ] || die "no such zip $linux_zip"
[ "$(basename "$win_zip")" = "pc-shop-$version-windows-x86_64.zip" ] || die "the Windows zip is not named pc-shop-$version-windows-x86_64.zip"
[ "$(basename "$linux_zip")" = "pc-shop-$version-linux-x86_64.zip" ] || die "the Linux zip is not named pc-shop-$version-linux-x86_64.zip"

# A tag that exists already is never released over.
if gh release view "$tag" >/dev/null 2>&1; then die "a Release $tag exists already"; fi

args=(release create "$tag" --target "$sha" --title "PC Shop $version" --notes-file "$notes")
[ "$prerelease" != true ] || args+=(--prerelease)
gh "${args[@]}" "$win_zip" "$linux_zip"

# Read it back.
json="$(gh release view "$tag" --json tagName,isPrerelease,isDraft,assets,body)" || die "could not read $tag back"
[ "$(jq -r .tagName <<<"$json")" = "$tag" ] || die "read back tag '$(jq -r .tagName <<<"$json")', wanted $tag"
[ "$(jq -r .isPrerelease <<<"$json")" = "$prerelease" ] || die "read back isPrerelease=$(jq -r .isPrerelease <<<"$json"), wanted $prerelease"
[ "$(jq -r .isDraft <<<"$json")" = "false" ] || die "the Release is a draft"
for zip in "$win_zip" "$linux_zip"; do
  name="$(basename "$zip")"
  jq -e --arg n "$name" '.assets | map(.name) | index($n) != null' <<<"$json" >/dev/null || die "the Release lacks the asset $name"
done
body="$(jq -r .body <<<"$json")"
first_title="$(sed -n 's/^- //p' "$notes" | head -n 1)"
[ -n "$first_title" ] || die "the notes file lists no PR title"
grep -qF -- "$first_title" <<<"$body" || die "the Release body lacks the first PR title: $first_title"
grep -qF 'Run anyway' <<<"$body" || die "the Release body lacks the run instructions ('Run anyway')"
echo "publish: $tag is out (pre-release: $prerelease), with both zips and its notes"
