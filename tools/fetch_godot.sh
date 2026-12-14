#!/usr/bin/env bash
# Provides the Godot .NET build in .tools/godot/ (git-ignored) and prints the executable's path.
# The version and the zip's SHA512 are pinned in tools/godot/version.env, the one place they live.
# Order: already in dest; a baked copy (GODOT_BAKED_ROOT/<version>/, default /opt/godot) whose
# zip.sha512 matches the pin; else download and check the zip against the pin.
# CI runs the same script, so both fetch and verify the same way. Usage: tools/fetch_godot.sh [dest-dir]
# Test overrides: GODOT_VERSION_ENV, GODOT_BAKED_ROOT, GODOT_BASE_URL.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=/dev/null
source "${GODOT_VERSION_ENV:-$here/godot/version.env}"

dest="${1:-.tools/godot}"
baked_root="${GODOT_BAKED_ROOT:-/opt/godot}"
zip="Godot_v${GODOT_VERSION}_mono_linux_x86_64.zip"
base="${GODOT_BASE_URL:-https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}}"
folder="Godot_v${GODOT_VERSION}_mono_linux_x86_64"
exe="$dest/$folder/Godot_v${GODOT_VERSION}_mono_linux.x86_64"

if [ -x "$exe" ]; then
  echo "$exe"
  exit 0
fi

baked="$baked_root/$GODOT_VERSION"
if [ -r "$baked/zip.sha512" ] && [ "$(tr -d '[:space:]' <"$baked/zip.sha512")" = "$GODOT_MONO_ZIP_SHA512" ] \
  && [ -x "$baked/$folder/Godot_v${GODOT_VERSION}_mono_linux.x86_64" ]; then
  mkdir -p "$dest"
  ln -sfn "$baked/$folder" "$dest/$folder"
  echo "fetch_godot: using baked Godot at $baked/$folder" >&2
  echo "$exe"
  exit 0
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
curl -fsSL -o "$work/$zip" "$base/$zip"
actual="$(sha512sum "$work/$zip" | cut -d' ' -f1)"
if [ "$actual" != "$GODOT_MONO_ZIP_SHA512" ]; then
  echo "fetch_godot: $zip does not match the pinned SHA512" >&2
  echo "  expected: $GODOT_MONO_ZIP_SHA512" >&2
  echo "  actual:   $actual" >&2
  exit 1
fi
mkdir -p "$dest"
unzip -q -o "$work/$zip" -d "$dest"
chmod +x "$exe"
echo "$exe"
