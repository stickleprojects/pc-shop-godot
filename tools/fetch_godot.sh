#!/usr/bin/env bash
# Provides the Godot .NET build in .tools/godot/ (git-ignored) and prints the executable's path.
# The version and the zip's SHA512 are pinned in tools/godot/version.env, the one place they live.
# Order: already in dest and marked as verified against this pin; else, in a git worktree, copied from the main
# checkout's .tools/godot if that is marked the same way; else download and check the zip against the pin.
# The marker (.zip.sha512 in the folder) holds the SHA512 of the zip it came from, written only after the check, so a
# folder restored from a CI cache, or left from another pin, is never trusted unless it was verified under this one.
# CI runs the same script, so both fetch and verify the same way. Usage: tools/fetch_godot.sh [dest-dir]
#
# With --templates it provides the export templates instead: tools/fetch_godot.sh --templates [dest-dir]. The pin is
# GODOT_TEMPLATES_TPZ_SHA512 (the same version as the editor, as templates must match it). Same order: a folder marked
# as verified against this pin is reused; else the .tpz is downloaded and checked, and only the four release files
# the export needs are installed, into dest-dir/<version>.mono (default
# ${XDG_DATA_HOME:-~/.local/share}/godot/export_templates, where the editor looks). A mismatch exits 1 with nothing
# installed. Prints the folder's path.
# Test overrides: GODOT_VERSION_ENV, GODOT_BASE_URL.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=/dev/null
source "${GODOT_VERSION_ENV:-$here/godot/version.env}"

templates=0
if [ "${1:-}" = "--templates" ]; then
  templates=1
  shift
fi

if [ "$templates" -eq 1 ]; then
  dest="${1:-${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates}"
  tpz="Godot_v${GODOT_VERSION}_mono_export_templates.tpz"
  base="${GODOT_BASE_URL:-https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}}"
  # The folder name the editor looks for: the pinned version with its dash as a dot, then .mono.
  tfolder="${GODOT_VERSION//-/.}.mono"
  tdir="$dest/$tfolder"
  tmarker="$tdir/.tpz.sha512"
  wanted=(version.txt linux_release.x86_64 windows_release_x86_64.exe windows_release_x86_64_console.exe)

  if [ "$(cat "$tmarker" 2>/dev/null)" = "$GODOT_TEMPLATES_TPZ_SHA512" ]; then
    echo "fetch_godot: reusing verified templates $tfolder" >&2
    echo "$tdir"
    exit 0
  fi

  work="$(mktemp -d)"
  trap 'rm -rf "$work"' EXIT
  curl -fsSL -o "$work/$tpz" "$base/$tpz"
  actual="$(sha512sum "$work/$tpz" | cut -d' ' -f1)"
  if [ "$actual" != "$GODOT_TEMPLATES_TPZ_SHA512" ]; then
    echo "fetch_godot: $tpz does not match the pinned SHA512" >&2
    echo "  expected: $GODOT_TEMPLATES_TPZ_SHA512" >&2
    echo "  actual:   $actual" >&2
    exit 1
  fi
  mkdir -p "$work/stage"
  for f in "${wanted[@]}"; do
    unzip -q -j -o "$work/$tpz" "templates/$f" -d "$work/stage" || { echo "fetch_godot: $tpz has no templates/$f" >&2; exit 1; }
  done
  if [ "$(tr -d '[:space:]' <"$work/stage/version.txt")" != "${GODOT_VERSION//-/.}.mono" ]; then
    echo "fetch_godot: $tpz holds templates for '$(cat "$work/stage/version.txt")', not $tfolder" >&2
    exit 1
  fi
  chmod +x "$work/stage/linux_release.x86_64"
  rm -rf "${tdir:?}"
  mkdir -p "$dest"
  mv "$work/stage" "$tdir"
  echo "$actual" >"$tmarker"
  echo "$tdir"
  exit 0
fi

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

if common="$(git -C "$here" rev-parse --path-format=absolute --git-common-dir 2>/dev/null)"; then
  main_copy="$(dirname "$common")/.tools/godot/$folder"
  if [ -x "$main_copy/$(basename "$exe")" ] && [ "$(cat "$main_copy/.zip.sha512" 2>/dev/null)" = "$GODOT_MONO_ZIP_SHA512" ]; then
    mkdir -p "$dest"
    cp -a "$main_copy" "$dest/"
    echo "fetch_godot: copied verified $folder from the main checkout" >&2
    echo "$exe"
    exit 0
  fi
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
echo "$actual" >"$marker"
echo "$exe"
