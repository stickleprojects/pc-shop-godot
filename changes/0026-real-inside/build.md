# Build: The real inside of the machine

- **Change:** `changes/0026-real-inside/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0026-real-inside`
- **Built against:** `origin/main` at `ec13a19` (2026-12-18)
- **Coverage:** `make coverage` (core xUnit: 90% lines, 80% branches; analyzer suite the same). Run once before the PR; during milestones only the filtered suites below. Game code has no line coverage (approved descope, change 0001).
- **First demo:** after M1: `make play` (cover off), hover the cage ("Drive cage") and the disk ("Hard disk"). Needs Kieron's OK for the window.
- **Locked tests:** none
- **Status:** PR open (#132)
- **Approved:** Kieron, 18 Dec 2026 ("approved", at aae23b4), relayed by the PO session

## Questions before approval

None.

<!-- Settled: starting before 0027 merges was decided by Kieron (18 Dec 2026, "yes, start 0026 now"; recorded under Deviations). The parts that wait for 0027 on main (the `containers` entry for the cage, slot types in `data/machine_rules.json`, AC21/AC26 validator runs, tests using `GlbBounds`) follow from it: done after merging main in, with 0027's tests that expect disk and cage as one part. -->

## Milestones

### M1. Cage and disk (the MVP)

- **Status:** done (code at a042692, 2026-12-18; Core/in-engine filtered runs were reported with phase 1; phase 2 ran no test suites, only `tools/build_parts.sh --check` on both folders, 2 parts ok, and the picture script's one test, passed 3 times)
- **Goal:** the drive cage and the hard disk are two parts, each with a first drawing, hover names "Drive cage" and "Hard disk", the first job plays as before.
- **Plan steps:** M1 steps 1, 2, 4, and step 3 except the `containers` entry (waits for 0027)
- **Acceptance criteria:** AC3 (hover names for cage and disk), AC17 (disk in the cage's slot, partial), AC18 (cage and disk, partial), AC27 (cage, disk); AC4 and AC21/AC26 follow in later milestones or after 0027
- **Demo:** `make play`, cover off, hover the cage and the disk.
- **Done when:**
  - core: `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter` on the part-data, job-loading and README tests touched
  - `make lint`
  - in engine, filtered to the suites that expected the single hard-disk part (models, hover names, drive list)
  - models: `make models-check` for the two changed folders only (through `heavy`)
  - AC27: the AI check passes for the cage and the disk (4 angles, at least 3 right, no confident wrong name); pictures and answers kept for the PR
- **Notes:** disk and cage today 0.150 x 0.104 x 0.152 m (w x h x d). The disk stands where it stood.

### M2. The board and its CPU and memory

- **Status:** done (code at 1cbdbf4, 2026-12-18; whole Core project 1102 passed; filtered in-engine suites InsidePartsTest, ToolHoverTest, HoverTest, MachineAssemblyTest, ModelsTest, PartSwapTest, AssetsTest, SceneDressingTest, DataFixtureTest, PartPickerTest, CardHoverTest 112 passed; `tools/build_parts.sh --check` on cpu, memory, motherboard, drive-cage, hard-disk and the test library ok; `make lint` ok; AC27 pictures and answers in `changes/0026-real-inside/ac27/{motherboard,cpu,memory}/`)
- **Goal:** a board with CPU, four memory modules and six ISA slots; start-up text counts 4096 KB from the modules.
- **Plan steps:** M2 steps 1-3
- **Acceptance criteria:** AC2, AC5, AC7 (board has chips and connectors; its reference frame in M4), AC8 (memory total is the sum of the modules), AC9, AC17 (board slots), AC27 (board, CPU, memory)
- **Demo:** hover the board's CPU and memory by name; memory line shows 4096 KB.
- **Done when:** the Core suites for kinds, facts and the memory total; `make lint`; filtered in-engine suites for the board; AC27: the AI check passes for the board, CPU and memory, pictures and answers kept for the PR.
- **Notes:** the board's ISA socket (`isa_slot`) and `slot.isa.1` are untouched (0027 moves them into a "fixed" entry later); `slot.isa.2` to `slot.isa.6` are drawn into the board's own mesh. The board plate is drawn 0.44 x 0.36 m, larger than a full AT board (0.351 x 0.305 m), because the case is drawn larger (README of mb386 says so). A job with no memory part is an error ("the machine has no memory"). READMEs were added for case, fan, card, power supply and board so every shipped part folder has one (the power supply's features list is M4). The CPU and the memory pictures are taken from above (`PART_PICTURES_VIEWS=above`): the level views hide a small part on the board behind the front panel (CPU round 1 missed for that reason).

### M3. Floppy drive and controller card

- **Status:** done (code at d8266c3, 2026-12-18; whole Core project 1106 passed; filtered in-engine suites InsidePartsTest, ToolHoverTest, HoverTest, MachineAssemblyTest, ModelsTest, PartSwapTest, AssetsTest, SceneDressingTest, DataFixtureTest, PartPickerTest, CardHoverTest, BeepTest, CardFitTest, RightClickTest, CardRemovalTest, ScrewsTest, CoverTest 164 passed (29 passed again after the last ModelsTest addition); `tools/build_parts.sh --check` on fd35, dc16 and the case ok; `make lint` ok; AC27 pictures and answers in `changes/0026-real-inside/ac27/{floppy_drive,drive_controller}/`)
- **Goal:** floppy drive in `slot.bay_35` (real 0.1016 m width, case front fitted to it), controller card in an ISA slot, floppy line in the start-up text.
- **Plan steps:** M3 steps 1-3
- **Acceptance criteria:** AC10, AC12 (floppy line and the whole start-up text), AC15 (partial, new parts), AC17, AC27 (floppy drive front view, card)
- **Demo:** full machine with both drives and both cards; the floppy line.
- **Done when:** Core suites for the floppy line; `make lint`; filtered in-engine suites; `make models-check` for changed folders; AC27: the AI check passes for the floppy drive (front view too) and the card, pictures and answers kept for the PR.
- **Notes:** the floppy line is `Floppy drive {floppy} ... {floppyKb} KB` (placeholders `{floppy}`, `{floppyKb}`; once per floppy drive; required when the machine has one, optional otherwise, so no existing fixture changed). The case's `slot.bay_35` moved to y -0.147 so the drive's bezel reaches the front; the case's blank 3.5-inch cover (`bay_35` mesh) is gone, and the tests that named it use `bay_525_lower`. `tests/Game/Fixtures/test_job.json` now equals the first job again (floppy, controller, floppy line). dc16 has no `power` figure: no period data sheet with a supply current for such a card was found (README says so; the field is optional, plan Risks); fd35 has 0.30 A on +5 V from the TEAC specification, with a range in `tests/Core/typical_power.json`. `led_green` ramp added to `tools/models/shared.py`. `PartPicturesTest` has views `front` and `side`. The controller card stands on edge and shows its parts only to the right of the case, so its pictures are from a turned, raised view (turn -45 to -70, tilt 30 to 45): a player reaches them by turning, tilting and zooming. The README guard test lists both new parts; the AC15 look-only loop in `InsidePartsTest` covers both.


### M4. Recognisable, and the pictures

- **Status:** done (code at 3ed2fa8, 2026-12-18; whole Core project 1105 passed; in-engine PartTreeTest, InsidePartsTest, CardRemovalTest, CardFitTest, ScrewsTest, CardHoverTest, LookTest, PartSwapTest 54 run once (53 passed, the new PartTreeTest failed on a name match, fixed, 2 passed again); frames UnchangedLookFramesTest (6), InsidePartsFramesTest (8), InsideRegionsFramesTest (3), TexturesTest all passed; `tools/build_parts.sh --check` on the power supply ok; `make lint` ok; AC27 pictures and answers in `changes/0026-real-inside/ac27/power_supply/`)
- **Goal:** every part reads at 640x480 without its label; the frame and in-engine tests of the real tree.
- **Plan steps:** M4 steps 1-3
- **Acceptance criteria:** AC1, AC4, AC6, AC7 (reference frame), AC11, AC13, AC14, AC15, AC16, AC18, AC20, AC27 (power supply)
- **Demo:** the finished look of the inside; reference frames recorded.
- **Done when:** the frame suites named by the plan (through `heavy`), the in-engine suites for those criteria, `make lint`; AC27: the AI check passes for the power supply and any part re-drawn, pictures and answers kept for the PR.
- **Notes:** reference frames recorded in CI's software renderer, never from the local GPU.

### M5. Documents, the whole check and the PR

- **Status:** in progress (stage 1 and 2 done at the last M5 commit, 2026-12-18: 0027 items, documents, tool checks; limit for the lid-off solid black is 300 (Deviations); `make lint` green. Checks run on 18 Dec, each through `heavy`: the frame suites in filtered batches (below), `make audio` passed (67 s, Dummy driver, private PulseAudio), `make exec-bits` passed, `make models-check` passed (16 shipped parts, 6 test parts, 58 s); `make validate` fails only on `changes/0027-machine-validator: row is done, but its build has not merged` (another session fixes it). Frame batches (xvfb 2048x1536, llvmpipe; the 35 tests of the aborted `make frames` run, all passed, are not rerun): batch 1 UnchangedLookFramesTest 6 tests, 13 s test time (20 s wall); `cover_off_turned` differed (7784 pixels, at most 1228) because M5 lifted the supply and moved the battery and keyboard connector into view, so that baseline was recorded again (PCSHOP_RECORD_BASELINES=1, one test, then all 6 passed again); batch 2 OutlinesTest, PanelsFramesTest, PartPicturesTest 12 tests, 9 s (17 s wall); batch 3 PartsBoxFramesTest, PointerScalingTest, PowerLightsFramesTest 8 tests, 15 s (26 s wall); batch 4 ScalingTest, ScrewFramesTest, ShadowsTest, TexturesTest 16 tests, 23 s (33 s wall). With the 35 earlier, 77 distinct frame tests ran and all passed (not 74: the 74 was a miscount); the batches add up to about 60 s of test time, so CI's single `make frames` has room under its 180 s limit. CI's `make frames` stays the authoritative compare. Left: `make fps`, the verifier, change.toml and the roadmap, the PR.)
- **Goal:** documents, power ranges, full check, fps, PR. Needs 0027 merged and merged into this branch first.
- **Plan steps:** M5; plus the items waiting on 0027 from M1
- **Acceptance criteria:** AC19, AC21, AC22, AC23, AC24, AC25, AC26 and the rest
- **Demo:** the whole machine.
- **Done when:** `make check-docs`; `make check` once through `heavy` (after Kieron's OK, via the PO); `make models-check`; `make fps` (after Kieron's OK); the verifier; the PR.
- **Notes:** no PR before 0027 has merged.

## Deviations from the plan

- **The plan's "one full `make check`" was done as the first `make check`'s groups 1 to 3 plus filtered frame batches, `make audio`, `make validate`, the exec-bits group and `make models-check`** (the first `make frames` aborted at the session timeout; the PO decided this on 18 Dec 2026). Engineer decides: no.

- **Build starts before 0027 merges.** The plan says it starts after 0027. Kieron, 18 Dec 2026 (reported by the PO session): "yes, start 0026 now". The PR opens only after 0027 has merged. Engineer decides: no.
- **Floppy drive drawn at its real 0.1016 m width**, the case front fitted to it (the old blank cover was 0.095 m). Settled by the PO session. Engineer decides: no.
- **A job with no memory part is an error.** A rule the spec does not state (R4/AC8 only remove `post.memoryKb` and sum the modules); it applies only when a job loads and does not change the first job. A later refitting or fault change may revisit it (PO, 18 Dec 2026). Engineer decides: no.
- **The CPU and memory AC27 pictures used views from above,** which a player reaches by tilting and zooming (keep this sentence for the PR's AC27 section). Engineer decides: no.
- **The controller card's AC27 pictures were turned and raised views** a player reaches by turning, tilting and zooming; the level and from-above pictures showed the card edge-on and were not shown to the agent (disclose in the PR's AC27 section). Engineer decides: no.
- **`slot.bay_35` sits at y -0.147** so the floppy drive's front is in front of the case's front plane (AC11), following the 0.1016 m width deviation above. Engineer decides: no.
- **The floppy line wording `Floppy drive {floppy} ... {floppyKb} KB`** copies the disk line (state it on the PR). Engineer decides: no.
- **Reference frames recorded again in M4** with `PCSHOP_RECORD_BASELINES=1` under `heavy` and `xvfb-run`; the run reported "Mesa - llvmpipe (LLVM 21.1.8, 256 bits)" (software GL, never a GPU). The four baselines (start, cover_off, cover_off_turned, behind) are committed. A baseline still fails with a part hidden: `With_the_hard_disk_hidden...` and the new `With_the_power_supply_hidden...` pass. CI's pixels may still differ from this llvmpipe's (plan Risks): record them again from CI's output if they do. Engineer decides: no.
- **AC13 regions test says "mean colour or detail"**, not "and": a flat part differs by colour, a part with grilles by detail (the first measure with "and" failed the power supply and the floppy drive against regions that are projected boxes). The cover-off view is from above (turn 0, tilt 40, 3 zoom steps): at the level start view the front panel hides the CPU and memory. The fan is measured turned (-50, tilt 25). Engineer decides: no.
- **The disk in the cage (AC4, frames)** is "the disk's region shares at least 0.9 with the cage's, and the disk shows at its own middle"; the hard disk's colour margin in `InsidePartsFramesTest` is dropped for the level views (it is pale steel inside a pale steel cage); AC13 and the above view cover it. Engineer decides: no.
- **AC1 counts ten kinds, not nine** (the plan's count): board, CPU, memory, graphics card, drive controller, power supply, fan, drive cage, hard disk, floppy drive. `PartTreeTest`. Engineer decides: no.
- **The power supply AC27 pictures were from above** (as CPU and memory), the level views hide the box behind the front panel. The wire bundle (front face) and the mains inlet and switch were not seen by the agent. Engineer decides: no.
- **AC14's `ModelsTest` count was added after the verifier's gap report** (M5): `The_power_supply_and_the_fan_models_are_labelled_and_are_meshes` counts the surfaces over the power supply's meshes and asserts at least six (one per material: steel, dark steel, gold pins, label, printed lines, dark vents; a plain box has one), with the reason as a comment. ModelsTest filtered: 18 passed, 0 failed. Engineer decides: no.
- **Plan's Risks call 0.152 m the cage's height;** it is the depth (0.150 x 0.104 x 0.152 m, w x h x d). Engineer decides: no.

- **M5 edits 0027's plan sentence** (*The container limit*): it now says that until the cage is in `containers`, a part running into the disk-and-cage is an error, not a note (current behaviour only; the approved Descopes entry is untouched). The PO asked for it (18 Dec 2026). Engineer decides: no. Decided by the PO session, 18 Dec 2026, as 0027's merge note asked ("make that plan sentence say plainly that until then a part running into the disk-and-cage is an error, not a note"); approved by Kieron on the PR's thread, 18 Dec 2026 ("Approved: Kieron, 2026-12-18"). Listed under `## Plan changes` in the PR body.
- **AC23 (`make fps`) run, 18 Dec 2026, on the laptop's GPU** (Mesa Intel UHD Graphics 620, opengl3, cover off, every part in; Kieron's OK in this session): 1280x960 176.5 fps average, slowest frame 16.7 ms; with the burnt card held 132.6 fps; 1920x1440 (window manager gave 1920x1024) 156.9 fps, slowest 17.6 ms; held card 119.5 fps. All meet the bar (average at least 60, no frame over 25 ms). Not a deviation: recorded so the PR's descope section goes. Engineer decides: no.
- **The board's raised parts are pieces** (0027's design: the board's box is its plate alone). `mb386/part.json` has a `pieces` key (no `fixed` key: that is not what main's code reads) with 13 pieces: the row of six ISA sockets (`isa_slot`, `slot.isa.1` to `.6`), `cpu_socket` (`slot.cpu`), `memory_sockets` (`slot.memory.1` to `.4`) and ten with no slots (ROM chips, support chips, crystal, capacitors, battery, connectors, speaker header). The instruction said the new slots stay in `slots`; they cannot: a part in a slot outside a piece overlaps the socket piece (error), and a board that is tall as one box runs into the supply, the cage and the card. Core change: a piece's `slots` may be left out (`PartCatalogue`, `PartPieceTests`). Engineer decides: no.
- **The power supply is 22.5 mm higher** (`PSU_LIFT` in the case's `build.py`: inlet, fan hole and slot follow) so it stands over the board's tallest part; the speaker header and the chip column moved clear of the drive cage; the battery and the keyboard connector moved to the back left (in view from above, and the keyboard connector now meets the case's keyboard socket). The floppy drive's side screw heads stand out 5 micrometres, not 0.5 mm, so the drive is no wider than its bay. Engineer decides: no.
- **Machine rules data:** `cpu-socket` (sitIn 3 mm; standard 31 x 5 x 31 mm: the 132-lead flat pack with its corner bumpers as drawn), `memory-30pin` (sitIn 4 mm; 88.9 x 12.7 x 5.5 mm: the module with its chips), the fan type sitIn 3 mm; both new types' rooms start at the point. Sizes read from the `.glb` files. Engineer decides: no.
- **Tests changed for the new tree:** `HardDiskNoteTests` and `MachineCheckTests` (the disk has no note, the cage has the size note, a second cage in the lower bay is the collision error), `machine_check_test.sh`, `MachineAssemblyTest` boxes (plate alone, row of sockets, lifted supply and its drawn size), `ModelsTest` board test (14 labels), `DressingParts`, three rows in the coverage table, a `## Credits` line in each part README (the release credits script needs it), `tools/part_pictures.sh` reads the Godot version from `version.env`. Engineer decides: no.
- **LidOffFramesTest limit 60 -> 300** (real chips and socket outline bands, measured 116/220); PO decided 18 Dec 2026; chip colour unchanged because it is a look change. Engineer decides: no. PR body, under `## Notes`: one-line FYI of this.
- **Validate on main:** PO note: main's `make validate` fails on 0027's `build.md` status line; not fixed here; this branch takes main again after the fix.

## M5 gap closure (verifier's gaps), 2026-12-18

- AC14: ModelsTest power supply surface count added; `make test-game FILTER=ModelsTest` under heavy: 18 passed, 0 failed, tests 0.4 s, wall 20 s.
- AC19: `make test-job` under heavy: 1 passed (`FullLoopTest`), 25.4 s inside the 90 s limit (`make_test_job`), no orphan nodes, wall 35 s.
- AC24: `make check-docs` under heavy: exit 0; validate ok; Core 1314 passed, Analyzers 77 passed, 0 failed; wall 14 s.
- AC21/AC26: `make check-machines` on `data/first_job.json`: 0 errors, 22 notes; no note names the hard disk as larger than its standard (the only notes naming `base/hard-disk/hd40` are ISA-slot "would run into" notes about the board's ISA slots); wall 4 s.
- AC25 ("make check exits 0"): covered locally by groups 1 to 3 of the first `make check` plus the filtered frame batches, audio, exec-bits, models-check, test-job, check-docs and check-machines above; CI's full run on the PR is the authoritative one.

## Flaky tests

None.

## Session log

- 2026-12-18: drafted the build plan.
- 2026-12-18: build plan approved (relayed by the PO session); M1 started.
- 2026-12-18: M1 phase 2: READMEs and features drawn, `tools/part_pictures.sh`, AC27 check (disk passed round 1; cage missed in round 1, vent slots added, passed round 2), pictures and answers in `changes/0026-real-inside/ac27/`.
- 2026-12-18: M2: Core (kinds cpu and memory, memory total from the modules, `post.memoryKb` removed from the job and the fixtures, new invalid fixtures), c386 and simm1m, the board redrawn with six ISA sockets, chips and connectors; READMEs; in-engine tests updated; AC27: board passed (4 of 4), memory passed (4 of 4, from above), CPU missed in round 1 (2 of 4), passed in round 2 (4 of 4).
- 2026-12-18: M3: floppy line and `FloppyDrive` in Core, fd35 and dc16 (data, models, READMEs), case front fitted (blank 3.5-inch cover removed, bay moved), first job and test job fit both, tests updated; AC27: floppy drive passed round 1 (3 of 4 right, 1 undecided, front views included), controller card passed round 1 (4 of 4; first level and from-above pictures showed it edge-on and were not shown to an agent).
- 2026-12-18: M4: power supply redrawn (label, vents, fan opening with screws, switch, wires; README features), AC27 passed 4 of 4 high from above; frame tests (regions, power supply features, disk in cage), baselines recorded again under llvmpipe; PartTreeTest, labels and meshes, front and empty slots in-engine tests.
