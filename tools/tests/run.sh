#!/usr/bin/env bash
# Tests for the shell tooling and the release files (tools/fetch_godot.sh, tools/release/check_upstream_sums.sh, tools/ci_packages.sh, tools/orphan_check.py, tools/tests/godot_version_test.sh, the coding-standards probe): no network, no sudo, no apt.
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

version_only_in_env() {
  local env="$root/tools/godot/version.env" found
  found="$(cd "$root" && grep -rn '4\.7\.2' Makefile tools/*.sh tools/release/*.sh .github/actions/ || true)"
  [ -z "$found" ] || { echo "version literal outside version.env: $found"; return 1; }
  [ "$(grep -c . "$env")" -eq 3 ] || { echo "version.env must have exactly three lines"; return 1; }
  grep -qE '^GODOT_VERSION=[^[:space:]]+$' "$env" || { echo "GODOT_VERSION missing or empty"; return 1; }
  grep -qE '^GODOT_MONO_ZIP_SHA512=[0-9a-f]{128}$' "$env" || { echo "GODOT_MONO_ZIP_SHA512 is not 128 hex"; return 1; }
  grep -qE '^GODOT_TEMPLATES_TPZ_SHA512=[0-9a-f]{128}$' "$env" || { echo "GODOT_TEMPLATES_TPZ_SHA512 is not 128 hex"; return 1; }
  local want got
  want="$(sed -n 's/^GODOT_VERSION=//p' "$env")"
  got="$(cd "$root" && make -pn 2>/dev/null | sed -n 's/^GODOT_VERSION *:\?= *//p' | head -1)"
  [ "$want" = "$got" ] || { echo "make sees GODOT_VERSION='$got', version.env has '$want'"; return 1; }
}

refuses_bad_zip() {
  local d="$tmp/refuse" out rc
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/bad.env" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1"; return 1; }
  grep -q "$bad_hash" <<<"$out" || { echo "message lacks the expected hash"; return 1; }
  grep -q "$good_hash" <<<"$out" || { echo "message lacks the actual hash"; return 1; }
  [ ! -e "$d/dest/$folder" ] || { echo "something was unpacked"; return 1; }
}

accepts_pinned_zip() {
  local d="$tmp/accept" out
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" 2>/dev/null)" || { echo "non-zero exit"; return 1; }
  [ "$out" = "$d/dest/$folder/$exe_name" ] || { echo "printed '$out'"; return 1; }
  [ -x "$out" ] || { echo "exe not executable"; return 1; }
}

# A folder with no verified marker, or a wrong one, is never trusted: it is replaced by a fresh, checked download.
reuse_requires_marker() {
  local d="$tmp/unmarked" out marker
  for marker in none wrong; do
    rm -rf "$d"
    mkdir -p "$d/dest/$folder"
    printf '#!/bin/sh\necho stale godot\n' >"$d/dest/$folder/$exe_name"
    chmod +x "$d/dest/$folder/$exe_name"
    [ "$marker" = none ] || echo "$bad_hash" >"$d/dest/$folder/.zip.sha512"
    out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$rel" "$fetch" "$d/dest" 2>/dev/null)" || { echo "$marker marker: non-zero exit"; return 1; }
    [ "$out" = "$d/dest/$folder/$exe_name" ] || { echo "$marker marker: printed '$out'"; return 1; }
    grep -q 'fake godot' "$out" || { echo "$marker marker: the unverified exe was reused"; return 1; }
    [ "$(cat "$d/dest/$folder/.zip.sha512")" = "$good_hash" ] || { echo "$marker marker: no verified marker written"; return 1; }
  done
}

# A folder whose marker matches the pin is reused with no download: the base URL points nowhere.
reuse_with_marker() {
  local d="$tmp/marked" out err
  mkdir -p "$d/dest/$folder"
  printf '#!/bin/sh\necho cached godot\n' >"$d/dest/$folder/$exe_name"
  chmod +x "$d/dest/$folder/$exe_name"
  echo "$good_hash" >"$d/dest/$folder/.zip.sha512"
  out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$tmp/nowhere" "$fetch" "$d/dest" 2>"$d/err")" || { echo "non-zero exit: $(cat "$d/err")"; return 1; }
  err="$(cat "$d/err")"
  [ "$out" = "$d/dest/$folder/$exe_name" ] || { echo "printed '$out'"; return 1; }
  grep -q 'cached godot' "$out" || { echo "the cached exe was replaced"; return 1; }
  grep -q 'fetch_godot: reusing verified' <<<"$err" || { echo "no reuse message: $err"; return 1; }
}

# In a worktree, the main checkout's verified copy is used with no download; an unverified one is not.
copies_from_main_checkout() {
  local d="$tmp/worktree" out main_copy
  mkdir -p "$d/main/tools"
  cp "$fetch" "$d/main/tools/fetch_godot.sh"
  git -C "$d/main" init -q
  git -C "$d/main" add tools
  git -C "$d/main" -c user.name=test -c user.email=test@example.invalid -c commit.gpgsign=false -c core.hooksPath=/dev/null commit -q -m test
  git -C "$d/main" -c core.hooksPath=/dev/null worktree add -q --detach "$d/copy" || { echo "no worktree"; return 1; }
  main_copy="$d/main/.tools/godot/$folder"
  mkdir -p "$main_copy"
  printf '#!/bin/sh\necho main godot\n' >"$main_copy/$exe_name"
  chmod +x "$main_copy/$exe_name"
  echo "$bad_hash" >"$main_copy/.zip.sha512"
  GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$tmp/nowhere" "$d/copy/tools/fetch_godot.sh" "$d/dest" >/dev/null 2>&1 && { echo "an unverified copy was used"; return 1; }
  echo "$good_hash" >"$main_copy/.zip.sha512"
  out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$tmp/nowhere" "$d/copy/tools/fetch_godot.sh" "$d/dest" 2>"$d/err")" || { echo "non-zero exit: $(cat "$d/err")"; return 1; }
  [ "$out" = "$d/dest/$folder/$exe_name" ] || { echo "printed '$out'"; return 1; }
  grep -q 'main godot' "$out" || { echo "not the main checkout's copy"; return 1; }
}

# A fake templates .tpz for the same fake version: templates/ holds the four files wanted and one more (never installed).
tfolder="${ver//-/.}.mono"
tsrc="$rel/tsrc/templates"
mkdir -p "$tsrc"
printf '%s\n' "$tfolder" >"$tsrc/version.txt"
printf '#!/bin/sh\necho fake linux template\n' >"$tsrc/linux_release.x86_64"
echo win >"$tsrc/windows_release_x86_64.exe"
echo wincon >"$tsrc/windows_release_x86_64_console.exe"
echo unwanted >"$tsrc/android_release.apk"
tpz="Godot_v${ver}_mono_export_templates.tpz"
(cd "$rel/tsrc" && zip -q -r "$rel/$tpz" templates)
tpz_hash="$(sha512sum "$rel/$tpz" | cut -d' ' -f1)"
printf 'GODOT_VERSION=%s\nGODOT_MONO_ZIP_SHA512=%s\nGODOT_TEMPLATES_TPZ_SHA512=%s\n' "$ver" "$good_hash" "$tpz_hash" >"$tmp/tpl_good.env"
printf 'GODOT_VERSION=%s\nGODOT_MONO_ZIP_SHA512=%s\nGODOT_TEMPLATES_TPZ_SHA512=%s\n' "$ver" "$good_hash" "$bad_hash" >"$tmp/tpl_bad.env"

templates_bad_tpz_refused() {
  local d="$tmp/tpl_refuse" out rc
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_bad.env" GODOT_BASE_URL="file://$rel" "$fetch" --templates "$d/dest" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1"; return 1; }
  grep -q "$bad_hash" <<<"$out" || { echo "message lacks the expected hash"; return 1; }
  grep -q "$tpz_hash" <<<"$out" || { echo "message lacks the actual hash"; return 1; }
  [ ! -e "$d/dest" ] || { echo "something was installed: $(ls -A "$d/dest")"; return 1; }
}

templates_good_tpz_installs_four_files() {
  local d="$tmp/tpl_accept" out got
  mkdir -p "$d"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$rel" "$fetch" --templates "$d/dest" 2>/dev/null)" || { echo "non-zero exit"; return 1; }
  [ "$out" = "$d/dest/$tfolder" ] || { echo "printed '$out'"; return 1; }
  got="$(find "$out" -type f -not -name '.*' -printf '%f\n' | LC_ALL=C sort | tr '\n' ' ')"
  [ "$got" = "linux_release.x86_64 version.txt windows_release_x86_64.exe windows_release_x86_64_console.exe " ] || { echo "installed: $got"; return 1; }
  [ -x "$out/linux_release.x86_64" ] || { echo "linux template not executable"; return 1; }
  [ "$(cat "$out/.tpz.sha512")" = "$tpz_hash" ] || { echo "no verified marker written"; return 1; }
}

# A templates folder with no marker or a wrong one is replaced by a checked download; one marked for this pin is reused with no download.
templates_reuse_needs_marker() {
  local d="$tmp/tpl_reuse" out marker
  for marker in none wrong; do
    rm -rf "$d"
    mkdir -p "$d/dest/$tfolder"
    echo stale >"$d/dest/$tfolder/stale.txt"
    [ "$marker" = none ] || echo "$bad_hash" >"$d/dest/$tfolder/.tpz.sha512"
    out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$rel" "$fetch" --templates "$d/dest" 2>/dev/null)" || { echo "$marker marker: non-zero exit"; return 1; }
    [ ! -e "$out/stale.txt" ] || { echo "$marker marker: the unverified folder was reused"; return 1; }
    [ "$(cat "$out/.tpz.sha512")" = "$tpz_hash" ] || { echo "$marker marker: no verified marker written"; return 1; }
  done
  local err
  echo kept >"$out/kept.txt"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$tmp/nowhere" "$fetch" --templates "$d/dest" 2>"$d/err")" || { echo "reuse: non-zero exit: $(cat "$d/err")"; return 1; }
  err="$(cat "$d/err")"
  [ -e "$out/kept.txt" ] || { echo "the verified folder was replaced"; return 1; }
  grep -q 'reusing verified templates' <<<"$err" || { echo "no reuse message: $err"; return 1; }
}

# A tpz that passes the pin but holds templates for another version is refused with nothing installed.
templates_wrong_version_refused() {
  local d="$tmp/tpl_wrongver" out rc h
  mkdir -p "$d/src/templates" "$d/rel"
  cp "$tsrc"/* "$d/src/templates/"
  echo "1.0.0.stable.mono" >"$d/src/templates/version.txt"
  (cd "$d/src" && zip -q -r "$d/rel/$tpz" templates)
  h="$(sha512sum "$d/rel/$tpz" | cut -d' ' -f1)"
  printf 'GODOT_VERSION=%s\nGODOT_MONO_ZIP_SHA512=%s\nGODOT_TEMPLATES_TPZ_SHA512=%s\n' "$ver" "$good_hash" "$h" >"$d/env"
  out="$(GODOT_VERSION_ENV="$d/env" GODOT_BASE_URL="file://$d/rel" "$fetch" --templates "$d/dest" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1"; return 1; }
  grep -q 'not 9.9.9.test.mono' <<<"$out" || { echo "message: $out"; return 1; }
  [ ! -e "$d/dest" ] || { echo "something was installed"; return 1; }
}

# check_upstream_sums.sh: with both pins in the upstream file it passes; with either missing it fails, naming it.
upstream_sums_check() {
  local sums="$root/tools/release/check_upstream_sums.sh" d="$tmp/sums" out rc
  mkdir -p "$d"
  printf '%s  %s\n%s  %s\n' "$good_hash" "Godot_v${ver}_mono_linux_x86_64.zip" "$tpz_hash" "$tpz" >"$d/SHA512-SUMS.txt"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$d" "$sums" 2>&1)" || { echo "both pins present, but failed: $out"; return 1; }
  # the editor pin missing
  printf '%s  %s\n' "$tpz_hash" "$tpz" >"$d/SHA512-SUMS.txt"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$d" "$sums" 2>&1)" && { echo "passed with the editor pin missing"; return 1; }
  grep -q 'mono_linux_x86_64.zip is not in' <<<"$out" || { echo "no message naming the editor zip: $out"; return 1; }
  # the templates pin missing
  printf '%s  %s\n' "$good_hash" "Godot_v${ver}_mono_linux_x86_64.zip" >"$d/SHA512-SUMS.txt"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$d" "$sums" 2>&1)" && { echo "passed with the templates pin missing"; return 1; }
  grep -q 'export_templates.tpz is not in' <<<"$out" || { echo "no message naming the tpz: $out"; return 1; }
  # a pin present against the wrong file name is not accepted
  printf '%s  %s\n%s  %s\n' "$tpz_hash" "Godot_v${ver}_mono_linux_x86_64.zip" "$good_hash" "$tpz" >"$d/SHA512-SUMS.txt"
  out="$(GODOT_VERSION_ENV="$tmp/tpl_good.env" GODOT_BASE_URL="file://$d" "$sums" 2>&1)" && { echo "passed with the pins on the wrong files"; return 1; }
  # no pin line at all in version.env for the templates
  out="$(GODOT_VERSION_ENV="$tmp/good.env" GODOT_BASE_URL="file://$d" "$sums" 2>&1)" && { echo "passed with no templates pin"; return 1; }
  return 0
}

# setup-stack caches exactly two things, Godot and NuGet, both only for the jobs that need Godot. The Godot key
# hashes version.env with no restore-keys (only the exact pin is restored); the NuGet key hashes the project files.
# A text check on the YAML: the level available without running Actions.
setup_stack_cache_keys() {
  local yml="$root/.github/actions/setup-stack/action.yml" steps godot nuget step needs
  needs="if: env.SDLC_STACK_NEEDS != 'none' && env.SDLC_STACK_NEEDS != 'validate' && env.SDLC_STACK_NEEDS != 'commit'"
  # One line per step: the step's lines joined with '|'.
  steps="$(awk '/^    - /{if(s!="")print s; s=$0; next} /^      /{s=s"|"$0} END{if(s!="")print s}' "$yml")"
  [ "$(grep -c 'uses: actions/cache@' <<<"$steps")" -eq 2 ] || { echo "wanted exactly two actions/cache steps"; return 1; }
  godot="$(grep 'uses: actions/cache@' <<<"$steps" | grep 'path: .tools/godot' || true)"
  nuget="$(grep 'uses: actions/cache@' <<<"$steps" | grep 'path: ~/.nuget/packages' || true)"
  [ -n "$godot" ] || { echo "no cache step for .tools/godot"; return 1; }
  [ -n "$nuget" ] || { echo "no cache step for ~/.nuget/packages"; return 1; }
  grep -qF "key: godot-\${{ runner.os }}-\${{ hashFiles('tools/godot/version.env') }}" <<<"$godot" || { echo "Godot key does not hash tools/godot/version.env alone"; return 1; }
  ! grep -q 'restore-keys' <<<"$godot" || { echo "Godot cache has restore-keys: only an exact match may be restored"; return 1; }
  grep -qF "key: nuget-\${{ runner.os }}-\${{ hashFiles('**/*.csproj', 'Directory.Build.props', 'Directory.Packages.props', 'global.json') }}" <<<"$nuget" || { echo "NuGet key does not hash the project files"; return 1; }
  for step in "$godot" "$nuget"; do
    grep -qF "$needs" <<<"$step" || { echo "a cache step is not under the needs-Godot condition: $step"; return 1; }
  done
  # Both restore before the step that fetches Godot and restores NuGet packages.
  local first_fetch first_cache last_cache
  first_fetch="$(grep -n 'tools/fetch_godot.sh' <<<"$steps" | head -1 | cut -d: -f1)"
  last_cache="$(grep -n 'uses: actions/cache@' <<<"$steps" | tail -1 | cut -d: -f1)"
  first_cache="$(grep -n 'path: ~/.nuget/packages' <<<"$steps" | cut -d: -f1)"
  [ "$last_cache" -lt "$first_fetch" ] || { echo "a cache step comes after fetch_godot.sh"; return 1; }
  # NuGet's key is computed before .tools/godot is restored, so nothing in the Godot folder can change it.
  [ "$first_cache" -lt "$(grep -n 'path: .tools/godot' <<<"$steps" | cut -d: -f1)" ] || { echo "the NuGet cache step must come before the Godot one"; return 1; }
}

# Stubs for dpkg and sudo first on PATH: sudo records its arguments instead of running anything.
stubs="$tmp/stubs"
mkdir -p "$stubs"
cat >"$stubs/dpkg" <<'STUB'
#!/bin/sh
exit "${STUB_DPKG_RC:-0}"
STUB
cat >"$stubs/sudo" <<'STUB'
#!/bin/sh
echo "$*" >>"$STUB_SUDO_LOG"
STUB
cat >"$stubs/ruff" <<'STUB'
#!/bin/sh
echo "ruff ${STUB_RUFF_VERSION:-0.15.20}"
STUB
chmod +x "$stubs/dpkg" "$stubs/sudo" "$stubs/ruff"
all_packages="xvfb libgl1-mesa-dri libglx-mesa0 libxi6 libxcursor1 libxrandr2 libxinerama1 shellcheck pulseaudio pulseaudio-utils python3-yaml"

packages_present_skips() {
  local log="$tmp/sudo-present.log" out
  : >"$log"
  out="$(PATH="$stubs:$PATH" STUB_DPKG_RC=0 STUB_SUDO_LOG="$log" "$root/tools/ci_packages.sh" 2>&1)" || { echo "non-zero exit"; return 1; }
  [ ! -s "$log" ] || { echo "sudo was called: $(cat "$log")"; return 1; }
  grep -q 'all present, skipping apt' <<<"$out" || { echo "no skip message: $out"; return 1; }
  grep -q 'ruff 0.15.20 present, skipping pip' <<<"$out" || { echo "ruff not skipped: $out"; return 1; }
}

packages_wrong_ruff_installs_pinned() {
  local log="$tmp/sudo-ruff.log"
  : >"$log"
  PATH="$stubs:$PATH" STUB_DPKG_RC=0 STUB_RUFF_VERSION=0.1.0 STUB_SUDO_LOG="$log" "$root/tools/ci_packages.sh" >/dev/null 2>&1 || { echo "non-zero exit"; return 1; }
  grep -q 'pip install .*ruff==0.15.20' "$log" || { echo "pinned ruff not installed: $(cat "$log")"; return 1; }
  ! grep -q '^apt-get' "$log" || { echo "apt ran though all packages were present"; return 1; }
}

packages_missing_installs() {
  local log="$tmp/sudo-missing.log" p
  : >"$log"
  PATH="$stubs:$PATH" STUB_DPKG_RC=1 STUB_SUDO_LOG="$log" "$root/tools/ci_packages.sh" >/dev/null 2>&1 || { echo "non-zero exit"; return 1; }
  grep -q '^apt-get install -y' "$log" || { echo "no apt-get install: $(cat "$log")"; return 1; }
  for p in $all_packages; do
    grep '^apt-get install' "$log" | grep -qw -- "$p" || { echo "package $p not installed"; return 1; }
  done
}

# make audio never skips: with its tools missing (an empty PATH) it fails, naming the tool.
audio_fails_without_its_tools() {
  local out rc
  out="$(env PATH="$tmp/nowhere" "$BASH" "$root/tools/tests/audio_test.sh" 2>&1)"
  rc=$?
  [ "$rc" -eq 1 ] || { echo "exit $rc, wanted 1: $out"; return 1; }
  grep -q "'pulseaudio' is missing" <<<"$out" || { echo "no message naming the missing tool: $out"; return 1; }
}

# scope_test.sh must be able to fail: a clean copy of the sources passes, and each fault planted in turn is caught by its own check.
scope_test_catches_each_fault() {
  local t="$tmp/scope"
  rm -rf "$t"
  mkdir -p "$t/scenes" "$t/src/Core" "$t/src/Game" "$t/src/Analyzers" "$t/tests/Game/FirstJob" "$t/data" "$t/assets/parts/base/graphics-card/vga16"
  cp "$root/data/first_job.json" "$t/data/"
  cp "$root/assets/parts/base/graphics-card/vga16/part.json" "$t/assets/parts/base/graphics-card/vga16/" # the card's price is read from its own file
  printf 'namespace X;\npublic class Border { void OrderedWork() { var b = Borderless; var s = list.OrderBy(x => x); } }\n' >"$t/src/Core/Clean.cs"
  printf 'namespace X;\n// the deadline, 50 and 120 are in a comment only\npublic class Diag : DiagnosticAnalyzer {}\n' >"$t/src/Analyzers/Roslyn.cs"
  printf 'class T {}\n' >"$t/tests/Game/FirstJob/FullLoopTest.cs"
  # the clean tool code: a lookup in the part's own set, and a tool bar that only compares nothing and reads no key
  local clean_use='static class ToolUse { static bool Acts(Tool t, ThingKind k) => k.AcceptedTools.Contains(t); }'
  local clean_bar='class Toolbar { bool X(Tool t) => State.Selected == Tool.Screwdriver; }'
  printf '%s\n' "$clean_use" >"$t/src/Core/ToolUse.cs"
  printf '%s\n' "$clean_bar" >"$t/src/Game/Toolbar.cs"
  SCOPE_ROOT="$t" "$root/tools/tests/scope_test.sh" >"$t/out" 2>&1 || { echo "a clean tree failed: $(cat "$t/out")"; return 1; }
  # the old names are put together here so that this file does not hold them itself (scope_test.sh's check 9 reads tools/ too)
  local second=".2" cards="Cards" spots=".Spots"
  local faults=(
    "scenes/counter.tscn|"
    "src/Game/A.cs|class A { int pay = 120; }"
    "src/Core/A.cs|class A { int start = 50; }"
    "src/Game/B.cs|class B { int price = 45; }"
    "src/Core/C.cs|class C { string p = \"C:\\\\>\"; }"
    "src/Core/D.cs|class D { string video = \"-..\"; }"
    "src/Core/J.cs|class J { string ok = \".\"; }"
    "src/Core/P.cs|class P { int longMs = 600; }"
    "src/Core/Q.cs|class Q { double toneSeconds = 180; }"
    "src/Game/R.cs|class R { int gapMs = 200; }"
    "src/Game/E.cs|class E { int deadlineSeconds; }"
    "src/Game/F.cs|class F { int Reputation; }"
    "src/Core/G.cs|class G { void ApplyDamage() {} }"
    "src/Core/H.cs|class H { void PlaceOrder() {} }"
    "src/Game/I.cs|class I { void Diagnose() {} }"
    "tests/Game/FirstJob/FullLoopTest.cs|class T { InputEventKey k; }"
    "src/Game/K.cs|class K { bool X(Hud h) => h.Toolbar.State.Selected == Tool.Screwdriver; }"
    "src/Game/L.cs|class L { bool X(Tool t) => t != Tool.Hand; }"
    "src/Game/Toolbar.cs|class Toolbar { bool X(InputEvent e) => e is InputEventKey; }"
    "src/Game/M.cs|class M { string s = \"place.loose_card$second\"; }"
    "src/Game/N.cs|class N { Node3D[] Rest${cards}; }"
    "src/Core/O.cs|class O { int n = Hand$spots; }"
    "src/Core/ToolUse.cs|static class ToolUse { static bool Acts(Tool t, ThingKind k) { if (k == ThingKind.Screw) { return t == Tool.Screwdriver; } return false; } }"
    "src/Core/ToolUse.cs|static class ToolUse { static bool Acts(Tool t, ThingKind k) { switch (t) { default: return true; } } }"
    "src/Core/ToolUse.cs|static class ToolUse { static bool Acts(Tool t, ThingKind k) => k.Open ? true : false; }"
  )
  local fault file body
  for fault in "${faults[@]}"; do
    file="${fault%%|*}"
    body="${fault#*|}"
    mkdir -p "$(dirname "$t/$file")"
    printf '%s\n' "$body" >"$t/$file"
    if SCOPE_ROOT="$t" "$root/tools/tests/scope_test.sh" >"$t/out" 2>&1; then echo "the fault in $file was not caught"; return 1; fi
    case "$file" in
      tests/Game/FirstJob/FullLoopTest.cs) printf 'class T {}\n' >"$t/$file" ;;
      src/Core/ToolUse.cs) printf '%s\n' "$clean_use" >"$t/$file" ;;
      src/Game/Toolbar.cs) printf '%s\n' "$clean_bar" >"$t/$file" ;;
      *) rm -f "$t/$file" ;;
    esac
  done
  # a real vendor in the POST text
  sed 's/Millbrook System ROM v1.04/Phoenix BIOS v1.04/' "$root/data/first_job.json" >"$t/data/first_job.json"
  if SCOPE_ROOT="$t" "$root/tools/tests/scope_test.sh" >"$t/out" 2>&1; then echo "a BIOS vendor name was not caught"; return 1; fi
}

# 0021 M2: the clock guard passes on the tree, and fails when a test on the kept-at-normal-clock list loses its call.
clock_guard_catches_a_missing_call() {
  local t="$tmp/clock" out
  mkdir -p "$t/tests/Game"
  cp "$root/tests/Game/kept_at_normal_clock.txt" "$root"/tests/Game/{BeepTest,CardFitTest,CoverTest,PauseMenuTest,PowerTest,ScrewsTest}.cs "$t/tests/Game/"
  out="$(CLOCK_ROOT="$t" "$root/tools/tests/clock_guard_test.sh" 2>&1)" || { echo "a clean copy failed: $out"; return 1; }
  sed -i '0,/TestClock.AssertNormal();/{/TestClock.AssertNormal();/d}' "$t/tests/Game/PowerTest.cs"
  if CLOCK_ROOT="$t" "$root/tools/tests/clock_guard_test.sh" >"$t/out" 2>&1; then echo "a missing call was not caught"; return 1; fi
  grep -q 'PowerTest' "$t/out" || { echo "message does not name the test: $(cat "$t/out")"; return 1; }
  # change 0031: a listed suite that has moved to an area folder of tests/InEngine is found there, and still checked
  mkdir -p "$t/tests/InEngine/Display"
  cp "$root/tests/Game/PowerTest.cs" "$t/tests/InEngine/Display/"
  rm "$t/tests/Game/PowerTest.cs"
  out="$(CLOCK_ROOT="$t" "$root/tools/tests/clock_guard_test.sh" 2>&1)" || { echo "a suite in tests/InEngine failed: $out"; return 1; }
  sed -i '0,/TestClock.AssertNormal();/{/TestClock.AssertNormal();/d}' "$t/tests/InEngine/Display/PowerTest.cs"
  if CLOCK_ROOT="$t" "$root/tools/tests/clock_guard_test.sh" >"$t/out" 2>&1; then echo "a missing call in tests/InEngine was not caught"; return 1; fi
  grep -q 'PowerTest' "$t/out" || { echo "message does not name the test: $(cat "$t/out")"; return 1; }
}

# 0030 AC17: the picture script keeps xvfb-run and .runsettings.frames keeps --audio-driver Dummy; the guard fails when either is lost.
part_pictures_guard_catches_each_loss() {
  local t="$tmp/pictures" out
  mkdir -p "$t/tools"
  cp "$root/tools/part_pictures.sh" "$t/tools/"
  cp "$root/.runsettings.frames" "$t/"
  out="$(PICTURES_ROOT="$t" "$root/tools/tests/part_pictures_guard_test.sh" 2>&1)" || { echo "a clean copy failed: $out"; return 1; }
  sed -i 's/^xvfb-run -a/dotnet-less -a/' "$t/tools/part_pictures.sh"
  if PICTURES_ROOT="$t" "$root/tools/tests/part_pictures_guard_test.sh" >"$t/out" 2>&1; then echo "a lost xvfb-run was not caught"; return 1; fi
  cp "$root/tools/part_pictures.sh" "$t/tools/"
  sed -i 's/ --audio-driver Dummy//' "$t/.runsettings.frames"
  if PICTURES_ROOT="$t" "$root/tools/tests/part_pictures_guard_test.sh" >"$t/out" 2>&1; then echo "a lost Dummy audio driver was not caught"; return 1; fi
}

# 0021 M3: the start-states guard fails for a suite that plays to a state and is not listed, and for a listed suite that no longer does.
start_states_guard_catches_both_ways() {
  local t="$tmp/start" out
  mkdir -p "$t/tests/Game/Support" "$t/tests/Game/Frames" "$t/changes/0021-test-speed"
  cp "$root/changes/0021-test-speed/start-states.md" "$t/changes/0021-test-speed/"
  cp "$root"/tests/Game/Frames/*.cs "$t/tests/Game/Frames/"
  cp "$root"/tests/Game/*.cs "$t/tests/Game/"
  out="$(START_ROOT="$t" "$root/tools/tests/start_states_test.sh" 2>&1)" || { echo "a clean copy failed: $out"; return 1; }
  printf 'namespace X { class NewTest { void A() { UndoBracketScrew(null); } } }\n' >"$t/tests/Game/NewTest.cs"
  if START_ROOT="$t" "$root/tools/tests/start_states_test.sh" >"$t/out" 2>&1; then echo "an unlisted suite was not caught"; return 1; fi
  grep -q 'NewTest' "$t/out" || { echo "message does not name the suite: $(cat "$t/out")"; return 1; }
  rm "$t/tests/Game/NewTest.cs" "$t/tests/Game/HandViewTest.cs"
  if START_ROOT="$t" "$root/tools/tests/start_states_test.sh" >"$t/out" 2>&1; then echo "a listed suite with no call was not caught"; return 1; fi
  grep -q 'HandViewTest' "$t/out" || { echo "message does not name the suite: $(cat "$t/out")"; return 1; }
  # change 0031: the tests/InEngine project is scanned too, but not its helpers
  cp "$root/tests/Game/HandViewTest.cs" "$t/tests/Game/"
  mkdir -p "$t/tests/InEngine/Display" "$t/tests/InEngine/Support"
  printf 'namespace X { class Helper { void A() { UndoBracketScrew(null); } } }\n' >"$t/tests/InEngine/Support/Helper.cs"
  out="$(START_ROOT="$t" "$root/tools/tests/start_states_test.sh" 2>&1)" || { echo "a tests/InEngine helper was counted as a suite: $out"; return 1; }
  printf 'namespace X { class NewGameTest { void A() { UndoBracketScrew(null); } } }\n' >"$t/tests/InEngine/Display/NewGameTest.cs"
  if START_ROOT="$t" "$root/tools/tests/start_states_test.sh" >"$t/out" 2>&1; then echo "an unlisted suite in tests/InEngine was not caught"; return 1; fi
  grep -q 'NewGameTest' "$t/out" || { echo "message does not name the suite: $(cat "$t/out")"; return 1; }
}

# 0021 M4: the coverage and repeats tables fail for a removed test that is not listed, a listed test that still exists, and a covering test that is missing.
# shellcheck disable=SC2016  # the backticks are table text, not expansions
tables_catch_the_three_faults() {
  local t="$tmp/tables" out
  mkdir -p "$t/base" "$t/tests/Game" "$t/tests/Core" "$t/changes/0021-test-speed"
  printf 'class AaTest { public void One() {} public void Two() {} }\n' >"$t/base/AaTest.cs"
  printf 'class AaTest { public void One() {} }\n' >"$t/tests/Game/AaTest.cs"
  printf 'class AaTests { public void Two() {} }\n' >"$t/tests/Core/AaTests.cs"
  printf '| Removed | Covered | Why |\n|---|---|---|\n| `AaTest.Two` | `AaTests.Two` | x |\n' >"$t/changes/0021-test-speed/coverage-table.md"
  cp "$t/changes/0021-test-speed/coverage-table.md" "$t/changes/0021-test-speed/repeats.md"
  out="$(BASE_TREE="$t/base" TABLE_ROOT="$t" "$root/tools/tests/coverage_table_test.sh" 2>&1)" || { echo "a clean tree failed: $out"; return 1; }
  out="$(TABLE_ROOT="$t" "$root/tools/tests/repeats_test.sh" 2>&1)" || { echo "a clean repeats table failed: $out"; return 1; }
  printf '| Removed | Covered | Why |\n|---|---|---|\n' >"$t/changes/0021-test-speed/coverage-table.md"
  if BASE_TREE="$t/base" TABLE_ROOT="$t" "$root/tools/tests/coverage_table_test.sh" >"$t/out" 2>&1; then echo "an unlisted removal was not caught"; return 1; fi
  grep -q 'AaTest.Two' "$t/out" || { echo "message does not name the test: $(cat "$t/out")"; return 1; }
  printf '| Removed | Covered | Why |\n|---|---|---|\n| `AaTest.One` | `AaTests.Two` | x |\n' >"$t/changes/0021-test-speed/repeats.md"
  if TABLE_ROOT="$t" "$root/tools/tests/repeats_test.sh" >"$t/out" 2>&1; then echo "a test that still exists was not caught"; return 1; fi
  printf '| Removed | Covered | Why |\n|---|---|---|\n| `AaTest.Gone` | `AaTests.Nope` | x |\n' >"$t/changes/0021-test-speed/repeats.md"
  if TABLE_ROOT="$t" "$root/tools/tests/repeats_test.sh" >"$t/out" 2>&1; then echo "a missing covering test was not caught"; return 1; fi
  grep -q 'AaTests.Nope' "$t/out" || { echo "message does not name the covering test: $(cat "$t/out")"; return 1; }
}

# 0021 M5: the README times guard fails for a row with no command, no machine or no number, and for PENDING only with --final.
# shellcheck disable=SC2016  # the backticks are table text, not expansions
readme_times_guard_catches_each_fault() {
  local t="$tmp/readme" out
  mkdir -p "$t"
  table() { printf '### Test speed\n\n| What | Before | After | Command | Machine |\n|---|---|---|---|---|\n%s\n' "$1"; }
  table '| a | 10 s | 5 s | `make x` | laptop |' >"$t/ok.md"
  out="$(README="$t/ok.md" "$root/tools/tests/readme_times_test.sh" --final 2>&1)" || { echo "a clean table failed: $out"; return 1; }
  table '| a | 10 s | 5 s |  | laptop |' >"$t/nocmd.md"
  if README="$t/nocmd.md" "$root/tools/tests/readme_times_test.sh" >"$t/out" 2>&1; then echo "a row with no command was not caught"; return 1; fi
  table '| a | 10 s | 5 s | `make x` |  |' >"$t/nomachine.md"
  if README="$t/nomachine.md" "$root/tools/tests/readme_times_test.sh" >"$t/out" 2>&1; then echo "a row with no machine was not caught"; return 1; fi
  table '| a | 10 s | soon | `make x` | laptop |' >"$t/nonumber.md"
  if README="$t/nonumber.md" "$root/tools/tests/readme_times_test.sh" >"$t/out" 2>&1; then echo "an after time that is no number was not caught"; return 1; fi
  table '| a | 10 s | PENDING | `make x` | laptop |' >"$t/pending.md"
  README="$t/pending.md" "$root/tools/tests/readme_times_test.sh" >"$t/out" 2>&1 || { echo "PENDING failed without --final"; return 1; }
  if README="$t/pending.md" "$root/tools/tests/readme_times_test.sh" --final >"$t/out" 2>&1; then echo "PENDING passed with --final"; return 1; fi
}

# 0021 M3: the test-job guard fails when a test outside FirstJob and Frames names the shipped first job.
test_job_guard_catches_a_named_file() {
  local t="$tmp/job" out
  mkdir -p "$t/tests/Game/Fixtures" "$t/tests/Game/FirstJob"
  : >"$t/tests/Game/Fixtures/test_job.json"
  printf 'var p = ShopLoader.DefaultDataPath;\n' >"$t/tests/Game/FirstJob/Ok.cs"
  out="$(JOB_ROOT="$t" "$root/tools/tests/test_job_guard_test.sh" 2>&1)" || { echo "a clean copy failed: $out"; return 1; }
  printf 'var p = "res://data/first_job.json";\n' >"$t/tests/Game/Bad.cs"
  if JOB_ROOT="$t" "$root/tools/tests/test_job_guard_test.sh" >"$t/out" 2>&1; then echo "a named shipped file was not caught"; return 1; fi
  grep -q 'Bad.cs' "$t/out" || { echo "message does not name the file: $(cat "$t/out")"; return 1; }
}

run_case() {
  local out
  out="$("$1" 2>&1)"
  report "$1" $? "$out"
}

for c in version_only_in_env refuses_bad_zip accepts_pinned_zip reuse_requires_marker reuse_with_marker copies_from_main_checkout templates_bad_tpz_refused templates_good_tpz_installs_four_files templates_reuse_needs_marker templates_wrong_version_refused upstream_sums_check setup_stack_cache_keys; do
  run_case "$c"
done
run_case scope_test_catches_each_fault
for c in packages_present_skips packages_wrong_ruff_installs_pinned packages_missing_installs audio_fails_without_its_tools; do
  run_case "$c"
done

report godot_version_test "$("$root/tools/tests/godot_version_test.sh" >"$tmp/godot_version.out" 2>&1; echo $?)" "$(cat "$tmp/godot_version.out")"

# 0007 M2: the release scripts (pr_titles, next_version, release_notes, credits) and the notices.
report release_scripts_test "$("$root/tools/tests/release_scripts_test.sh" >"$tmp/release_scripts.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/release_scripts.out")"

# 0007 M3: the export presets, the ready line, smoke.sh, hide_dotnet.sh, package.sh and check_zip.sh.
report export_scripts_test "$("$root/tools/tests/export_scripts_test.sh" >"$tmp/export_scripts.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/export_scripts.out")"

# 0007 M4: publish.sh with a fake gh.
report publish_test "$("$root/tools/tests/publish_test.sh" >"$tmp/publish.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/publish.out")"

# 0007 M4: the release workflow's structure and the export presets (stdlib unittest + PyYAML).
report release_files_test "$(python3 "$root/tools/tests/release_files_test.py" >"$tmp/release_files.out" 2>&1; echo $?)" "$(cat "$tmp/release_files.out")"

# The PR watch (stdlib unittest, a fake gh).
report watch_pr_test "$(python3 "$root/tools/tests/watch_pr_test.py" >"$tmp/watch_pr.out" 2>&1; echo $?)" "$(cat "$tmp/watch_pr.out")"

# 0029: the progress board and its token (fake gh and secret-tool).
report board_test "$(python3 "$root/tools/tests/board_test.py" >"$tmp/board.out" 2>&1; echo $?)" "$(cat "$tmp/board.out")"
report board_token_test "$("$root/tools/tests/board_token_test.sh" >"$tmp/board_token.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/board_token.out")"

# 0022: what a PR's check runs, from the files it changes.
report pr_check_test "$(TMPDIR="$tmp" "$root/tools/tests/pr_check_test.sh" >"$tmp/pr_check.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/pr_check.out")"

report play_test "$("$root/tools/tests/play_test.sh" >"$tmp/play.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/play.out")"
# 0024: the PO agent's own GitHub App: the wrapper, and the production gate on commands written its way.
report as_po_test "$("$root/tools/tests/as_po_test.sh" >"$tmp/as_po.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/as_po.out")"

report scope_test "$("$root/tools/tests/scope_test.sh" >"$tmp/scope.out" 2>&1; echo $?)" "$(cat "$tmp/scope.out")"

report orphan_check "$("$root/tools/tests/orphan_check_test.sh" >"$tmp/orphan.out" 2>&1; echo $?)" "$(cat "$tmp/orphan.out")"

# 0021 M1: the test times and limits, and the group banners.
report test_times "$("$root/tools/tests/test_times_test.sh" >"$tmp/test_times.out" 2>&1; echo $?)" "$(cat "$tmp/test_times.out")"

report time_limits "$("$root/tools/tests/time_limits_test.sh" >"$tmp/time_limits.out" 2>&1; echo $?)" "$(cat "$tmp/time_limits.out")"

report group_banners "$("$root/tools/tests/group_test.sh" >"$tmp/group.out" 2>&1; echo $?)" "$(cat "$tmp/group.out")"

report clock_guard "$("$root/tools/tests/clock_guard_test.sh" >"$tmp/clock_guard.out" 2>&1; echo $?)" "$(cat "$tmp/clock_guard.out")"
run_case clock_guard_catches_a_missing_call
report part_pictures_guard "$("$root/tools/tests/part_pictures_guard_test.sh" >"$tmp/pictures.out" 2>&1; echo $?)" "$(cat "$tmp/pictures.out")"
run_case part_pictures_guard_catches_each_loss

report start_states_guard "$("$root/tools/tests/start_states_test.sh" >"$tmp/start_states.out" 2>&1; echo $?)" "$(cat "$tmp/start_states.out")"
run_case start_states_guard_catches_both_ways

report coverage_table "$("$root/tools/tests/coverage_table_test.sh" >"$tmp/cov.out" 2>&1; echo $?)" "$(cat "$tmp/cov.out")"
report repeats_table "$("$root/tools/tests/repeats_test.sh" >"$tmp/rep.out" 2>&1; echo $?)" "$(cat "$tmp/rep.out")"
run_case tables_catch_the_three_faults

report readme_times "$("$root/tools/tests/readme_times_test.sh" >"$tmp/readme_times.out" 2>&1; echo $?)" "$(cat "$tmp/readme_times.out")"
run_case readme_times_guard_catches_each_fault

report test_job_guard "$("$root/tools/tests/test_job_guard_test.sh" >"$tmp/test_job.out" 2>&1; echo $?)" "$(cat "$tmp/test_job.out")"
run_case test_job_guard_catches_a_named_file

report audio_driver_guard "$("$root/tools/tests/audio_driver_guard_test.sh" >"$tmp/guard.out" 2>&1; echo $?)" "$(cat "$tmp/guard.out")"

# 0028 M2: the test bench draws its pictures under xvfb-run with the Dummy audio driver, as tools/part_pictures.sh does.
report part_bench_script "$("$root/tools/tests/part_bench_script_test.sh" >"$tmp/part_bench_script.out" 2>&1; echo $?)" "$(cat "$tmp/part_bench_script.out")"

# 0019 M4: the models are kept in folders, with no .blend in git.
report part_folders "$("$root/tools/tests/part_folders_test.sh" >"$tmp/part_folders.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/part_folders.out")"

# 0027 M1: the machine check command on the shipped jobs, and on a job with a drive too wide for its bay.
report machine_check "$("$root/tools/tests/machine_check_test.sh" >"$tmp/machine_check.out" 2>&1; echo $?)" "$(grep -v '^PASS' "$tmp/machine_check.out")"

# The probe builds the real projects several times (minutes).
report standards_probe "$("$root/tools/tests/standards_probe.sh" >"$tmp/probe.out" 2>&1; echo $?)" "$(grep -E '^FAIL|case' "$tmp/probe.out")"

[ "$failures" -eq 0 ] || { echo "$failures case(s) failed"; exit 1; }
