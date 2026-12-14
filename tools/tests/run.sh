#!/usr/bin/env bash
# Tests for the shell tooling (tools/fetch_godot.sh, tools/ci_packages.sh): no network, no sudo, no apt.
# Prints PASS/FAIL per case and exits non-zero if any case fails. Usage: tools/tests/run.sh
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
fetch="${FETCH_GODOT:-$root/tools/fetch_godot.sh}"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failures=0

report() { # name, status (0 = pass), detail
  if [ "$2" -eq 0 ]; then echo "PASS $1"; else echo "FAIL $1: $3"; failures=$((failures + 1)); fi
}

# A fake Godot release for version 9.9.9-test: the zip, its hash, a version.env pinning it.
ver="9.9.9-test"
folder="Godot_v${ver}_mono_linux_x86_64"
exe_name="Godot_v${ver}_mono_linux.x86_64"
rel="$tmp/release"
mkdir -p "$rel/src/$folder"
printf '#!/bin/sh\necho fake godot\n' >"$rel/src/$folder/$exe_name"
(cd "$rel/src" && zip -q -r "$rel/$folder.zip" "$folder")
good_hash="$(sha512sum "$rel/$folder.zip" | cut -d' ' -f1)"
bad_hash="$(printf 'x%.0s' {1..128} | tr x a)"
printf 'GODOT_VERSION=%s\nGODOT_MONO_ZIP_SHA512=%s\n' "$ver" "$good_hash" >"$tmp/good.env"
printf 'GODOT_VERSION=%s\nGODOT_MONO_ZIP_SHA512=%s\n' "$ver" "$bad_hash" >"$tmp/bad.env"
nowhere="file://$tmp/nowhere"

version_only_in_env() {
  local env="$root/tools/godot/version.env" found
  found="$(cd "$root" && grep -rn '4\.7\.2' Makefile tools/*.sh .github/actions/ || true)"
  [ -z "$found" ] || { echo "version literal outside version.env: $found"; return 1; }
  [ "$(grep -c . "$env")" -eq 2 ] || { echo "version.env must have exactly two lines"; return 1; }
  grep -qE '^GODOT_VERSION=[^[:space:]]+$' "$env" || { echo "GODOT_VERSION missing or empty"; return 1; }
  grep -qE '^GODOT_MONO_ZIP_SHA512=[0-9a-f]{128}$' "$env" || { echo "GODOT_MONO_ZIP_SHA512 is not 128 hex"; return 1; }
  local want got
  want="$(sed -n 's/^GODOT_VERSION=//p' "$env")"
  got="$(cd "$root" && make -pn 2>/dev/null | sed -n 's/^GODOT_VERSION *:\?= *//p' | head -1)"
  [ "$want" = "$got" ] || { echo "make sees GODOT_VERSION='$got', version.env has '$want'"; return 1; }
}

refuses_bad_zip() {
  local d="$tmp/refuse" out rc
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/bad.env" GODOT_BAKED_ROOT="$d/none" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1"; return 1; }
  grep -q "$bad_hash" <<<"$out" || { echo "message lacks the expected hash"; return 1; }
  grep -q "$good_hash" <<<"$out" || { echo "message lacks the actual hash"; return 1; }
  [ ! -e "$d/dest/$folder" ] || { echo "something was unpacked"; return 1; }
}

accepts_pinned_zip() {
  local d="$tmp/accept" out
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BAKED_ROOT="$d/none" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" 2>/dev/null)" || { echo "non-zero exit"; return 1; }
  [ "$out" = "$d/dest/$folder/$exe_name" ] || { echo "printed '$out'"; return 1; }
  [ -x "$out" ] || { echo "exe not executable"; return 1; }
}

make_baked() { # root, hash
  mkdir -p "$1/$ver/$folder"
  cp "$rel/src/$folder/$exe_name" "$1/$ver/$folder/$exe_name"
  chmod +x "$1/$ver/$folder/$exe_name"
  printf '%s\n' "$2" >"$1/$ver/zip.sha512"
}

uses_baked() {
  local d="$tmp/baked" err
  mkdir -p "$d"
  make_baked "$d/root" "$good_hash"
  err="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BAKED_ROOT="$d/root" GODOT_BASE_URL="$nowhere" "$fetch" "$d/dest" 2>&1 >/dev/null)" || { echo "non-zero exit: $err"; return 1; }
  [ -L "$d/dest/$folder" ] || { echo "no link created"; return 1; }
  [ -x "$d/dest/$folder/$exe_name" ] || { echo "linked exe not runnable"; return 1; }
  grep -q 'using baked Godot' <<<"$err" || { echo "stderr does not say baked: $err"; return 1; }
}

baked_mismatch_downloads() {
  local d="$tmp/mismatch"
  mkdir -p "$d"
  make_baked "$d/root" "$bad_hash"
  GODOT_VERSION_ENV="$tmp/good.env" GODOT_BAKED_ROOT="$d/root" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" >/dev/null 2>&1 || { echo "non-zero exit"; return 1; }
  [ -x "$d/dest/$folder/$exe_name" ] || { echo "not downloaded"; return 1; }
  [ ! -L "$d/dest/$folder" ] || { echo "linked the mismatched baked copy"; return 1; }
}

run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

for c in version_only_in_env refuses_bad_zip accepts_pinned_zip uses_baked baked_mismatch_downloads; do
  run_case "$c"
done
# ci_packages cases are appended below.

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
