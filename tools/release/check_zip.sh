#!/usr/bin/env bash
# Checks a release zip: the game, its own .NET runtime, the four text files, every shipped part's part.json and model (and every prop's model) in PcShop.pck, and nothing from the test tooling.
# Exits 1 listing every fault. Usage: tools/release/check_zip.sh <zip> <windows|linux>
set -uo pipefail

# shellcheck source=tools/release/run_steps.sh
source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/run_steps.sh" || exit 1

zip="${1:?usage: check_zip.sh <zip> <windows|linux>}"
os="${2:?usage: check_zip.sh <zip> <windows|linux>}"
[ -f "$zip" ] || { echo "check_zip: no such zip $zip" >&2; exit 1; }
case "$os" in
  windows) game='PcShop\.exe' hostfxr='hostfxr\.dll' ;;
  linux) game='PcShop\.x86_64' hostfxr='libhostfxr\.so' ;;
  *) echo "check_zip: the OS must be windows or linux, not '$os'" >&2; exit 1 ;;
esac
list="$(unzip -Z1 "$zip")" || { echo "check_zip: $zip is not a readable zip" >&2; exit 1; }
bad=0
fault() { echo "check_zip: $zip: $1" >&2; bad=1; }
has() { grep -qE "$1" <<<"$list"; }

has "^[^/]+/$game\$" || fault "no $game at the top of the folder"
[ "$os" != windows ] || has '^[^/]+/PcShop\.console\.exe$' || fault "no PcShop.console.exe (the console wrapper the Windows smoke test runs)"
has '^[^/]+/PcShop\.pck$' || fault "no PcShop.pck"
# a self-contained .NET export puts the runtime in the data_PcShop_* folder beside the game
has "/data_PcShop_[^/]+/System\.Private\.CoreLib\.dll\$" || fault "no bundled .NET runtime (System.Private.CoreLib.dll in data_PcShop_*)"
has "/data_PcShop_[^/]+/$hostfxr\$" || fault "no bundled .NET host (hostfxr) in data_PcShop_*"
for f in CREDITS.txt NOTICES.txt HOW-TO-RUN.txt RELEASE-NOTES.txt; do
  has "^[^/]+/$f\$" || fault "no $f"
done
if has '^[^/]+/NOTICES\.txt$'; then
  notices="$(unzip -p "$zip" '*/NOTICES.txt')"
  grep -qF 'Permission is hereby granted, free of charge' <<<"$notices" || fault "NOTICES.txt lacks Godot's MIT licence text"
  grep -qF 'Copyright (c)' <<<"$notices" || fault "NOTICES.txt lacks the copyright line"
fi
for f in HOW-TO-RUN.txt RELEASE-NOTES.txt; do
  has "^[^/]+/$f\$" || continue # reported above
  text="$(unzip -p "$zip" "*/$f")"
  for needed in "${run_steps[@]}"; do grep -qF -- "$needed" <<<"$text" || fault "$f lacks '$needed'"; done
done
# every part's part.json and model, and every prop's model, are in the pck: the pck stores a json under its plain path and an imported model under res://
if has '^[^/]+/PcShop\.pck$'; then
  game="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../src/Game" && pwd)" # res:// in the pck is this folder
  in_pck="$(unzip -p "$zip" '*/PcShop.pck' | grep -aoE '(res://)?assets/(parts|props)/[A-Za-z0-9_./-]*\.(json|glb)' | sort -u)"
  while IFS= read -r file; do
    folder="${file#"$game/"}"
    folder="${folder%/part.json}"
    grep -qxF "$folder/part.json" <<<"$in_pck" || fault "PcShop.pck lacks $folder/part.json"
    grep -qxF "res://$folder/model.glb" <<<"$in_pck" || fault "PcShop.pck lacks the model of $folder"
  done < <(find "$game/assets/parts" -name part.json | sort)
  while IFS= read -r file; do
    folder="${file#"$game/"}"
    folder="${folder%/model.glb}"
    grep -qxF "res://$folder/model.glb" <<<"$in_pck" || fault "PcShop.pck lacks the model of $folder"
  done < <(find "$game/assets/props" -name model.glb | sort)
fi
# no test code or test tooling
if grep -nE '(^|/)tests?/|gdunit|xunit|Microsoft\.NET\.Test\.Sdk|testhost|Microsoft\.TestPlatform|coverlet' -i <<<"$list" >/dev/null; then
  fault "test files in the zip: $(grep -E '(^|/)tests?/|gdunit|xunit|Microsoft\.NET\.Test\.Sdk|testhost|Microsoft\.TestPlatform|coverlet' -i <<<"$list" | head -5 | tr '\n' ' ')"
fi

[ "$bad" -eq 0 ] || exit 1
echo "check_zip: $zip is complete ($(wc -l <<<"$list") entries, $(du -h "$zip" | cut -f1))"
