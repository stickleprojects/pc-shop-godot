#!/usr/bin/env bash
# Packages one exported build as a release zip: the export folder (build/<os>/), plus CREDITS.txt, NOTICES.txt,
# HOW-TO-RUN.txt and RELEASE-NOTES.txt, all under one folder named like the zip.
# Usage: tools/release/package.sh <windows|linux> <version> <release-notes-file> [out-dir]   (out-dir defaults to build/)
# Prints the zip's path. Test overrides: PACKAGE_ROOT (the repo root), DOTNET_ROOT (where the .NET runtime's notices are).
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="${PACKAGE_ROOT:-$(cd "$here/../.." && pwd)}"
os="${1:?usage: package.sh <windows|linux> <version> <release-notes-file> [out-dir]}"
version="${2:?missing version}"
notes="${3:?missing release notes file}"
out="${4:-$root/build}"
case "$os" in windows | linux) ;; *) echo "package: the OS must be windows or linux, not '$os'" >&2; exit 1 ;; esac
[ -s "$notes" ] || { echo "package: release notes file '$notes' is missing or empty" >&2; exit 1; }
export_dir="$root/build/$os"
[ -d "$export_dir" ] && [ -n "$(ls -A "$export_dir")" ] || { echo "package: nothing exported in $export_dir" >&2; exit 1; }

# The self-contained .NET runtime ships in the zip, so its licence and third-party notices do too. The dotnet root is
# DOTNET_ROOT, else where `dotnet` really lives (the names differ in case between distributions).
dotnet_root="${DOTNET_ROOT:-}"
if [ -z "$dotnet_root" ]; then
  dotnet_bin="$(command -v dotnet || true)"
  [ -n "$dotnet_bin" ] || { echo "package: no dotnet found for the runtime's notices (set DOTNET_ROOT)" >&2; exit 1; }
  dotnet_root="$(dirname "$(readlink -f "$dotnet_bin")")"
fi
runtime_file() { find "$dotnet_root" -maxdepth 1 -iname "$1" | head -1; }
runtime_licence="$(runtime_file LICENSE.txt)"
runtime_third="$(runtime_file ThirdPartyNotices.txt)"
[ -n "$runtime_licence" ] && [ -n "$runtime_third" ] || { echo "package: $dotnet_root lacks the .NET runtime's LICENSE or ThirdPartyNotices" >&2; exit 1; }

name="pc-shop-$version-$os-x86_64"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage/$name"
cp -a "$export_dir/." "$stage/$name/"
"$here/credits.sh" "$root" >"$stage/$name/CREDITS.txt"
{
  echo "PC Shop: licences and third-party notices"
  printf '\n==== Godot Engine: LICENSE.txt ====\n\n'
  cat "$here/notices/LICENSE.txt"
  printf '\n==== Godot Engine: COPYRIGHT.txt (third-party components) ====\n\n'
  cat "$here/notices/COPYRIGHT.txt"
  printf '\n==== .NET runtime: LICENSE ====\n\n'
  cat "$runtime_licence"
  printf '\n==== .NET runtime: ThirdPartyNotices ====\n\n'
  cat "$runtime_third"
} >"$stage/$name/NOTICES.txt"
"$here/release_notes.sh" --how-to-run "$version" >"$stage/$name/HOW-TO-RUN.txt"
cp "$notes" "$stage/$name/RELEASE-NOTES.txt"

mkdir -p "$out"
zip_path="$(cd "$out" && pwd)/$name.zip"
rm -f "$zip_path"
(cd "$stage" && zip -q -r -X "$zip_path" "$name")
echo "$zip_path"
