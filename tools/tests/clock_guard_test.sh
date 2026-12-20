#!/usr/bin/env bash
# Guard for 0021-test-speed AC8: every test named in tests/InEngine/kept_at_normal_clock.txt (the ones that measure a real
# duration) exists and calls TestClock.AssertNormal() at the start of its body, and none of them names TestClock.Fast.
# CLOCK_ROOT points at another tree (used by this guard's own test of itself). Usage: tools/tests/clock_guard_test.sh
set -uo pipefail
root="${CLOCK_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
python3 -I - "$root" <<'PY'
import re, sys, pathlib
root = pathlib.Path(sys.argv[1])
bad = []
for line in (root / "tests/InEngine/kept_at_normal_clock.txt").read_text().splitlines():
    if not line.strip() or line.startswith("#"):
        continue
    suite, method = line.strip().split(".", 1)
    # a suite sits in an area folder of the test project, or at its root
    found = [p for p in (root / "tests/InEngine").rglob(f"{suite}.cs") if ".godot" not in p.parts]
    src = found[0] if found else root / f"tests/InEngine/{suite}.cs"
    if not src.exists():
        bad.append(f"{line}: no file {src}")
        continue
    text = src.read_text()
    m = re.search(r"public (?:async )?(?:Task|void) " + re.escape(method) + r"\(\)\s*\{\n(.*?)\n    \}\n", text, re.S)
    if not m:
        bad.append(f"{line}: no such test")
        continue
    body = m.group(1)
    if not body.lstrip().startswith("TestClock.AssertNormal();"):
        bad.append(f"{line}: does not call TestClock.AssertNormal() first")
    if "TestClock.Fast" in body:
        bad.append(f"{line}: names TestClock.Fast")
if bad:
    print("clock guard failed:\n  " + "\n  ".join(bad))
    sys.exit(1)
print("clock guard: every test on the kept-at-normal-clock list calls TestClock.AssertNormal() first")
PY
