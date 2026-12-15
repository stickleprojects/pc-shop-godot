#!/usr/bin/env bash
# Checks that both pins in tools/godot/version.env (the editor zip and the export templates .tpz) appear, against
# their own file names, in Godot's upstream SHA512-SUMS.txt for that release. Exits 1 naming each pin that is missing.
# Usage: tools/release/check_upstream_sums.sh
# Test overrides: GODOT_VERSION_ENV, GODOT_BASE_URL (the sums file is fetched from there).
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=/dev/null
source "${GODOT_VERSION_ENV:-$here/../godot/version.env}"

base="${GODOT_BASE_URL:-https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
curl -fsSL -o "$work/sums" "$base/SHA512-SUMS.txt"

missing=0
check() { # label, file name, pin
  if grep -qiE "^$3[[:space:]]+\*?$2\$" "$work/sums"; then
    echo "check_upstream_sums: $1 pin is in the upstream sums"
  else
    echo "check_upstream_sums: $1 pin ${3:-<unset>} for $2 is not in Godot's SHA512-SUMS.txt" >&2
    missing=1
  fi
}
check "editor" "Godot_v${GODOT_VERSION}_mono_linux_x86_64.zip" "${GODOT_MONO_ZIP_SHA512:-unset}"
check "templates" "Godot_v${GODOT_VERSION}_mono_export_templates.tpz" "${GODOT_TEMPLATES_TPZ_SHA512:-unset}"
exit "$missing"
