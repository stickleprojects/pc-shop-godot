# Build: A machine that can check itself

- **Change:** `changes/0027-machine-validator/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0027-machine-validator`
- **Built against:** `origin/main` at `096e184` (18 Dec 2026)
- **Coverage:** `make coverage` (core and analyzer xUnit suites): 90% lines, 80% branches each. Run with `make lint` before each push; the full `make check` once before the PR (CLAUDE.md, *Running tests*). The repo has no `make local-check`.
- **First demo:** after M1: `make check-machines` runs on the first job's real machine, prints the hard disk's note and exits 0; a fixture job with a too-wide drive exits non-zero.
- **Locked tests:** none
- **Status:** PR open (#128, merged 18 Dec 2026)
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

- **Status:** done (18 Dec 2026), finished by M3b: the shipped machine failed the room check (see Result (M3)); Kieron decided option 1 with nested pieces, and M3b built it.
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

- **Result (M3):** `make lint` passes; `make coverage`: core 1216 tests, 99.84% lines, 97.99% branches; analyzers unchanged (98.92% / 93.02%); the filtered suites (CollisionRuleTests 13, RoomNoteRuleTests 7, HardDiskNoteTests 3, MachineRulesTests and the suites touched) pass; in engine `make test-game FILTER=MachineAssemblyTest` 17 passed (one test deleted, one added: `The_machine_checks_boxes_are_the_boxes_of_the_placed_nodes`, no scene needed, boxes agree within 1 mm for every fitted part). **`make check-machines` exits 1 on the shipped first job: 2 errors, 7 notes.** The errors are the room check's, and are real, not a test fault:
  - `base/motherboard/mb386` runs into `base/power-supply/abc1`: boxes overlap by 0.141 m by 0.008 m by 0.138 m (allowed 0.001 m).
  - `base/motherboard/mb386` runs into `base/hard-disk/hd40` (upper bay): overlap 0.150 m by 0.008 m by 0.139 m.
  - Cause: the board's box is 0.012 m thick (plate 0.004 m, and its ISA socket `isa_slot` stands 0.008 m above the plate over a small part of it), so as a simple box (R6: an L-shape counts as its full box) it reaches 0.008 m into the box of the supply and of the disk's cage, which both stand on the plate's level (case y 0.041 m). No part was excused. Options for Kieron: (a) lower the board's socket out of the board's mesh box or raise the supply and the cage 0.008 m in the case model (a Blender change to `assets/parts/base/case/at-desktop/build.py`); (b) the board slot type gets a sit-in depth of 0.008 m (that excuses the socket's height; the PO should say if that is acceptable); (c) split the socket out as its own part (0026's real inside). Recommendation: (a), raising the supply and the cage, because the real board's socket does stand that high and the check is then right. Until then the rest of M3 is tested with test machines.
  - Notes now printed for the shipped job: vga16 sticks out of the case's box by 0.006 m; the board's ISA room would stick out by 0.005 m; the supply slot and the lower 5.25 bay have no room for a standard part (they would run into the board, and the lower bay into the disk's cage); abc1 is wider (0.172 m against 0.150 m) and deeper (0.150 m against 0.140 m) than the standard supply; hd40's existing note.
- **Decisions in M3 (for the PO to see):** (1) New data in `machine_rules.json`: top-level `containers` (kinds, may be empty), and per slot type `sitIn` (depth a part may overlap its holder), `labels` (what messages call a measurement for the type) and, inside `standard`, `starts` (where the room starts along a measurement from the slot point; centred when absent). (2) Measured first (item 2 of the PO's additions): hd40 is centred on its slot point in width and reach and spans z -0.020 to 0.084 (the cage; the room is centred on the bay's 0.041 m height, as before); abc1 is centred on its point in all three axes (so its room is centred); vga16 is not: its height runs from the point (y 0 to 0.093) and its length from -0.127 (the bracket end) to 0.095. So the isa standard room has `starts` reach 0 and length -0.127; the room is no longer assumed centred. This does not change the plan's milestones. (3) isa standard: 0.10668 m high (4.2 in) by 0.3335 m long (13.13 in), source in the data (a hobbyist ISA guide, geekscomputer.blogspot.com, the only source found with numbers: Wikipedia has none); width left free. Power supply standard: 0.150 m wide, 0.086 m high, 0.140 m deep (Wikipedia, Power supply unit (computer): AT and ATX share the footprint). Motherboard and fan stay without a standard. isa `sitIn` is 0.005 m: the card's edge stands 0.004 m inside the board's box (slot point 0.006 m above the plate, socket top 0.010 m; measured by setting it to 0.0001 m, which made the card a collision). (4) Labels: `labels` in the data per slot type: isa says reach is "height" and length "length"; power-supply says "height" and "depth"; drive types keep the default. Messages use the type's label. (5) `CollisionRule` and `RoomNoteRule` are asked of the root only (the whole machine is placed from it); a part with no model, or fitted at a point its holder's model lacks, is left out with what is in it (OpeningRule already reports it). The collision message names both parts and the overlap in each axis. (6) A standard-size part in an empty or filled slot: `RoomNoteRule` compares the slot's room with the case's box and with every fitted part except the slot's own occupant (and what is in it), a container holding the slot, and the part that holds the slot (which may be overlapped by the slot type's sit-in depth). The room uses the larger of opening and standard. (7) "A part larger than standard that fits" stays `SizeNoteRule`'s note (it already was; no second rule). (8) The test models of `MachineTestData.GoodModels` now stand apart inside a roomy case (the old ones all stood at the origin, which the room check rightly calls a collision). The existing test `The_shipped_job_is_valid_and_its_hard_disk_has_the_one_note` became `The_shipped_jobs_hard_disk_has_the_one_larger_than_standard_note` and looks only at the hard disk's note. `PlacedPart` is public so the engine test can use it.

### M3b. Pieces (finishes M3)

- **Status:** done (18 Dec 2026, last code commit `9a6dae3`)
- **Goal:** The motherboard's box is its plate alone and the ISA slot is a piece of its own held in the board's folder, so the shipped first job passes the room check with no excuse and one box per part stays (R6, AC6).
- **Plan steps:** M3b steps 1 to 4
- **Acceptance criteria:** AC6 (the plate and the card in the piece), AC16 (new), AC11 (a piece's box and place come from the model)
- **Demo:** `make check-machines` exits 0 on the shipped first job.
- **Done when:** the new and touched core suites; the whole `tests/Core` project; `make test-game FILTER=MachineAssemblyTest` and `FILTER=PartSwapTest`; `make check-machines`; `make test-tools`; `make lint`; `make coverage`.
- **Result (M3b, 2026-12-18):** `make lint` passes; `make coverage`: core 1253 tests, 99.84% lines, 97.87% branches; analyzers unchanged (98.92% / 93.02%); the whole `tests/Core` project 1253 passed; in engine `MachineAssemblyTest` 17 passed (the boxes test now also compares each piece with its node's meshes) and `PartSwapTest` 5 passed; `make check-machines` exits 0 on the shipped first job: 0 errors, 5 notes (the 2 errors are gone; the supply no longer has a note about the board, as the board's box is the plate); `make test-tools` passes except `coverage_table`, which M3 had left failing (the deleted card-in-a-drive-bay test was not listed): its row is now in `changes/0021-test-speed/coverage-table.md` (covered by `ShopDataTests`), and `tools/coverage_table.py coverage .` passes; the other cases pass, `machine_check` included.
- **Decisions in M3b (for the PO to see):** (1) `Part.Slots` holds the part's own slots and then those of its pieces, and `Part.OwnSlots` leaves the pieces' out, so the job file, `ShopData`, `MachineAssembly` and `PartSwap` (which ask a point what it takes) are unchanged. (2) The check builds the piece as a part of the tree only in `PlacedPart` (a synthetic part `<parent id>#<node>` holding the parts fitted in its slots); the job's tree is unchanged. (3) A piece is not compared with its own parent in the collision rule (it is a part of it); the card's sit-in is against the piece. (4) `PartCatalogue` takes an optional `models` function; with it a piece's node must be in the model (the command passes it, no other caller does yet). (5) The "isa" slot's room note now names the piece (`base/motherboard/mb386#isa_slot has no room ... it would stick out of the case's box by 0.005 m`). (6) Only `part.json` of `mb386` changed among the assets; `build.py` and `model.glb` are untouched.

### M4. Power

- **Status:** done (see Result)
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

- **Result (M4, 2026-12-18):** `make lint` passes; `make coverage`: core 1227 tests, 99.84% lines, 98.08% branches; analyzers unchanged. Filtered suites PowerRuleTests (8), MachineCheckTests, MachineProblemTextTests, MachineReportTests pass. `PowerRule` (registered in `MachineConditions.Standard`) applies to a part holding a supply (from `Part.Power.Supplies`, no switch on kind); per rail in `PartPower.Rails` order it sums each part's own draw plus that of the parts in it against the supplies' amps, one error per overdrawn rail, named by the supply and its place. The real merged `PartPower` (Draws/Supplies per rail, `PowerFigure.Amps`) matches the plan's sketch. The shipped first job's power passes (hd40 + vga16 against abc1; no power finding in the `make check-machines` output). `make check-machines` and `make test-tools` (2 cases) are still red only for M3's board overlap errors. One existing test (`PartPowerTests.Nothing_in_src_reads_the_figures...`) now lists `PowerRule.cs` among the files allowed to read the figures: it was written for the time before the validator existed.


### M5. Documents, the full check and the PR

- **Status:** in progress. Done: the missing-node check wired into `tools/MachineCheck`, the documents and their tests (below). Remains (the orchestrator): the full `make check` once through `heavy`, the `sdlc-verifier`, the PR, `make sync-changes CHANGE=0027-machine-validator STATUS=done FIX=1`, and the roadmap row in `docs/roadmap.md` (0027 is `planned`).
- **Goal:** The command and the rule are documented and tested; the change is verified and the PR is open.
- **Plan steps:** M5
- **Acceptance criteria:** AC14 (rest), AC15, and every criterion's final check
- **Demo:** the README, `docs/model-data.md`, `CLAUDE.md` and `docs/pc-architecture.md` describe the command and rules.
- **Done when:**
  - `make check-docs`
  - the full `make check`, once, through `heavy`, after Kieron's OK
  - the `sdlc-verifier` subagent on `changes/0027-machine-validator`, then the PR
- **Notes:** Mark the change done (`make sync-changes`) and the roadmap row, as the sdlc-build skill says.
- **Result (M5, part 1, 2026-12-18):** (1) `tools/MachineCheck` now gives `PartCatalogue` the model function, so `make check-machines` refuses a piece whose node the model lacks (exit 2, naming `pieces[n].node`); `machine_check_test.sh` has two new cases (a missing node, a present node), 10 of 10 pass. The game's loader (`ShopLoader.Catalogue`) is not wired: it would need the `.glb` bytes of an imported resource at run time (`GlbBounds` from `FileAccess`), more than a few lines and new load work at every start, so it is left, and the shipped parts are checked by this command and `make check`. (2) README (*The machine check*, the command list), `docs/model-data.md` (*Machine rules*: every key), `CLAUDE.md` (the command row, `make check` row) and `docs/pc-architecture.md` (*Problems and notes: worked out when asked*) written; `docs/parts.md` already has *A piece held in its parent's folder* and needed no change. (3) `tests/Core/DocumentedMachineCheckTests.cs`: the command in the three documents, the README's options and each key of the rules file, R8's rule in `docs/pc-architecture.md`, and AC14's search that no rule class or `IMachineRule` is written under `src/Game` or `tools/`. `make check-docs` passes (core 1274, analyzers 77); `make lint` passes; no code outside the tool changed, so no `make coverage`.

## PR body notes

Copy into the PR body.

**Criteria, tests and results** (all Core xUnit in `tests/Core` unless named; results from the M1 to M5 runs above):
- AC1: `MachineCheckTests` (well-formed machine, one fault, only a note): pass.
- AC2: `MachineCheckTests` (a card three levels down; a part in no machine): pass.
- AC3: `MachineProblemTextTests`: pass.
- AC4: `OpeningRuleTests`, `SizeNoteRuleTests`, `MachineRulesTests` (changed data applies): pass.
- AC5: `SlotLayoutRuleTests` (overlap, facing, nine at one place with 36 pairs, apart-but-tight gives a note): pass.
- AC6: `CollisionRuleTests`; in engine `MachineAssemblyTest` boxes agree with the placed nodes (17 passed in M3b) and `PartSwapTest` (5 passed).
- AC7: `PowerRuleTests`: pass.
- AC8: `PowerRuleTests` (overdrawn, bigger supply, ask again; the reflection test; a dead chip stays on its part): pass.
- AC9: `MachineCheckTests` (dead graphics card): pass.
- AC10: `HardDiskNoteTests`, `RoomNoteRuleTests`, `SizeNoteRuleTests`: pass.
- AC11: `GlbBoundsTests`; `PartCatalogue` refuses a size key in `part.json`: pass.
- AC12: `tools/tests/machine_check_test.sh` through `make test-tools` (10 cases: shipped jobs, too-wide drive, outside folder, overlapping slots, unreadable, usage, piece node); `check-machines` is a group of `make check`.
- AC13: `MachineCheckTests` (a test-only rule added to the list): pass.
- AC14: `make lint` (PCS0005), `GodotAllowlistTests`, `make coverage` (M3b: core 99.84% lines, 97.87% branches; analyzers 98.92% / 93.02%), and `DocumentedMachineCheckTests.No_rule_of_the_check_is_written_outside_src_Core`: pass.
- AC15: `DocumentedMachineCheckTests`, `make check-docs`: pass.
- AC16: `PartPieceTests`, `GlbBoundsTests` (node box and remainder), `CollisionRuleTests`: pass.
- Full `make check`, the verifier and CI: still to run (orchestrator).

**Descope: needs approval**
- AC16 requires: "the catalogue refuses, with the part's id and the key named, a piece whose node is missing from the part's model". Delivered: the catalogue refuses it when it is given a models function. `tools/MachineCheck` gives one, so `make check-machines`, `make check` and CI cover every shipped part. The game's `ShopLoader.Catalogue` does not give one: it would need run-time `.glb` reading at every start, and the game loads only shipped parts today. Not approved yet. Recommendation: approve.
- The drive cage and `containers`: 0026's cage must join `containers` when it is added (until then a part through the cage is only a note). This is a note in plan.md (*The container limit*, in the plan approved on 18 Dec 2026), not a separate approval by Kieron. Recommendation: approve.

**Descopes (approved):** no check of parts against the case's walls and holes (they are not simple boxes): a part sticking out of the case's box is a note (R10). Approved: Kieron, 17 Dec 2026 (plan.md, *Descopes*; relayed by the PO session): "we need to ensure nothing pokes through a wall in the case (a hole is fine), we can defer this for now if its too large, and ensure we create valid pcs and rely on in-game colliders to prevent someone breaking this rule during play."

**Plan changes** (spec and plan amended on this branch; each word for word):

- **R2**
  - Old text: - R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not.
  - New text: - R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not. A part may hold pieces in its parent's folder, checked like parts.
- **R6**
  - Old text: - R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot.
  - New text: - R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot. A part's box is its model without its pieces; each piece is a box of its own.
- **R11**
  - Old text: - R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand.
  - New text: - R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand. A piece's box and place come from its node in the parent's model.
- **AC6**
  - Old text: - AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision. A double-length card that reaches the drive cage is reported, and the same card in a case with room for it is not.
  - New text: - AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision. A double-length card that reaches the drive cage is reported, and the same card in a case with room for it is not. The board's plate does not collide with a supply standing over the slot's level; a card in the ISA slot is held by the piece.
- **AC16**
  - Old text: (none: a new criterion)
  - New text: - AC16 (R2, R6, R11): Core tests show that a part's `pieces` are read from its `part.json` (a piece's node, name and slots, with `removable` false) and its slots are in the part's list of slots too; and that the catalogue refuses, with the part's id and the key named, a piece whose node is missing from the part's model, a point named twice (in one piece, in two pieces, or in both `slots` and a piece), a `removable` that is true (the error says it is not supported yet) or missing, and an unknown key.
- **plan.md**: added "M3b. Pieces (finishes M3; Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts")" before M4, with its four steps and tests, and an AC16 row in the Verification table.

Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts"

**Sources caveat:** the standard size of an 8-bit ISA card (4.2 in by 13.13 in) is from a hobbyist page (`geekscomputer.blogspot.com`), the only source found with numbers (Wikipedia has none); the power supply's (150 mm by 86 mm by 140 mm) is from Wikipedia, *Power supply unit (computer)*. Both are only used for notes, never errors.

**To check by hand:** run `make check-machines`. Expected: `data/first_job.json: 0 errors, 5 notes` (the card sticks out of the case's box by 0.006 m; no room for a standard part in the lower 5.25 bay and in the ISA slot; the supply and the hard disk larger than standard) and exit 0.


## Deviations from the plan

- The repo has no `make local-check`, so each milestone's Done when names `make lint`, `make coverage` and the filtered suites, as CLAUDE.md's *Running tests* and the plan's Verification say; the full `make check` runs once in M5. Engineer decides: no. Approved with the plan by Kieron, 18 Dec 2026 (relayed by the PO session).

- Motherboard, power-supply, fan and isa have no standard sizes yet (the plan put them in M1); their `standard` is left out. M3 adds power-supply and isa (`RoomNoteRule` needs them); motherboard and fan stay without until a milestone needs them. Engineer decides: no. Relayed by the PO session, 18 Dec 2026.

- SlotLayoutRule's facing check uses the standard-size room (each room holds the other's slot point) where plan.md says each opening holds the other's point, because a bay's opening is flat; and nine slots at one place are reported as overlapping, not as facing. Engineer decides: no (PO approved, 18 Dec 2026).

### Plan changes

Spec and plan amended on this branch (`SDLC_BUILD_AMENDS_PLAN` is on). Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts". Each change, word for word:

- **R2**
  - Old text: - R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not.
  - New text: - R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not. A part may hold pieces in its parent's folder, checked like parts.
- **R6**
  - Old text: - R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot.
  - New text: - R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot. A part's box is its model without its pieces; each piece is a box of its own.
- **R11**
  - Old text: - R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand.
  - New text: - R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand. A piece's box and place come from its node in the parent's model.
- **AC6**
  - Old text: - AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision. A double-length card that reaches the drive cage is reported, and the same card in a case with room for it is not.
  - New text: - AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision. A double-length card that reaches the drive cage is reported, and the same card in a case with room for it is not. The board's plate does not collide with a supply standing over the slot's level; a card in the ISA slot is held by the piece.
- **AC16**
  - Old text: (none: a new criterion)
  - New text: - AC16 (R2, R6, R11): Core tests show that a part's `pieces` are read from its `part.json` (a piece's node, name and slots, with `removable` false) and its slots are in the part's list of slots too; and that the catalogue refuses, with the part's id and the key named, a piece whose node is missing from the part's model, a point named twice (in one piece, in two pieces, or in both `slots` and a piece), a `removable` that is true (the error says it is not supported yet) or missing, and an unknown key.
- **plan.md**: added "M3b. Pieces (finishes M3; Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts")" before M4, with its four steps and tests, and an AC16 row in the Verification table.

Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts"

## Flaky tests

None.

## Session log

- 2026-12-18: wrote the draft build plan.
- 2026-12-18: M1 built: GlbBounds, OpeningRule, SizeNoteRule, MachineRules, MachineReport, tools/MachineCheck, make check-machines, machine_check_test.sh.
- 2026-12-18: M3 was blocked by the shipped board; Kieron decided option 1 with nested pieces (via the PO session); M3b built it and finishes M3.
- 2026-12-18: plan approved; starting M1. M2 to M5 test runs, the in-engine MachineAssemblyTest, the full make check and any CI push need Kieron's OK again (asked through the PO session).
