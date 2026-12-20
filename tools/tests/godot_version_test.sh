#!/usr/bin/env bash
# Checks that the Godot version is the same everywhere it appears (AC28): GODOT_VERSION in tools/godot/version.env
# (the one pinned version, such as 4.7.2-stable), the GodotSharp package in src/Core/PcShop.Core.csproj, and the
# Godot.NET.Sdk in src/Game/PcShop.csproj and tests/InEngine/PcShop.Game.Tests.csproj. Also that the core references no other Godot package (GodotSharpEditor, Godot.NET.Sdk).
# It checks itself too, against copies of the files with a wrong version and with an extra package.
# Usage: tools/tests/godot_version_test.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# check_tree DIR: prints what is wrong with the version files under DIR; returns non-zero if anything is.
check_tree() {
  local dir="$1" want core_pkg game_sdk tests_sdk bad=0
  want="$(sed -n 's/^GODOT_VERSION=\([0-9][0-9.]*\).*/\1/p' "$dir/tools/godot/version.env")"
  [ -n "$want" ] || { echo "no GODOT_VERSION in version.env"; return 1; }
  core_pkg="$(sed -n 's/.*<PackageReference Include="GodotSharp" Version="\([^"]*\)".*/\1/p' "$dir/src/Core/PcShop.Core.csproj")"
  game_sdk="$(sed -n 's/.*Sdk="Godot\.NET\.Sdk\/\([^"]*\)".*/\1/p' "$dir/src/Game/PcShop.csproj")"
  tests_sdk="$(sed -n 's/.*Sdk="Godot\.NET\.Sdk\/\([^"]*\)".*/\1/p' "$dir/tests/InEngine/PcShop.Game.Tests.csproj")"
  [ "$tests_sdk" = "$want" ] || { echo "tests/InEngine/PcShop.Game.Tests.csproj has Godot.NET.Sdk '$tests_sdk', version.env has '$want'"; bad=1; }
  [ "$core_pkg" = "$want" ] || { echo "src/Core/PcShop.Core.csproj has GodotSharp '$core_pkg', version.env has '$want'"; bad=1; }
  [ "$game_sdk" = "$want" ] || { echo "src/Game/PcShop.csproj has Godot.NET.Sdk '$game_sdk', version.env has '$want'"; bad=1; }
  if grep -q 'GodotSharpEditor\|Godot\.NET\.Sdk' "$dir/src/Core/PcShop.Core.csproj"; then
    echo "src/Core/PcShop.Core.csproj references a Godot package besides GodotSharp"
    bad=1
  fi
  return "$bad"
}

# A copy of the version files, to break on purpose.
copy_tree() {
  local d="$1"
  mkdir -p "$d/tools/godot" "$d/src/Core" "$d/src/Game" "$d/tests/InEngine"
  cp "$root/tests/InEngine/PcShop.Game.Tests.csproj" "$d/tests/InEngine/"
  cp "$root/tools/godot/version.env" "$d/tools/godot/"
  cp "$root/src/Game/PcShop.csproj" "$d/src/Game/"
  cp "$root/src/Core/PcShop.Core.csproj" "$d/src/Core/"
}

versions_match() { check_tree "$root"; }

detects_core_version_drift() {
  local d="$tmp/core-drift" out
  copy_tree "$d"
  sed -i 's|\(<PackageReference Include="GodotSharp" Version="\)[^"]*|\19.9.9|' "$d/src/Core/PcShop.Core.csproj"
  out="$(check_tree "$d")" && { echo "a wrong GodotSharp version passed"; return 1; }
  grep -q "GodotSharp '9.9.9'" <<<"$out" || { echo "message does not name the wrong version: $out"; return 1; }
}

detects_game_sdk_drift() {
  local d="$tmp/sdk-drift" out
  copy_tree "$d"
  sed -i 's|Godot.NET.Sdk/[0-9.]*|Godot.NET.Sdk/9.9.9|' "$d/src/Game/PcShop.csproj"
  out="$(check_tree "$d")" && { echo "a wrong Godot.NET.Sdk version passed"; return 1; }
  grep -q "Godot.NET.Sdk '9.9.9'" <<<"$out" || { echo "message does not name the wrong version: $out"; return 1; }
}

detects_game_tests_sdk_drift() {
  local d="$tmp/tests-sdk-drift" out
  copy_tree "$d"
  sed -i 's|Godot.NET.Sdk/[0-9.]*|Godot.NET.Sdk/9.9.9|' "$d/tests/InEngine/PcShop.Game.Tests.csproj"
  out="$(check_tree "$d")" && { echo "a wrong Godot.NET.Sdk version in tests/InEngine passed"; return 1; }
  grep -q "tests/InEngine/PcShop.Game.Tests.csproj has Godot.NET.Sdk '9.9.9'" <<<"$out" || { echo "message does not name the wrong version: $out"; return 1; }
}

detects_extra_godot_package() {
  local d="$tmp/extra" out
  copy_tree "$d"
  sed -i 's|</Project>|  <ItemGroup><PackageReference Include="GodotSharpEditor" Version="0.0.0" /></ItemGroup>\n</Project>|' "$d/src/Core/PcShop.Core.csproj"
  out="$(check_tree "$d")" && { echo "an extra Godot package passed"; return 1; }
  grep -q "besides GodotSharp" <<<"$out" || { echo "message does not name the package problem: $out"; return 1; }
}

run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

for c in versions_match detects_core_version_drift detects_game_sdk_drift detects_game_tests_sdk_drift detects_extra_godot_package; do
  run_case "$c"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
