# Intent: a part's figures are checked for plausibility wherever parts are checked

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0029-part-figure-plausibility

## Problem

Whether a part's power figures are believable is checked only by a unit test (`PartPowerTests`, with `tests/Core/typical_power.json`), and only for the shipped library. A part author with a library of their own (the part bench of 0028 is for them) is told nothing: a part with a wildly wrong figure passes the machine check and gets a clean report.

Some of 0028's tests also prove a copy of the code, not the code itself: they load parts and build the report their own way, so the real command could differ and they would still pass.

## Proposed outcome

- One rule in `src/Core`, which any caller can ask (the machine check, the bench, later the game), says which of a part's figures fall outside the typical range for its kind. The ranges and their sources are in `data/`.
- An out-of-range figure is a **note** for any part, never an error. `make check` fails on it for the shipped library only.
- The machine check can run the per-part rules over every part in given `--parts` folders, not only the parts in a job's machine.
- The bench report shows the note.
- Tests of the bench use the mechanism the bench itself uses: one loader of parts and models, shared by the command, the window and the tests.
- The picture checks (size, not blank) cover every committed bench report, not only the hard disk's.
- The checks that today search source text by hand-kept file lists are replaced by something that cannot miss a new file (an analyzer rule, if one fits), or removed where nothing needs them.

## Affected users and systems

Part authors, including third parties; the machine check, the part bench and `make check`; `data/`, `src/Core`, `tools/MachineCheck`, `tools/PartBench` and their tests. The player sees no change.

## Constraints

- Nothing checked today is lost: 0028 AC3, AC4, AC9, AC12 and 0019 AC19 stay proved.
- Do not write what isn't needed; where the production code already gets a piece of information, use that and test it (Kieron, 20 Dec 2026).
- `make check` runs at build time only. The rule states what a believable part is, knowing that someone could ship a machine that breaks it (Kieron, 20 Dec 2026).
- 0028 (PR #184, not merged) must merge first for the bench parts: the shared loader, the report's note, the picture checks and the bench's source-text test. The rule, its data and the machine check's mode do not depend on it.
- #184 also changes `typical_power.json`, so the ranges are moved after it merges.
- 0031 moves these files; #184 merges before those moves.

## Open questions

1. **Heat.** Kieron's example was "a 100w psu and a big case and 17 nvidia 128tb graphics cards without any heat extraction". Power overdraw is already an error; nothing models heat, and no spec mentions it. Is heat wanted, and where? Recommendation: not in this change; record it as an idea for M4 or later.
2. **No range recorded** for a part's kind or rail (likely for a third party's new kind): say nothing, or a note? Recommendation: a note saying so, which therefore still fails `make check` for a shipped part, as today.
