#!/usr/bin/env bash
# Tests for the export side of the release (0007 M3): export_presets.cfg, the ready line in Bench.cs, and
# tools/release/{smoke,hide_dotnet,package,check_zip}.sh. Offline: fake game executables, a fake .NET folder, fixture zips.
# Prints PASS/FAIL per case; exits non-zero if any fails. Usage: tools/tests/export_scripts_test.sh
# shellcheck disable=SC2016,SC2015 # fake games are single-quoted scripts; A && B || C is how the cases report
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
rel="$root/tools/release"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() {
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}
run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

# ---- the game's export_presets.cfg and project.godot (AC1, AC20), the ready line (AC10)
presets() {
  local f="$root/src/Game/export_presets.cfg"
  [ -f "$f" ] || { echo "no src/Game/export_presets.cfg"; return 1; }
  grep -qx 'name="Windows Desktop"' "$f" && grep -qx 'platform="Windows Desktop"' "$f" || { echo "no Windows Desktop preset"; return 1; }
  grep -qx 'name="Linux"' "$f" && grep -qx 'platform="Linux"' "$f" || { echo "no Linux preset"; return 1; }
  [ "$(grep -cx 'binary_format/architecture="x86_64"' "$f")" -eq 2 ] || { echo "both presets must be x86_64"; return 1; }
  grep -qx 'codesign/enable=false' "$f" || { echo "Windows codesign is not off"; return 1; }
  grep -qx 'debug/export_console_wrapper=2' "$f" || { echo "the Windows console wrapper is not exported in release builds"; return 1; }
  grep -qx 'export_path="../../build/windows/PcShop.exe"' "$f" || { echo "wrong Windows export path"; return 1; }
  grep -qx 'export_path="../../build/linux/PcShop.x86_64"' "$f" || { echo "wrong Linux export path"; return 1; }
  grep -qx 'binary_format/embed_pck=false' "$f" || { echo "the pck must be a separate file (check_zip looks for PcShop.pck)"; return 1; }
  grep -qx 'dotnet/include_scripts_content=false' "$f" || { echo "scripts content is exported"; return 1; }
  # the game's folder holds no test code to leave out; the part bench's window stays out
  [ "$(grep -c '^exclude_filter="\*\.md, Workbench/PartBenchWindow\.cs, ' "$f")" -eq 2 ] || { echo "the bench's window is not excluded from both exports"; return 1; }
  [ -z "$(find "$root/src/Game" -name '*Test*.cs' -not -path '*/.godot/*')" ] || { echo "the game's folder holds test code"; return 1; }
  grep -qx 'renderer/rendering_method="gl_compatibility"' "$root/src/Game/project.godot" || { echo "project is not Compatibility"; return 1; }
  git -C "$root" check-ignore -q build/linux/PcShop.x86_64 || { echo "build/ is not git-ignored"; return 1; }
}

# 0013: Windows draws through Direct3D 11 (ANGLE), and no other platform's driver is set.
windows_draws_through_direct3d() {
  local rendering
  rendering="$(sed -n '/^\[rendering\]$/,/^\[/p' "$root/src/Game/project.godot")"
  grep -qx 'gl_compatibility/driver.windows="opengl3_angle"' <<<"$rendering" || { echo "the Windows driver is not opengl3_angle"; return 1; }
  ! grep -E '^gl_compatibility/driver(\.linuxbsd)?=' <<<"$rendering" || { echo "a driver is set beyond Windows"; return 1; }
}

ready_line_matches_main() {
  local expected
  expected="$(sed -n "s/^ready='\(.*\)'\$/\1/p" "$rel/smoke.sh")"
  [ -n "$expected" ] || { echo "smoke.sh has no ready line"; return 1; }
  grep -qF "ReadyLine = \"$expected\"" "$root/src/Game/Workbench/Bench.cs" || { echo "Bench.cs does not define ReadyLine as '$expected'"; return 1; }
  grep -qF 'GD.Print(ReadyLine);' "$root/src/Game/Workbench/Bench.cs" || { echo "Bench.cs does not print ReadyLine"; return 1; }
}

# ---- smoke.sh with fake game executables. Each fake logs to the file given after --log-file.
fake_game() { # name, body: a script that gets $LOG set to the --log-file path
  local f="$tmp/$1"
  {
    printf '#!/bin/bash\nARGS="$*"\nwhile [ $# -gt 0 ]; do [ "$1" = --log-file ] && LOG="$2"; shift; done\n'
    printf '%s\n' "$2"
  } >"$f"
  chmod +x "$f"
  echo "$f"
}
smoke() { "$rel/smoke.sh" "$1" 3; } # exe

smoke_ready() {
  local g out
  g="$(fake_game ready 'echo "PcShop: main scene ready" >"$LOG"; exit 0')"
  out="$(smoke "$g" 2>&1)" || { echo "failed: $out"; return 1; }
  grep -q 'no errors' <<<"$out" || { echo "no pass message"; return 1; }
}
smoke_ready_on_stdout() {
  local g
  g="$(fake_game ready_stdout 'echo "PcShop: main scene ready"; : >"$LOG"; exit 0')"
  smoke "$g" >/dev/null 2>&1 || { echo "the ready line on stdout was not accepted"; return 1; }
}
smoke_must_fail() { # name, body, text the failure message must have
  local g out
  g="$(fake_game "$1" "$2")"
  out="$(smoke "$g" 2>&1)" && { echo "passed, but must fail"; return 1; }
  grep -qF "$3" <<<"$out" || { echo "failure lacks '$3': $out"; return 1; }
}
smoke_engine_error() { smoke_must_fail err 'echo "PcShop: main scene ready" >"$LOG"; echo "ERROR: Condition x failed." >>"$LOG"; exit 0' "errors in the log"; }
smoke_script_error() { smoke_must_fail scr 'echo "PcShop: main scene ready" >"$LOG"; echo "SCRIPT ERROR: Parse Error" >>"$LOG"; exit 0' "errors in the log"; }
smoke_unhandled() { smoke_must_fail unh 'echo "PcShop: main scene ready" >"$LOG"; echo "Unhandled exception. System.X" >&2; exit 0' "errors in the log"; }
smoke_early_exit() { smoke_must_fail early 'echo "PcShop: main scene ready" >"$LOG"; exit 3' "exited with code 3"; }
smoke_crash_no_log() { smoke_must_fail crash 'exit 134' "exited with code 134"; }
smoke_never_ready() { smoke_must_fail never 'echo "loading..." >"$LOG"; exit 0' "never appeared"; }
smoke_missing_exe() { "$rel/smoke.sh" "$tmp/does-not-exist" >/dev/null 2>&1 && { echo "passed with no exe"; return 1; } || return 0; }
smoke_sees_no_dotnet() { # the fake fails whenever it can see dotnet; the caller's environment has it all
  local g bin out
  bin="$tmp/dn/bin"
  mkdir -p "$bin" "$tmp/dn/root"
  printf '#!/bin/sh\necho fake dotnet\n' >"$bin/dotnet"
  chmod +x "$bin/dotnet"
  g="$(fake_game blind 'if command -v dotnet >/dev/null 2>&1; then echo "saw dotnet" >&2; exit 7; fi
[ -z "${DOTNET_ROOT:-}" ] || { echo "saw DOTNET_ROOT" >&2; exit 8; }
[ "${DOTNET_MULTILEVEL_LOOKUP:-}" = 0 ] || { echo "multilevel lookup is on" >&2; exit 9; }
echo "PcShop: main scene ready" >"$LOG"; exit 0')"
  out="$(PATH="$bin:$PATH" DOTNET_ROOT="$tmp/dn/root" smoke "$g" 2>&1)" || { echo "the game could see .NET: $out"; return 1; }
  # and the fake itself does fail when it can see it (the check is live)
  PATH="$bin" "$g" --log-file "$tmp/x.log" >/dev/null 2>&1 && { echo "the fake does not detect dotnet"; return 1; }
  return 0
}
smoke_passes_audio_dummy() {
  local g
  g="$(fake_game audio 'case "$ARGS" in *"--audio-driver Dummy"*) ;; *) echo "no dummy audio" >&2; exit 5 ;; esac
echo "PcShop: main scene ready" >"$LOG"; exit 0')"
  smoke "$g" >/dev/null 2>&1 || { echo "the game was not started with --audio-driver Dummy"; return 1; }
}

# 0013: the smoke test of a Windows build (a .exe) passes only when the game drew through Direct3D 11.
opengl_log='echo "OpenGL API 4.1 (Core Profile) Mesa 24.0.2 - Compatibility - Using Device: Mesa - SVGA3D" >"$LOG"'
direct3d_log='echo "OpenGL API OpenGL ES 3.0 (ANGLE 2.1.1) - Compatibility - Using Device: Google Inc. - ANGLE (VirtualBox Graphics Adapter (WDDM) Direct3D11 vs_5_0 ps_5_0)" >"$LOG"'
ready_log='echo "PcShop: main scene ready" >>"$LOG"; exit 0'
smoke_windows_needs_direct3d() { smoke_must_fail opengl.exe "$opengl_log; $ready_log" "Direct3D 11"; }
smoke_windows_direct3d_passes() {
  local out
  out="$(smoke "$(fake_game direct3d.exe "$direct3d_log; $ready_log")" 2>&1)" || { echo "failed: $out"; return 1; }
}
smoke_linux_opengl_passes() {
  local out
  out="$(smoke "$(fake_game opengl.x86_64 "$opengl_log; $ready_log")" 2>&1)" || { echo "failed: $out"; return 1; }
}

# The hide tests run with a PATH of their own: the fixture's bin and a folder of links to the few tools the script needs.
# The laptop's real dotnet (/usr/bin/dotnet) must never be on it, because hide_dotnet.sh moves what it finds.
safebin="$tmp/safebin"
mkdir -p "$safebin"
for t in bash env mv rm readlink dirname uname sudo tr; do
  p="$(command -v "$t" || true)"
  [ -z "$p" ] || ln -sf "$p" "$safebin/$t"
done
# ---- hide_dotnet.sh against a fake .NET folder and a fake dotnet on PATH
hide_fixture() { # name: a folder with dotnet in it, and a PATH shim linking to it
  local d="$tmp/hide_$1"
  rm -rf "$d"
  mkdir -p "$d/usr/share/dotnet" "$d/bin"
  printf '#!/bin/sh\necho fake dotnet\n' >"$d/usr/share/dotnet/dotnet"
  chmod +x "$d/usr/share/dotnet/dotnet"
  ln -s "$d/usr/share/dotnet/dotnet" "$d/bin/dotnet"
  echo "$d"
}
hide_moves_folder_and_shim() {
  local d out
  d="$(hide_fixture ok)"
  out="$(HIDE_DOTNET_SUDO='' HIDE_DOTNET_DIRS="$d/usr/share/dotnet" PATH="$d/bin:$safebin" "$rel/hide_dotnet.sh" 2>&1)" || { echo "failed: $out"; return 1; }
  [ ! -e "$d/usr/share/dotnet" ] || { echo "the .NET folder is still there"; return 1; }
  [ -e "$d/usr/share/dotnet.hidden/dotnet" ] || { echo "the folder was not kept as .hidden"; return 1; }
  PATH="$d/bin:$safebin" command -v dotnet >/dev/null && { echo "dotnet is still found on PATH"; return 1; }
  grep -q 'dotnet is gone' <<<"$out" || { echo "no 'gone' message"; return 1; }
}
hide_shim_outside_the_folder() { # a dotnet on PATH that is not in the listed folder is found and moved too
  local d out
  d="$(hide_fixture shim)"
  out="$(HIDE_DOTNET_SUDO='' HIDE_DOTNET_DIRS="$d/not-there" PATH="$d/bin:$safebin" "$rel/hide_dotnet.sh" 2>&1)" || { echo "failed: $out"; return 1; }
  PATH="$d/bin:$safebin" command -v dotnet >/dev/null && { echo "dotnet still visible"; return 1; }
  return 0
}
hide_fails_when_it_cannot_move() {
  local d
  d="$(hide_fixture stuck)"
  HIDE_DOTNET_SUDO=false HIDE_DOTNET_DIRS="$d/usr/share/dotnet" PATH="$d/bin:$safebin" "$rel/hide_dotnet.sh" >/dev/null 2>&1 && { echo "passed though nothing could be moved"; return 1; }
  [ -e "$d/usr/share/dotnet/dotnet" ] || { echo "the folder was damaged"; return 1; }
}
hide_nothing_to_hide() {
  local out
  out="$(HIDE_DOTNET_SUDO='' HIDE_DOTNET_DIRS="$tmp/none" PATH="$safebin" "$rel/hide_dotnet.sh" 2>&1)" || { echo "failed on a machine with no .NET: $out"; return 1; }
  return 0
}

# ---- package.sh and check_zip.sh on fixture exports
pck_names() { # what a real pck holds of the parts: a json under its plain path, a model under res:// (the file is a list, not a real pck)
  local file folder
  echo pck
  while IFS= read -r file; do
    folder="${file#"$root/src/Game/"}"
    folder="${folder%/part.json}"
    echo "$folder/part.json"
    echo "res://$folder/model.glb"
  done < <(find "$root/src/Game/assets/parts" -name part.json | sort)
  while IFS= read -r file; do
    echo "res://${file#"$root/src/Game/"}"
  done < <(find "$root/src/Game/assets/props" -name model.glb | sort)
}
make_export() { # os, dir: an export folder with a runtime in it, like a self-contained Godot .NET export
  local os="$1" dir="$2" exe host
  if [ "$os" = windows ]; then exe=PcShop.exe host=hostfxr.dll; else exe=PcShop.x86_64 host=libhostfxr.so; fi
  rm -rf "$dir"
  mkdir -p "$dir/data_PcShop_${os}_x86_64"
  echo game >"$dir/$exe"
  pck_names >"$dir/PcShop.pck"
  echo x >"$dir/data_PcShop_${os}_x86_64/System.Private.CoreLib.dll"
  echo x >"$dir/data_PcShop_${os}_x86_64/$host"
  echo x >"$dir/data_PcShop_${os}_x86_64/PcShop.dll"
  if [ "$os" = windows ]; then echo console >"$dir/PcShop.console.exe"; fi
}
pkg_root="$tmp/pkgroot"
mkdir -p "$pkg_root/src/Game/assets/models" "$tmp/dotnet_root" "$tmp/out"
printf '# Models\n\nMade for this project.\n' >"$pkg_root/src/Game/assets/models/README.md"
printf 'MIT dotnet licence\n' >"$tmp/dotnet_root/LICENSE.txt"
printf 'dotnet third party\n' >"$tmp/dotnet_root/ThirdPartyNotices.txt"
echo 'feat: a' | "$rel/release_notes.sh" 1.2.3 >"$tmp/notes.md"
package() { # os [out-name]: prints zip path
  PACKAGE_ROOT="$pkg_root" DOTNET_ROOT="$tmp/dotnet_root" "$rel/package.sh" "$1" 1.2.3 "$tmp/notes.md" "$tmp/out/${2:-$1}"
}
good_zip() { # os name
  make_export "$1" "$pkg_root/build/$1"
  package "$1" "$2"
}
check() { "$rel/check_zip.sh" "$1" "$2"; }

package_contents() {
  local z names os
  for os in linux windows; do
    z="$(good_zip $os ok_$os)" || { echo "package.sh failed for $os"; return 1; }
    [ "$(basename "$z")" = "pc-shop-1.2.3-$os-x86_64.zip" ] || { echo "wrong zip name $z"; return 1; }
    names="$(unzip -Z1 "$z")"
    for f in CREDITS.txt NOTICES.txt HOW-TO-RUN.txt RELEASE-NOTES.txt PcShop.pck; do
      grep -qx "pc-shop-1.2.3-$os-x86_64/$f" <<<"$names" || { echo "$os zip lacks $f"; return 1; }
    done
    unzip -p "$z" '*/HOW-TO-RUN.txt' | grep -q 'Run anyway' || { echo "HOW-TO-RUN.txt lacks the SmartScreen step"; return 1; }
    unzip -p "$z" '*/NOTICES.txt' | grep -q 'dotnet third party' || { echo "NOTICES.txt lacks the .NET runtime's notices"; return 1; }
    unzip -p "$z" '*/RELEASE-NOTES.txt' | grep -q 'feat: a' || { echo "RELEASE-NOTES.txt is not the notes"; return 1; }
    check "$z" "$os" >/dev/null 2>&1 || { echo "check_zip rejects a good $os zip: $(check "$z" "$os" 2>&1)"; return 1; }
  done
}
package_refuses_bad_input() {
  make_export linux "$pkg_root/build/linux"
  PACKAGE_ROOT="$pkg_root" DOTNET_ROOT="$tmp/dotnet_root" "$rel/package.sh" linux 1.2.3 "$tmp/missing-notes" "$tmp/out/x" >/dev/null 2>&1 && { echo "missing notes accepted"; return 1; }
  PACKAGE_ROOT="$pkg_root" DOTNET_ROOT="$tmp/dotnet_root" "$rel/package.sh" macos 1.2.3 "$tmp/notes.md" "$tmp/out/x" >/dev/null 2>&1 && { echo "unknown OS accepted"; return 1; }
  rm -rf "$pkg_root/build/linux"
  PACKAGE_ROOT="$pkg_root" DOTNET_ROOT="$tmp/dotnet_root" "$rel/package.sh" linux 1.2.3 "$tmp/notes.md" "$tmp/out/x" >/dev/null 2>&1 && { echo "an empty export was packaged"; return 1; }
  make_export linux "$pkg_root/build/linux"
  rm "$tmp/dotnet_root/ThirdPartyNotices.txt"
  PACKAGE_ROOT="$pkg_root" DOTNET_ROOT="$tmp/dotnet_root" "$rel/package.sh" linux 1.2.3 "$tmp/notes.md" "$tmp/out/x" >/dev/null 2>&1
  local rc=$?
  printf 'dotnet third party\n' >"$tmp/dotnet_root/ThirdPartyNotices.txt"
  [ "$rc" -ne 0 ] || { echo "packaged without the .NET runtime's notices"; return 1; }
}
zip_must_fail() { # os, mutation function name, text the message must have
  local dir="$pkg_root/build/$1" z out
  make_export "$1" "$dir"
  "$2" "$dir"
  z="$(package "$1" "bad_$2")" || { echo "package.sh failed"; return 1; }
  out="$(check "$z" "$1" 2>&1)" && { echo "check_zip passed a zip that $2"; return 1; }
  grep -qF "$3" <<<"$out" || { echo "message lacks '$3': $out"; return 1; }
}
m_no_corelib() { rm "$1"/data_PcShop_*/System.Private.CoreLib.dll; }
m_no_hostfxr() { rm "$1"/data_PcShop_*/*hostfxr*; }
m_tests_dir() { mkdir -p "$1/tests/InEngine" && echo x >"$1/tests/InEngine/FullLoopTest.cs"; }
runtime_dir() { echo "$1"/data_PcShop_*; }
m_gdunit() { echo x >"$(runtime_dir "$1")/gdUnit4.api.dll"; }
m_xunit() { echo x >"$(runtime_dir "$1")/xunit.core.dll"; }
m_testsdk() { echo x >"$(runtime_dir "$1")/Microsoft.NET.Test.Sdk.dll"; }
m_testhost() { echo x >"$(runtime_dir "$1")/testhost.dll"; }
m_no_console() { rm "$1/PcShop.console.exe"; }
m_no_pck() { rm "$1/PcShop.pck"; }
zip_no_runtime() { zip_must_fail linux m_no_corelib "no bundled .NET runtime" && zip_must_fail windows m_no_corelib "no bundled .NET runtime" && zip_must_fail linux m_no_hostfxr "hostfxr"; }
zip_test_files() {
  zip_must_fail linux m_tests_dir "test files" && zip_must_fail linux m_gdunit "test files" && zip_must_fail linux m_xunit "test files" \
    && zip_must_fail windows m_testsdk "test files" && zip_must_fail windows m_testhost "test files"
}
zip_no_console() { zip_must_fail windows m_no_console "no PcShop.console.exe"; }
m_pck_lacks_a_part_json() { pck_names | grep -v 'base/fan/f80/part.json' >"$1/PcShop.pck"; }
m_pck_lacks_a_part_model() { pck_names | grep -v 'res://assets/parts/base/hard-disk/hd40/model.glb' >"$1/PcShop.pck"; }
m_pck_lacks_a_prop_model() { pck_names | grep -v 'res://assets/props/screw/model.glb' >"$1/PcShop.pck"; }
zip_pck_lacks_a_part() { # a shipped part's file, or a prop's model, missing from the pck
  zip_must_fail linux m_pck_lacks_a_part_json "assets/parts/base/fan/f80/part.json" && zip_must_fail windows m_pck_lacks_a_part_model "the model of assets/parts/base/hard-disk/hd40" \
    && zip_must_fail linux m_pck_lacks_a_prop_model "the model of assets/props/screw"
}
zip_no_pck() { zip_must_fail linux m_no_pck "no PcShop.pck"; }
zip_lacks_text() { # removing each text file from a good zip, and a NOTICES without Godot's MIT text
  local z f out
  for f in CREDITS.txt NOTICES.txt HOW-TO-RUN.txt RELEASE-NOTES.txt; do
    z="$(good_zip linux missing_$f)"
    zip -q -d "$z" "*/$f" >/dev/null
    out="$(check "$z" linux 2>&1)" && { echo "passed without $f"; return 1; }
    grep -qF "no $f" <<<"$out" || { echo "message lacks 'no $f': $out"; return 1; }
  done
  z="$(good_zip linux no_mit)"
  local w="$tmp/nomit" name
  rm -rf "$w"
  mkdir -p "$w"
  (cd "$w" && unzip -q "$z" && name="$(ls)" && echo "just a name" >"$name/NOTICES.txt" && rm "$z" && zip -q -r -X "$z" "$name")
  out="$(check "$z" linux 2>&1)" && { echo "passed with a NOTICES lacking Godot's licence"; return 1; }
  grep -qF "MIT licence" <<<"$out" || { echo "message lacks the MIT complaint: $out"; return 1; }
}
zip_lacks_a_run_step() { # each required part of the run instructions, missing from each of the two files in turn
  local z f needed out w="$tmp/nostep" folder="pc-shop-1.2.3-linux-x86_64"
  # shellcheck source=tools/release/run_steps.sh
  source "$rel/run_steps.sh"
  for f in HOW-TO-RUN.txt RELEASE-NOTES.txt; do
    for needed in "${run_steps[@]}"; do
      z="$(good_zip linux no_step)"
      rm -rf "$w"
      mkdir -p "$w/$folder"
      unzip -p "$z" "*/$f" | grep -vF -- "$needed" >"$w/$folder/$f"
      (cd "$w" && zip -q "$z" "$folder/$f")
      out="$(check "$z" linux 2>&1)" && { echo "passed with $f lacking '$needed'"; return 1; }
      grep -qF "$f lacks '$needed'" <<<"$out" || { echo "message lacks \"$f lacks '$needed'\": $out"; return 1; }
    done
  done
}
zip_wrong_os() { # a Linux zip is not a Windows zip
  local z
  z="$(good_zip linux wrongos)"
  check "$z" windows >/dev/null 2>&1 && { echo "a Linux zip passed as Windows"; return 1; }
  check "$tmp/no-such.zip" linux >/dev/null 2>&1 && { echo "a missing zip passed"; return 1; }
  return 0
}

for c in presets windows_draws_through_direct3d ready_line_matches_main smoke_ready smoke_ready_on_stdout smoke_engine_error smoke_script_error smoke_unhandled \
  smoke_early_exit smoke_crash_no_log smoke_never_ready smoke_missing_exe smoke_sees_no_dotnet smoke_passes_audio_dummy \
  smoke_windows_needs_direct3d smoke_windows_direct3d_passes smoke_linux_opengl_passes \
  hide_moves_folder_and_shim hide_shim_outside_the_folder hide_fails_when_it_cannot_move hide_nothing_to_hide \
  package_contents package_refuses_bad_input zip_no_runtime zip_test_files zip_no_console zip_no_pck zip_pck_lacks_a_part zip_lacks_text zip_lacks_a_run_step zip_wrong_os; do
  run_case "$c"
done

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
