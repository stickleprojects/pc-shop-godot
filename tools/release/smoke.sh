#!/usr/bin/env bash
# Starts an exported game and passes only if it reaches its main scene cleanly: exit code 0, the ready line
# (Bench.ReadyLine in src/Game/Workbench/Bench.cs) in the log or output, and none of the error markers. The game runs without .NET
# in sight: no DOTNET_ROOT, no dotnet directory on PATH, no multilevel lookup.
# Usage: tools/release/smoke.sh <exe> [frames]   (frames defaults to 600, about 10 s)
# Run it under xvfb-run on Linux (a real renderer, never --headless). Engine ERROR: lines the game does not cause are
# allowed only by name, in ALLOWED_ENGINE_ERRORS below. A Windows build (a .exe) must also have drawn through Direct3D 11,
# as src/Game/project.godot sets it: some Windows OpenGL drivers lose the scene's lights (change 0013).
set -uo pipefail

exe="${1:?usage: smoke.sh <exe> [frames]}"
frames="${2:-600}"
ready='PcShop: main scene ready'
[ -x "$exe" ] || { echo "smoke: $exe is not an executable file" >&2; exit 1; }

# One regular expression per entry, each with the reason it is allowed. Reviewed one by one: never a wholesale pattern.
ALLOWED_ENGINE_ERRORS=(
)

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
log="$work/game.log"
out="$work/stdout.txt"

# Take .NET out of the game's environment.
clean_path=""
IFS=: read -r -a path_dirs <<<"$PATH"
for d in "${path_dirs[@]}"; do
  case "$d" in *[Dd]otnet*) continue ;; esac
  { [ -x "$d/dotnet" ] || [ -x "$d/dotnet.exe" ]; } && continue
  clean_path="${clean_path:+$clean_path:}$d"
done
env_args=(-u DOTNET_ROOT "-u" "DOTNET_ROOT(x86)" -u DOTNET_BUNDLE_EXTRACT_BASE_DIR -u DOTNET_gcServer -u MSBuildSDKsPath
  DOTNET_MULTILEVEL_LOOKUP=0 "PATH=$clean_path")
audio=()
[ "${SMOKE_AUDIO_DRIVER:-Dummy}" = none ] || audio=(--audio-driver "${SMOKE_AUDIO_DRIVER:-Dummy}")

echo "smoke: starting $exe for $frames frames"
timeout 120 env "${env_args[@]}" "$exe" "${audio[@]}" --quit-after "$frames" --log-file "$log" >"$out" 2>&1
code=$?
cat "$out"
[ -f "$log" ] && cat "$log"
all="$(cat "$out" "$log" 2>/dev/null)"

fail() { echo "smoke: FAIL: $1" >&2; exit 1; }
[ "$code" -ne 124 ] || fail "the game did not finish in 120 s"
[ "$code" -eq 0 ] || fail "the game exited with code $code"
grep -qF "$ready" <<<"$all" || fail "the line '$ready' never appeared"
case "$exe" in
  *.exe) grep -qF 'Direct3D11' <<<"$all" || fail "the Windows build did not draw through Direct3D 11 (its log must name Direct3D11)" ;;
esac

errors="$(grep -E 'ERROR:|SCRIPT ERROR|Unhandled exception' <<<"$all" || true)"
for allowed in "${ALLOWED_ENGINE_ERRORS[@]}"; do
  errors="$(grep -vE "$allowed" <<<"$errors" || true)"
done
[ -z "$errors" ] || fail "errors in the log:
$errors"
echo "smoke: ok, '$ready' seen, no errors"
