# Plan: The real inside of the machine

Spec: ./spec.md

## Approach

0019 made a machine a tree of parts (`FittedPart`), each part's facts a `part.json`, each part a folder with a `build.py` and a `.glb`. This change adds parts to that tree and draws the ones that are missing; it adds no new mechanism.

**The tree of the first job after this change** (slots are in each part's own `part.json`; the job names a part per slot):

```text
case (at-desktop)
  slot.motherboard     mb386 (more detail)
    slot.cpu           c386            NEW  kind cpu          fits cpu-socket
    slot.memory.1..4   simm1m          NEW  kind memory       fits memory-30pin, 1024 KB each (4096 KB in all)
    slot.isa.1         vga16 (the card, with its fault, as now)
    slot.isa.3         dc16            NEW  kind drive-controller   fits isa
    slot.isa.2, 4..6   empty
  slot.power_supply    abc1 (drawn better)
    slot.fan           f80
  slot.bay_525_upper   cage525         NEW  kind drive-cage   fits drive-5.25
    slot.drive_35      hd40 (disk only, no cage)   fits drive-3.5 (was drive-5.25)
  slot.bay_525_lower   empty (blank cover)
  slot.bay_35          fd35            NEW  kind floppy-drive fits drive-3.5 (the blank 3.5-inch cover goes from the case's model)
```

- **Floppy drive in the case's own `slot.bay_35`** (it takes `drive-3.5`; merged with 0019). The hard disk's slot is the cage's, so a drive is in a slot of the cage or of the case (spec AC17).
- **Memory total from the tree.** `ShopData` sums the `kilobytes` fact of every memory part; `post.memoryKb` leaves `data/first_job.json` (a file that still has it is an error naming the key). The floppy line is made like the disk line: a line in `post.lines` with a placeholder, filled for each floppy drive in the tree, left out when there is none (exact placeholder chosen in M3, with the disk line's tests as the model).
- **New facts, in the same one place as the others** (`PartKinds.ReadFacts`): memory and floppy drive `kilobytes`. A kind the game does not know has the common facts only, so the CPU, the cage and the controller card need no new fact. Hover names come from `part.json` (0019, as `HoverName` does); this change adds no second source.
- **Look-only is the default.** Only the graphics card is picked up today; the new parts are not added to what `PartPicker` lifts, so R7 needs no new code, only a test that proves it for each part.
- **Power figures** (`power` in `part.json`, with sources) are recorded for the CPU, the memory, the floppy drive and the controller card, as the hard disk's and the card's are; the board and the fan have none (Kieron, 17 Dec 2026). `tests/Core/typical_power.json` gets a range, with its source, for each new kind and rail.
- **Sources of sizes and figures** sit in a `README.md` in each new or changed part's folder (the repo rule for sourced things), and a Core test checks that every folder under `assets/parts/base/` has one that names a source for its sizes.
- **Validator (0027).** The cage joins the `containers` list in `data/machine_rules.json`; `slot.drive_35` is a `drive-3.5` slot like the case's `slot.bay_35`, so it needs no new slot type; the new slot types (`cpu-socket`, `memory-30pin`) get their openings and standard sizes in that file, measured from the models first. The hard disk without its cage is within the standard 3.5-inch size, so 0027's note goes with no exception to remove. The build starts after 0027 has merged; this plan reads `changes/0027-machine-validator/plan.md` and does not change its files.
- **Renderer:** stays on Compatibility (Kieron, 17 Dec 2026); `make fps` is checked in M5.
- **Build or adopt:** nothing is built by hand that a library provides: models are drawn by `build.py` through Blender as every part is, and the data is read by the existing `ShopJson`/`PartCatalogue`.

**Recognisable is a design check on each part (proposed; Kieron decides it with his click on this PR).** Kieron, 18 Dec 2026: "I'm an experienced pc builder, I'm theory this goes into the component design and would be validated at component level. I'd rather agree the stereotype of an ai check bar on photos of the component in situ from various angles". So in the milestone that draws a part: its README lists the few features that make it recognisable (its stereotype, with a source: a floppy drive has a slot, an eject button and an LED) and its `build.py` draws them; pictures of the part in place (cover off, labels hidden, 640×480, several angles a player can reach, the front for the floppy drive, neutral file names) go to a fresh `sonnet` agent that has seen neither this plan nor the answer, which says what the marked part is and which features it sees. The bar (the numbers are proposed): 4 angles per part; it names the right kind (the part's hover name or a plain synonym) in at least 3, and never confidently names another part in any; a miss means a better model and a new check with a fresh agent. A session runs it on the laptop, not in CI (no workflow change), and the pictures and answers go on the PR.

**Milestones grow one machine.** M1 is the thinnest version Kieron can try in the game: the cage and the disk are two parts, with the first drawings of both. Each later milestone adds more parts to the same tree and the same tests, and rewrites nothing from the one before.

## Steps

**M1. Cage and disk (the MVP: scaffolding about an hour).** Run the game with the cover off: pointing at the cage says "Drive cage", at the disk "Hard disk", the first job plays as before.
1. Data and Core: kind `drive-cage` (no new fact); `hd40`'s `fits` becomes `drive-3.5`; `cage525/part.json` (`fits drive-5.25`, slot `slot.drive_35` takes `drive-3.5`); `first_job.json` puts the cage in `slot.bay_525_upper` and the disk in the cage; `ShopData` already walks the tree, so the drive list needs no change.
2. Models: `assets/parts/base/drive-cage/cage525/build.py` (the cage's frame and side plates, with `slot.drive_35` at where the disk's origin is today), and `hd40/build.py` drops the cage (the disk alone, with its label strip and connector end). The disk stands where it stood.
3. README.md in both folders with the source of the sizes and the recognisable features; the stereotype check (AC27) on the cage and the disk; the cage joins `containers` in `data/machine_rules.json`.
4. Update the tests that expected one part, and the test library (`tests/Game/Fixtures/parts/test/`: its `hd-120` fits `drive-3.5` and the test jobs name a cage).
- **Demo:** `make play`, cover off, hover the cage and the disk; the validator reports no note for the disk.

**M2. The board and its CPU and memory.** Cover off: a board with a CPU, four memory modules and six ISA slots, the card in the first; the start-up text counts 4096 KB from the modules.
1. Core: kinds `cpu` and `memory`, fact `kilobytes` for memory; `ShopData` sums it and `post.memoryKb` goes (the fixtures that have it change); the board's `part.json` gets `slot.cpu`, `slot.memory.1..4` and `slot.isa.1..6`.
2. Models: `cpu/c386` and `memory/simm1m` (`build.py`, `part.json`, README with sizes and power sources), and the board's `build.py` draws the sockets, six ISA slots, chips, connectors, a battery and a speaker header so it reads as a board (the `isa_slot` socket becomes the row).
3. The stereotype check (AC27) on the board, CPU and memory; job and tests: `first_job.json` fits the CPU and the four modules; Core tests for the total (change a module's size and it changes).
- **Demo:** the board shows its CPU and memory by name on hover; the memory line counts 4096 KB, taken from the modules.

**M3. Floppy drive and controller card.** Two drives and two cards; the front shows the floppy drive; the start-up text has its line.
1. Models and data: `floppy-drive/fd35` (front bezel with its slot and LED, kind `floppy-drive`, fact `kilobytes` 1440), `drive-controller/dc16` (an ISA card with its bracket and connectors); the case's `build.py` drops the blank 3.5-inch cover (`bay_35`); the job fits both.
2. Core: the floppy line in `post.lines`, one per floppy drive.
3. The stereotype check (AC27) on the floppy drive (front view too) and the controller card; the look-only test for every new part.
- **Demo:** the full machine with both drives and both cards, the floppy line in the start-up text.

**M4. Recognisable, and the pictures.** Every part reads at 640×480 without its label.
1. The power supply: its README's features (fan grille, label area, switch, vents) drawn by `build.py` and the stereotype check (AC27); any other part a check missed is improved and checked again.
2. Frame tests: the regions test (AC13), the power supply's features (AC14), the disk seated with no gap (AC4); record the reference frames again.
3. The in-engine tests of the real tree: AC1, AC3, AC6, AC11, AC15, AC16, AC18, AC20.

**M5. Documents, the whole check and the PR.** README, `docs/model-data.md`, `docs/shop-data.md`, `docs/pc-architecture.md` (the fuller machine, the memory total, the floppy line); doc tests for each; `typical_power.json` ranges; `make check-docs`, then `make check` once through `heavy` (after asking Kieron), `make models-check` through `heavy`; then `make fps` on the laptop's GPU (ask Kieron for the CPU lock first), cover off, every part in, with the average posted on the PR (below 60, stop and go to Kieron); the verifier, the PR.

`build.md` holds the milestones; the build starts when 0027 has merged.

## Verification

- **Definition of done:** Any code, UI, Data or schema

During the build, run only the suites named, filtered; `make lint` before a push; the full `make check` once before the PR, through `heavy`, after asking Kieron. Game logic is tested in Core; an in-engine test shows only what the engine adds (the node, the mouse), as `docs/review-rules.md` rule 9 says.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `PartTreeTest` (in-engine, `MachineAssembly.Place` on `data/first_job.json`) finds each of the nine kinds as a node at its slot's point, with the slot named | nine nodes, each under the point of its parent |
| AC2 (R1) | `PartFoldersTests` (Core): every part id in the first job has `part.json`, `build.py` and `model.glb` in its folder, and a README that names a source; `make validate` | present; exit 0 |
| AC3 (R2) | `HoverTest` (in-engine, mouse over the cage's mesh, then the disk's) | label "Drive cage"; label "Hard disk" |
| AC4 (R2) | `DriveCageTests` (Core): the disk is the cage's child at `slot.drive_35`, its box (from the `.glb` bounds and the slot point, as 0027's `GlbBounds`) inside the cage's box. Frame test `InsidePartsFramesTest`: the disk's region next to the cage's, no gap | child; inside; no gap |
| AC5 (R3) | `ShopDataTests`: the board's `slot.cpu`, `slot.memory.1..4`, `slot.isa.1..6` in the data; the job fills the CPU, four memory and `isa.1` | named slots; filled as the job says |
| AC6 (R3) | `InsidePartsTest`: the CPU and a module are nodes under the board's points; hover over each with the mouse | each gives its own name |
| AC7 (R3) | `ModelsTest`: the board's model has more meshes than the plate and its sockets (a named count); the recorded frame of the cover-off view (`UnchangedLookFramesTest`) | passes; matches within tolerance |
| AC8 (R4) | `ShopDataTests`: the total is the sum of the modules' `kilobytes`; a job with a module of another size gives another total; a `first_job.json` with `post.memoryKb` is an error naming the key; the shipped job has none | sums; changes; error; none |
| AC9 (R4) | `PowerOnChecksTests`: the stages with the fuller tree | CPU and memory stages pass |
| AC10 (R5) | `ShopDataTests`: the first job has one hard disk and one floppy drive, and the graphics card and the controller card | exactly those |
| AC11 (R5) | `InsidePartsTest`: the case's model has both blank 5.25-inch covers (`bay_525_upper`, `bay_525_lower`; the cage stands behind the upper one as the disk does today, so the front shows no change there) and no `bay_35` mesh; the floppy drive's node is at `bay_35` and its front face is in front of the case's front plane; `isa.2` and `isa.4..6` have no node. The front-view frame test of AC13 names the floppy drive's region | as named |
| AC12 (R5) | `ShopDataTests`, `PostScreenTests`: the floppy line appears once per floppy drive and not with none; the first job's whole text equals the recorded expected text (`tests/Core/Fixtures/`) | as named |
| AC13 (R6) | `InsideFramesTest` (frames, 640×480, labels hidden): for each part, including the floppy drive in the front view, its screen region (the box's corners through the camera) differs in mean colour and in detail from the ring around it, in the cover-off view and the front view | each differs by the named margin |
| AC27 (R6, proposed) | A Core test that each part folder's README has a features list and a source; the stereotype check run by a session on the laptop for each new or changed part, in the milestone that draws it, with the pictures and the fresh agent's answers posted on the PR | list present; 4 angles per part; the right kind named in at least 3, no confident wrong name in any |
| AC14 (R6) | `ModelsTest` (the power supply has more than its box's faces: a named count) and the reference frame | passes |
| AC15 (R7) | `LookOnlyTest` (in-engine, mouse press and drag on each of the eight parts) | tree, held item and message line unchanged for each |
| AC16 (R7) | `CardRemovalTest` and `CardFitTest` as they are, run with the new tree | pass |
| AC17 (R8) | `ShopDataTests`: the disk's slot is the cage's `slot.drive_35`, the floppy's the case's `slot.bay_35`; the CPU, each module and each card in a slot of the board | named slots |
| AC18 (R9) | `InsidePartsTest`: every new part's meshes are inside its own node, with its own label, and no `Mesh` resource is used by two parts | passes |
| AC19 (R10) | `tests/Game/FirstJob` (`make test-job`) | same fault, symptoms, steps, criteria and pay; within the `make_test_job` limit |
| AC20 (R10) | `ScrewsTest` and `CardHoverTest`: the card, its slot and the bracket screw can be hovered and pressed from the cover-off view, with the new parts in; the screw's hit area equals today's (a named size) | passes |
| AC21 (R11) | `heavy make models-check`; the validator on the first job (0027's command); `ModelNamesTests`/a Core test that no brand word is in any part file | byte-equal; no problem; none found |
| AC22 (R11, as amended) | `PartPowerTests` (as 0027 leaves it): nothing in `src/Game` or the power-on checks reads a figure; and the README test of AC2 | passes (see Risks) |
| AC23 (R12) | `make fps`, run on the laptop's GPU, not in CI (exclusive: the CPU lock and quiet marker, asked for first), with the cover off and every part in; a session reads the numbers and posts them on the PR, as 0019 did on #124 (Kieron, 18 Dec 2026: "Make fps doesn't need human check but does need laptop please declassify it") | average 60 fps or better |
| AC24 (R13) | `make check-docs`; `DocumentedPartsTests` and a test for each document | exit 0; names found |
| AC25 (R1, R3, R5, R10) | `make check`, with the old tests updated and the frames recorded again | exit 0 |
| AC26 (R2) | 0027's command on the first job | no problem, no note for the disk |
| Data row | invalid fixtures: a memory with no `kilobytes`, a floppy with none, a job with `post.memoryKb`, a part in a slot of the wrong kind (a card in the CPU socket), two parts in one slot | each error names the key and the part |
| Documents row | `make check-docs` | exit 0 |
| UI row | the frame tests and the mouse tests above | measured at 640×480 |

## Risks

- **AC22's wording and 0027.** Spec AC22 said nothing outside the data reads a power figure, but 0027's power rule (M4) reads them in Core, to check a machine. This plan PR amends AC22 to "nothing in play (`src/Game`, the power-on checks) reads a power figure; only 0027's machine check does" (the PO's recommendation; Kieron decides with his click on this PR).
- **The "larger than standard" note moves to the cage (expected).** The cage spans both 5.25-inch bays (0027 measured today's cage and disk at 0.152 m tall, with the bays 0.06 m apart), so 0027's note will probably move from the disk to the cage. AC26 allows it: it rules out a note for the hard disk only.
- **The first meshes of nested parts.** The cage holds the disk, the board the CPU, memory and cards, and a hover must name the part under the pointer, not its owner. 0019 does this for the card and the fan; M1 shows it with the cage first. Until 0025, neighbouring parts may share yellow edges (bug 0020).
- **Frames.** The reference frames change with every new part. They are recorded in the software renderer (`PCSHOP_RECORD_BASELINES=1`, under `heavy`/xvfb) and compared with a tolerance in CI; if CI's pixels differ from the laptop's, they are recorded again from CI's output. Never from a real GPU.
- **Speed:** many more meshes, so `make fps` in M5 is the check; if it falls below 60, the plan stops and goes to Kieron (the renderer is decided: Compatibility).
- **The case's model is touched** (the blank 3.5-inch cover goes); the case's own tests and the cover's must still pass.
- **Power sources:** each new figure needs a real period reference; a part with no source found has no figure (the field is optional) and the README says so.
- Architecture decision needed: none; no ADR trigger met (ADR 0001 is about the language; no new library, framework or datastore) (no ADR).

## Descopes

None.
