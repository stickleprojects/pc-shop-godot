#!/usr/bin/env bash
# Guard for 0021-test-speed AC6: a suite in tests/InEngine that is not named in changes/0021-test-speed/start-states.md (under "Suites that play to
# the state") must not call a mouse helper that plays to a state, and a suite named there must still call one, so the list only shrinks.
# The first-job test (tests/InEngine/FirstJob), the feature playtest suite (tests/InEngine/Playtest, which plays every way to a state on purpose and is outside make test)
# and the helpers themselves (tests/InEngine/Support) are exempt.
# START_ROOT points at another tree (used by this guard's own test of itself). Usage: tools/tests/start_states_test.sh
set -uo pipefail
root="${START_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)}"
python3 -I - "$root" <<'PY'
import re, sys, pathlib
root = pathlib.Path(sys.argv[1])
HELPERS = ["UndoCoverScrewsByHand", "DragCoverOff", "UndoBracketScrew", "FitBoughtCard", "DoUpBracketScrew",
           "CloseCaseByHand", "SwapCard", "BinTheSlotCard", "DragSlotCardToBox", "DragSlotCardToBoxAndPutDown"]
pattern = re.compile(r"\b(" + "|".join(HELPERS) + r")\b")
doc = (root / "changes/0021-test-speed/start-states.md").read_text()
section = doc.split("## Suites that play to the state", 1)[1]
allowed = set(re.findall(r"^- `(\w+)`", section, re.M))
bad = []
calls = {}
# the test project's build outputs and the runner's generated folder are not suites.
SKIPPED = ("Support", "FirstJob", "Playtest", ".godot", "gdunit4_testadapter_v5")
sources = [(folder, src) for folder in (root / "tests/InEngine",) for src in sorted(folder.rglob("*.cs"))]
for folder, src in sources:
    if src.relative_to(folder).parts[0] in SKIPPED:
        continue
    used = sorted(set(pattern.findall(src.read_text())))
    if used:
        calls[src.stem] = used
for suite, used in calls.items():
    if suite not in allowed:
        bad.append(f"{suite} calls {', '.join(used)} but is not named in start-states.md: start it with StartAt.*, or name it there with the reason")
for suite in sorted(allowed):
    if suite not in calls:
        bad.append(f"{suite} is named in start-states.md but calls no helper that plays to a state: remove it from the list")
if bad:
    print("start-states guard failed:\n  " + "\n  ".join(bad))
    sys.exit(1)
print(f"start-states guard: {len(calls)} suites play to a state, all named in start-states.md")
PY
