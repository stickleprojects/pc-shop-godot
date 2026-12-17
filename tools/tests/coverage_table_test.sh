#!/usr/bin/env bash
# Guard for 0021-test-speed (AC2): see tools/coverage_table.py. TABLE_ROOT points at another tree (used by this guard's own test of itself).
# Usage: tools/tests/coverage_table_test.sh
set -uo pipefail
root="${TABLE_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
exec python3 -I "$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/coverage_table.py" coverage "$root"
