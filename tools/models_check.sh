#!/usr/bin/env bash
# Proves the committed .glb files match the drawings: rebuilds every part (src/Game/assets/parts/*/*/*/build.py) and every prop
# (src/Game/assets/props/*/build.py) headless, with tools/build_parts.sh --check, and byte-compares each .glb it makes with the committed one.
# Names each file that differs or is missing, and exits non-zero. Needs Blender (the CI runners have none),
# so run it through heavy: `heavy make models-check`.
#
# Usage: tools/models_check.sh [DIR...]    (BLENDER overrides the blender on the PATH; no DIR means src/Game/assets/parts and src/Game/assets/props)
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
exec "$root/tools/build_parts.sh" --check "$@"
