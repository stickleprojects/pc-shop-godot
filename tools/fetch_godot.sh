#!/usr/bin/env bash
# Downloads the Godot .NET build into .tools/godot/ (git-ignored), checked against SHA512-SUMS.txt.
# CI runs the same script, so both fetch and verify the same way. Usage: tools/fetch_godot.sh [dest-dir]
set -euo pipefail

version="${GODOT_VERSION:-4.7.2-stable}"
dest="${1:-.tools/godot}"
zip="Godot_v${version}_mono_linux_x86_64.zip"
base="https://github.com/godotengine/godot-builds/releases/download/${version}"
exe="$dest/Godot_v${version}_mono_linux_x86_64/Godot_v${version}_mono_linux.x86_64"

if [ -x "$exe" ]; then
  echo "$exe"
  exit 0
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
curl -fsSL -o "$work/$zip" "$base/$zip"
curl -fsSL -o "$work/SHA512-SUMS.txt" "$base/SHA512-SUMS.txt"
(cd "$work" && grep -F " $zip" SHA512-SUMS.txt | sha512sum -c - >&2)
mkdir -p "$dest"
unzip -q -o "$work/$zip" -d "$dest"
chmod +x "$exe"
echo "$exe"
