# Build: A machine that can check itself

- **Change:** `changes/0027-machine-validator/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0027-machine-validator`
- **Built against:** `origin/main` at `096e184` (18 Dec 2026)
- **Coverage:** `make coverage` (core and analyzer xUnit suites): 90% lines, 80% branches each. Run with `make lint` before each push; the full `make check` once before the PR (CLAUDE.md, *Running tests*). The repo has no `make local-check`.
- **First demo:** after M1: `make check-machines` runs on the first job's real machine, prints the hard disk's note and exits 0; a fixture job with a too-wide drive exits non-zero.
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 18 Dec 2026 ("Approved", in the PO session's terminal, relayed by the PO session; it covers the plan and M1's own local test runs: make lint, make coverage, the filtered core suites, make test-tools, make check-machines)

## Questions before approval

None.

## Milestones

### M1. The size check, end to end (the MVP)

- **Status:** done (18 Dec 2026, last code commit `dabc0bd`)
- **Goal:** `make check-machines` checks the first job's real machine for parts that don't fit their slots, and prints the notes.
- **Plan steps:** M1 steps 1–3
- **Acceptance criteria:** AC1, AC2, AC3 (size texts), AC4, AC11, AC12 (partial: shipped jobs and the fixture; the outside-folder option is M2), AC13, AC14 (partial)
- **Demo:** `make check-machines` passes and prints the hard disk's note; the fixture job with a too-wide drive fails with the problem named. (Tell the PO session the command when it works.)
- **Done when:**
  - `make lint`
  - `make coverage`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~MachineCheckTests|FullyQualifiedName~OpeningRuleTests|FullyQualifiedName~SizeNoteRuleTests|FullyQualifiedName~GlbBoundsTests|FullyQualifiedName~MachineProblemTextTests"`
  - `make check-machines`
  - `make test-tools`
- **Notes:** A shipped part that can't go in its slot stops the build: ask Kieron through the PO session.
- **Result (M1):** `make lint` passes; `make coverage`: core 1174 tests, 99.82% lines, 98.14% branches; analyzers 77 tests, 98.92% lines, 93.02% branches; the filtered core suites 55 passed (83 with the rules, report and measurement suites); `make check-machines` exits 0 and prints 0 errors, 1 note (the hard disk's); `make test-tools` passes, including `machine_check_test.sh`.
- **Decisions in M1 (for the PO to see):** measurements are named `width`, `reach`, `length` (the slot frame's x, y, z); the rules file is `slotTypes.<type>.opening` and `.standard.{sizes,source}`; the drive-5.25 opening is the case's own 0.150 m width and its standard size is from Wikipedia, *Drive bay* (146.1 mm wide, 203.2 mm deep, 41.3 mm half-height). The shipped case's 3.5-inch bay is only 0.095 m wide (the standard drive is 101.6 mm), so the drive-3.5 opening fixes nothing for now: no shipped part uses it. Slot types with no known standard (motherboard, power-supply, fan, isa) have none yet; M3 adds the power supply's when `RoomNoteRule` needs it. Every part must have a `model.glb` (an error otherwise, R11). The command takes `--rules`, `--parts` (repeatable, first folder that has the part wins) and `--job` (repeatable), so the outside-folder option of M2 already works. New `.cs.uid` files are made by Godot on import and are not committed here.

### M2. Slots

- **Status:** done (18 Dec 2026, last code commit `be47d27`)
- **Goal:** Slots of one part that overlap or face each other are reported, and `--job <file> --parts <folder>` checks a folder outside the repo.
- **Plan steps:** M2
- **Acceptance criteria:** AC5, AC12 (outside-folder part)
- **Demo:** `make check-machines` reports an overlapping-slot fixture; the outside-folder option runs.
- **Done when:**
  - `make lint`
  - `make coverage`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~SlotLayoutRuleTests`
  - `make check-machines` and `make test-tools`
- **Notes:** Shipped slots whose openings overlap stop the build: ask Kieron through the PO session.
- **Result (M2):** `make lint` passes; `make coverage`: core 1185 tests, 99.83% lines, 98.11% branches; analyzers unchanged (98.92% / 93.02%); the machine-check suites (SlotLayoutRuleTests, MachineRulesTests, MachineCheckTests, OpeningRuleTests, SizeNoteRuleTests, MachineProblemTextTests, MachineReportTests, GlbBoundsTests) 88 passed; `make check-machines` exits 0, 0 errors, 1 note (the hard disk's: width 0.150 m against 0.146 m, height 0.104 m against 0.041 m; its depth is within standard); `machine_check_test.sh` 8 of 8 pass, including the case from an outside folder.
- **Decisions in M2 (for the PO to see):** (1) Messages name sizes as `width`, `depth`, `height` (`Measurements.Label`); the data and code keep the slot-axis names `width`, `reach`, `length`. The labels are the drive bay's reading; a card slot's `length` would read "height" in a message, but no card type has a size in the data yet. (2) A slot has a *mouth* (a box centred on its slot point, as big as the opening in each measurement the type fixes, flat in the others) and a *room* (the same with the standard size). A flat side counts as the touch allowance either side. New data key `touchAllowance` (top level of `machine_rules.json`, 0.001 m, required). Mouths overlap by more than the allowance: error; up axes opposite and each room holds the other's point: error (facing); only rooms overlap: note; one finding per pair, in that order. (3) The drive-3.5 opening width is now 0.1016 m (the standard; the case's 0.095 m is a blank cover that change 0026 removes); no shipped part fails. (4) Test models from `BoxGlb.Box` now put their slot points 1 m apart along x, so test slots never overlap unless a test places them. "Nine mutually facing slots" is tested as nine slots at one place, half turned over: all 36 pairs overlap, each reported once (opposite axes can't hold for nine slots).

### M3. Room

- **Status:** todo
- **Goal:** Parts that hit each other are an error; the room notes are printed; the engine's placement agrees with Core's boxes.
- **Plan steps:** M3
- **Acceptance criteria:** AC6, AC10, AC13 (if not done), AC4 (room note)
- **Demo:** a second drive in the lower bay fails; a double-length card reaching the drive cage fails; a tight case prints a note.
- **Done when:**
  - `make lint`
  - `make coverage`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~CollisionRuleTests|FullyQualifiedName~RoomNoteRuleTests|FullyQualifiedName~HardDiskNoteTests"`
  - `make test-game FILTER=MachineAssemblyTest` through `~/.local/bin/heavy`, after Kieron's OK
  - `make check-machines`
- **Notes:** Also deletes `A_card_in_a_drive_bay_is_refused_with_the_part_and_the_bay_named` from `tests/Game/MachineAssemblyTest.cs` (ShopDataTests `card_in_a_drive_bay` proves it; review rule 9), as the PO session asked.

### M4. Power

- **Status:** todo
- **Goal:** A supply that can't carry what is fitted is reported, per rail; a fix and a second ask clears it.
- **Plan steps:** M4
- **Acceptance criteria:** AC7, AC8, AC9
- **Demo:** an overdrawn fixture job fails naming the rail; with a bigger supply it passes.
- **Done when:**
  - `make lint`
  - `make coverage`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~PowerRuleTests|FullyQualifiedName~MachineCheckTests"`
  - `make check-machines`
- **Notes:** 0019 is merged: read the real `PartPower` first and follow it; note any difference from the plan's sketch. Parts with no power figure draw nothing, with no extra rule, note or output (Kieron, 17 Dec 2026, via the plan).

### M5. Documents, the full check and the PR

- **Status:** todo
- **Goal:** The command and the rule are documented and tested; the change is verified and the PR is open.
- **Plan steps:** M5
- **Acceptance criteria:** AC14 (rest), AC15, and every criterion's final check
- **Demo:** the README, `docs/model-data.md`, `CLAUDE.md` and `docs/pc-architecture.md` describe the command and rules.
- **Done when:**
  - `make check-docs`
  - the full `make check`, once, through `heavy`, after Kieron's OK
  - the `sdlc-verifier` subagent on `changes/0027-machine-validator`, then the PR
- **Notes:** Mark the change done (`make sync-changes`) and the roadmap row, as the sdlc-build skill says.

## Deviations from the plan

- The repo has no `make local-check`, so each milestone's Done when names `make lint`, `make coverage` and the filtered suites, as CLAUDE.md's *Running tests* and the plan's Verification say; the full `make check` runs once in M5. Engineer decides: no. Approved with the plan by Kieron, 18 Dec 2026 (relayed by the PO session).

- Motherboard, power-supply, fan and isa have no standard sizes yet (the plan put them in M1); their `standard` is left out. M3 adds power-supply and isa (`RoomNoteRule` needs them); motherboard and fan stay without until a milestone needs them. Engineer decides: no. Relayed by the PO session, 18 Dec 2026.

## Flaky tests

None.

## Session log

- 2026-12-18: wrote the draft build plan.
- 2026-12-18: M1 built: GlbBounds, OpeningRule, SizeNoteRule, MachineRules, MachineReport, tools/MachineCheck, make check-machines, machine_check_test.sh.
- 2026-12-18: plan approved; starting M1. M2 to M5 test runs, the in-engine MachineAssemblyTest, the full make check and any CI push need Kieron's OK again (asked through the PO session).
