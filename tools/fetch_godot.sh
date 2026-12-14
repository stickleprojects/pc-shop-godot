#!/usr/bin/env bash
# Provides the Godot .NET build in .tools/godot/ (git-ignored) and prints the executable's path.
# The version and the zip's SHA512 are pinned in tools/godot/version.env, the one place they live.
# Order: already in dest and marked as verified against this pin; else download and check the zip against the pin.
# The marker (.zip.sha512 in the folder) holds the SHA512 of the zip it came from, written only after the check, so a
# folder restored from a CI cache, or left from another pin, is never trusted unless it was verified under this one.
# CI runs the same script, so both fetch and verify the same way. Usage: tools/fetch_godot.sh [dest-dir]
# Test overrides: GODOT_VERSION_ENV, GODOT_BASE_URL.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=/dev/null
source "${GODOT_VERSION_ENV:-$here/godot/version.env}"

dest="${1:-.tools/godot}"
zip="Godot_v${GODOT_VERSION}_mono_linux_x86_64.zip"
base="${GODOT_BASE_URL:-https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}}"
folder="Godot_v${GODOT_VERSION}_mono_linux_x86_64"
exe="$dest/$folder/Godot_v${GODOT_VERSION}_mono_linux.x86_64"
marker="$dest/$folder/.zip.sha512"

if [ -x "$exe" ] && [ "$(cat "$marker" 2>/dev/null)" = "$GODOT_MONO_ZIP_SHA512" ]; then
  echo "fetch_godot: reusing verified $folder" >&2
  echo "$exe"
  exit 0
fi
rm -rf "${dest:?}/$folder"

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
echo "$actual" >"$marker"
echo "$exe"
