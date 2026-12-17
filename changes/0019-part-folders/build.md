# Build: A folder for each part

- **Change:** `changes/0019-part-folders/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0019-part-folders`
- **Built against:** `origin/main` at `d6ef50f` (17 Dec 2026)
- **Coverage:** `make coverage`; Core (`tests/Core`) and the analyzer suite, 90% lines and 80% branches each. `src/Game` has no line coverage (approved descope of change 0001). This repo has no `make local-check`: each milestone's check is `make lint`, `make validate` and the suites named below. Heavy runs go through `~/.local/bin/heavy`.
- **First demo:** after M1: the first job plays from start to finish with the hard disk loaded from its own folder, and everything else as it is today.
- **Locked tests:** none
- **Status:** in progress (M1 to M3 done, waiting for Kieron's playtest of M3 before M4)
- **Approved:** Kieron, 17 Dec 2026, for M1: "focus on doing 1 first for mvp so the game works with the as-is and that one model". M2: "yes go ahead", 17 Dec 2026, after playing M1. M3: asked on 17 Dec 2026 whether to take in #109 once merged, run the affected tests and then start M3; Kieron: "109 is now merged". M4 to M6 are an outline, to be agreed with Kieron before each starts.

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

Parts move into folders a few at a time, and **the game plays from start to finish after every milestone**. Until a part's turn comes, it stays as it is: drawn by `tools/make_models_blend.py`, with its facts in the job's file. Stop after M1 and let Kieron try it before any more parts move.

### M1. MVP: the hard disk in its own folder

- **Status:** done (a6c8832, 17 Dec 2026, Core 945 + analyzers 77 xUnit tests, in-engine 69 filtered + 5 frame; coverage Core 99.79% lines / 98.07% branches, analyzers 98.92% / 93.02%)
- **Goal:** the hard disk is a part with its own folder, data and model, put in the case through a slot. Nothing else moves.
- **Plan steps:** 1, and the hard disk's share of 2 to 6
- **Acceptance criteria:** AC2, AC3, AC5, AC8, AC9, AC10, AC14, AC15, AC16, AC17, AC18, AC21 (all partial: the hard disk only)
- **Demo:** play the first job: the disk looks the same in its bay, shows its name on hover, and the start-up text still says 40 MB.
- **Steps:**
  1. Save the four baseline frames from `main`, with `UnchangedLookFramesTest`.
  2. Move the shared drawing code out of `make_models_blend.py` so that a part's `build.py` can use it too. Every `.glb` stays byte-identical.
  3. `assets/parts/base/hard-disk/hd40/` with `build.py`, `part.json` and `model.glb`. The disk and its cage leave the case model, and the case gets the point `slot.bay_525_upper`.
  4. Core reads and checks the part's data, and decides whether it fits the slot. The job names the disk and its slot under `drives`, in place of `kind` and `megabytes`.
  5. Game loads the disk's model and puts it at the slot. The export includes the part's files.
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`, `make coverage`
  - `heavy make models-check`, with every model except the case byte-identical to `main`'s
  - the disk in its slot matches the old case's triangles in place and material, to 0.01 mm
  - `make test-game` filtered to the suites for the disk, hover, the power lights, the models and the full loop
  - `UnchangedLookFramesTest`, which also fails with the disk hidden
- **Notes:** The case keeps its own facts and its `slot.isa.1` for now. `models.blend` stays in git until M4.
  - **Order and commits:** step 1 `5aaac80` (baseline frames and `UnchangedLookFramesTest`), step 2 `053ab8c`, step 3 `02d1f7e`, step 4 `72bf478`, step 5 `906b937`, documents `a6c8832`.
  - **Baseline frames** were recorded from `main`'s code (before any change) under xvfb and Mesa software GL, so a rerun on unchanged code differed in 0 pixels. After the move the four frames differ in 0, 0, 3 (2 beyond the channel tolerance) and 0 pixels. The test allows 0.4% of the frame (1228 pixels) at 24 channel steps, and with the disk hidden the cover-off frame differs in 5976 pixels, so a missing part is caught. GitHub's Mesa may draw other edge pixels: unverified until CI runs. Copies of main's `.glb` files for the gates are in the session scratchpad, not in the repo.
  - **Step 2:** `tools/models/shared.py` holds `RAMPS`, `Builder`, the materials, `TEXTURES`/`SMOOTH` (filled in by the model script) and `export_glb`; `make_models_blend.py` imports it. The `.glb` files exported from the rebuilt `models.blend` were byte-identical to main's before step 3.
  - **Step 3 gate:** all `.glb` except `case_at_desktop.glb` are byte-identical to main's (`git diff --name-only origin/main -- assets/` lists the case and `models.blend` only). A throwaway Blender script (not committed) imported main's case and the new case with `hd40/model.glb` at `slot.bay_525_upper`: 1210 triangles on each side (764 case + 446 disk), every old triangle matched one new triangle with the same material, worst vertex deviation 0.00003 mm (limit 0.01 mm). The disk is drawn in the case's frame and turned into its own by `Builder.turn`, which triangulates first so that a rectangle's diagonal does not change with rounding.
  - **Slot point:** `slot.bay_525_upper` is at the disk's middle (0.13, -0.10, 0.125 m in the case's frame), turned 90 degrees about x so that its up axis points out of the front. `bay_upper` is gone; `bay_lower`, `floppy` and `psu_fan` stay for later milestones.
  - **Where the case's slot types are declared:** the job's `caseModels.<id>.slots` (slot name to the kind it takes), required, checked by Core and refused when the model lacks the point. It goes when the case becomes a part (M3).
  - **Export:** `export_presets.cfg` has `export_filter="all_resources"`, no include filter and an exclude filter that leaves out `tests`, `docs`, `tools` and similar, so `assets/parts/**` is exported like `data/first_job.json`. `release_files_test.py` now checks this for both presets. **Not verified:** an actual export (not approved for this milestone); M6 checks `PcShop.pck` with `check_zip.sh`.
  - **Not run (not approved):** the whole `make test-game`, `make frames`, `make check`, `make fps`, exports. In particular `DataFixtureTest`, `StockTest`, `TicketTest`, `CaptionsCoverageTest`, `AssetsTest` and the other suites that load the shop data or the case model were not run; the fixture jobs `alt_shop.json` and `poor_shop.json` were converted by the same rule as `first_job.json` and parse in the same code.
  - **Play it:** `dotnet build PcShop.csproj -c Debug`, then `.tools/godot/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64 --path .` in the worktree (a live Godot window: exclusive on the laptop).

### M2. The power supply and its fan

- **Status:** done (584db58, 17 Dec 2026, Core 993 + analyzers 77 xUnit tests, in-engine 130 filtered + 5 frame; coverage Core 99.80% lines / 98.12% branches, analyzers 98.92% / 93.02%)
- **Goal:** both are parts in their own folders, with the fan in the power supply's slot.
- **Plan steps:** their share of 2 to 6
- **Acceptance criteria:** AC2, AC3, AC5, AC8, AC9, AC10 (partial: these two)
- **Demo:** the first job plays as before, fan sound included.
- **Done when:** as M1, with the fan's sound suite
- **Notes:**
  - **Order and commits:** models `62fcf1a`, Core and the job's data and fixtures `1f6004d`, Game, Game tests and documents `584db58`.
  - **Parts:** `base/power-supply/abc1` (`fits` `power-supply`, `slots` `[{ "point": "slot.fan", "takes": "fan" }]`) and `base/fan/f80` (`fits` `fan`, `volumeDb` 2.5), each with `build.py`, `part.json`, `model.glb` and its `.import`. The hover names are the models' labels, as before ("Power supply", "Power supply fan"), and `MachineAssemblyTest` checks that `part.json`'s names agree. No power figures (M6).
  - **Step 3 gate (models):** every `.glb` except `case_at_desktop.glb` is byte-identical to the one on the branch before this milestone (copies in the session scratchpad `m2-before/`), the hard disk's included. A throwaway Blender script (`gate/gate2.py` in the scratchpad, not committed) imported the old case and the new case with `abc1` at `slot.power_supply` and `f80` at the power supply's `slot.fan` (the power supply's slot matrix composed with the case's): 764 triangles on each side (540 case + 86 power supply + 138 fan), every old triangle matched one new triangle with the same material, worst vertex deviation 0.00003 mm (limit 0.01 mm). The hard disk is in neither side, as the current case has none.
  - **Slot points:** `slot.power_supply` is at the middle of the power supply's box (0.165, 0.13225, 0.0835 m in the case's frame), not turned (up axis up). `slot.fan` is a child of the power supply's root in its own model, at (0.086, 0, 0), turned 90 degrees about y so that its up axis points out of the right side (+x), where the fan is drawn. `psu_fan` is gone from the case; `bay_lower` and `floppy` stay for M3.
  - **Shared drawing code:** `add_empty`, `c14_outline` and the C14 sizes (`INLET_SIZE`, `INLET_CHAMFER`, `INLET_WALL`) moved to `tools/models/shared.py`; `export_glb` now links the root's children (a named point) into the scene it makes. `Builder.turn` settles the faces' directions before it triangulates, as `finish` does, because without it the fan's 12-sided hub cap was cut differently from the old case's (the first gate run found it); the hard disk's `.glb` stayed byte-identical.
  - **Core:** `Part` has `Slots` (`PartSlot`: point and takes, read from `part.json`'s optional `slots`: a name that starts with `slot.`, used once). `FittedPart` has `Parts` (the parts in its own slots). `PartKinds` reads a fan's `volumeDb`. `ShopData.Fit` is the one method that places every job entry (the owner must have the slot, the slot must take the part, nothing else may be in it) and recurses through the entry's `slots` object; the power supply and the drives both go through it. `SlotOwner` (internal) is the slots an owner offers with which are filled. `PowerSupply.FanId` is now the fan part's id and `ShopData.FanModel` is made from that part; `ShopData.FanModels`, `fanModels` and `machine.powerSupply.fan` are gone and refused by name, and a power supply with no fan (no part of kind `fan` in its slots) is refused. The error for a repeated slot now says "which another part already fills".
  - **Game:** `MachineAssembly.Place` calls one private recursive `Fit` per owner: the case, then each placed part with the slots its `part.json` lists. A part's model is checked against its slots both ways before it is placed. `Bench.FittedParts` is the placed nodes, parents before their children (power supply, fan, disk); tests pick one by its model path. The slot point is found in the owner's own subtree: the point names inside one owner must be unique (they are, for each part).
  - **Fixtures:** `data/first_job.json`, the 77 Core job fixtures and the 3 Game ones were converted by a throwaway script (the fan in `machine.powerSupply.slots."slot.fan"`, `fanModels` dropped, `slot.power_supply` added to each case's slots); the fan volume fixtures now name fixture fans (`tests/Core/Fixtures/parts/test/fan/vol-missing`, `vol-negative`, `vol-text`, `quiet` at 1.5 dB) and `jet-fan` is the unknown part `base/fan/jet`. 19 new job fixtures cover the new refusals (old fan keys, a missing or unknown power supply part or slot, a part that is not a power supply, no fan, a fan slot the power supply lacks, a part that does not fit the fan slot, an unknown key). `PartCatalogueTests`, `SlotFitTests` and `ShopDataTests` hold the exact errors.
  - **Frames:** `UnchangedLookFramesTest` passes against the baselines from M1, which were not regenerated: the four frames differ in 0, 0, 3 (2 beyond the channel tolerance) and 0 pixels, and with the disk hidden the cover-off frame still differs by far more.
  - **Run:** `make lint`, `make validate`, `make test-tools` (29 cases pass), `make coverage` (Core 993, analyzers 77), `heavy make models-check` (every `.glb` matches `models.blend`, 3 parts ok), `make test-game` filtered to MachineAssemblyTest, InsidePartsTest, HoverTest, PowerLightsTest, ModelsTest, FullLoopTest, FanSoundTest, DataFixtureTest, StockTest, TicketTest, CaptionsCoverageTest and AssetsTest (130 passed, no orphans), and `UnchangedLookFramesTest` (5 passed, run with the Makefile's frames recipe and that filter).
  - **Not run (not approved):** the whole `make test-game`, `make frames`, `make check`, `make fps`, `make audio`, exports, `make play`. Suites outside the list that read the power supply or the fan, or the shop data: HandViewTest, PauseMenuTest, PowerTest, ToolHoverTest, LookTest and the frame suites InsidePartsFramesTest and TexturesTest (they find the nodes by name anywhere in the scene, which did not change). `release_files_test.py` ran as part of `make test-tools`.

### M3. The motherboard, graphics card and case

- **Status:** done (commits `3450063`, `513267a`, `84c02de` and the documents, 17 Dec 2026; Core 1,032 + analyzers 77 xUnit tests, in-engine 317 filtered + 5 frame + 1 job; coverage Core 99.80% lines / 97.96% branches, analyzers 98.92% / 93.02%)
- **Goal:** every part has its folder, and the job is a tree of named parts with no part facts. Old job data is refused by name.
- **Plan steps:** the rest of 3 to 6
- **Acceptance criteria:** AC1, AC3, AC4, AC5, AC7, AC8, AC9, AC10, AC14, AC16, AC17, AC18, AC20
- **Demo:** the first job plays as before, and the bare board shows "Motherboard" on hover.
- **Done when:** as M1, with the card and hover suites
- **Notes:** The largest milestone, and the one most affected by 0021's test job.
  - **Order and commits:** half A, models `3450063` (motherboard, graphics card, the case's `slot.motherboard`; `slot.isa.1` leaves it); Core, job, fixtures, Game, tests and documents `513267a` (the job is a tree of named parts, the card and motherboard are parts). Half B `84c02de`: the case and its cover move into `assets/parts/base/case/at-desktop/`, the case leaves `scenes/main.tscn`, `MachineAssembly` places it. Each half left the game playable.
  - **Models (gate):** every `.glb` not meant to change is byte-identical to the one before M3 (bench, screw, monitor, power cable, parts box, hard disk, power supply, fan; copies in the session scratchpad `m3-before/`). The graphics card `vga16/model.glb` is byte-identical to the old `vga_card.glb`, the case's `cover.glb` to the old `cover.glb` (so no triangle check was needed for those two). The case's `model.glb` differs from the old `case_at_desktop.glb` in its points only (the card, plate and old socket points go; `slot.motherboard`, `slot.bay_525_lower` and `slot.bay_35` come, `bay_lower` and `floppy` go). A throwaway Blender script (`gate/gate3.py` in the scratchpad, not committed) imported the old case and the new case with `mb386` at `slot.motherboard`, and the old card against `vga16`: case and motherboard 436 triangles on each side, every old triangle matched one new one with the same material, worst vertex deviation 0.0 mm (limit 0.01 mm); the card 932 and 932, 0.0 mm. The new case `model.glb` equals the half-A one byte for byte, so the assembled machine is the half-A gate's.
  - **Case folder:** `build.py` is the case's and cover's drawing, moved out of `tools/make_models_blend.py` (which now draws the props only); `build_parts.sh` writes and compares every `.glb` a build makes (so `cover.glb` too). `models-check` still passes: bench, screw, monitor, power cable and parts box match `models.blend`, 6 parts ok. The `.import` settings of the moved files differ from the old ones in their paths only.
  - **Parts:** `base/motherboard/mb386` (name "Motherboard", `fits` `motherboard`, slot `slot.isa.1` taking `isa`), `base/graphics-card/vga16` (name "VGA card", `fits` `isa`, `price` 45, `cardKind` `vga`), `base/case/at-desktop` (name "Case", `noiseReductionDb` 4.5, five slots). `PartCatalogue` reads `price` and the kind facts `noiseReductionDb` and `cardKind`.
  - **Job:** `data/first_job.json` is the final shape: `machine.build` is the case with its `slots` tree (motherboard, with the card on it and its faults; power supply and its fan; hard disk), `stock` names the card part. Refused by name, with the old key in the message: `machine.case`, `machine.powerSupply`, `machine.drives`, `machine.card`, `machine.fan`, and at the root `caseModels`, `fanModels`, `card`. `docs/shop-data.md` has the format. Faults stay in the job, on the part entry (only the graphics card's entries have any). `tools/play.sh` empties every `faults` list; `tools/tests/play_test.sh` follows the new shape.
  - **Game:** `MachineAssembly` is an instance now: it loads the case from its folder, the cover from `cover.glb` beside it and every part through the one `Fit`, and holds the case, cover, parts, the card and its slot point (nothing in a static field). `Bench`, `BenchProps`, `PartsBoxView` and `FpsBench` ask it for those (no fixed paths or node names for the case, cover or card). A card dropped on a drive bay lands where a missed drop does (`CardFitTest`).
  - **New tests:** `MachineAssemblyTest` (case and cover from the part's folder and not in `main.tscn`; the motherboard in the case's slot and the card in its slot, each at the old place; a case model lacking a listed slot refused), `InsidePartsTest` (the bare board is named "Motherboard", only its own meshes are highlighted), `CardFitTest` (card dropped on the empty 3.5-inch bay is not fitted), about 50 Core job fixtures and tests for the refusals.
  - **Run:** `make lint`, `make validate` (23 valid), `make test-tools` (43 pass, after the renamed test was put back for the coverage-table check), `make coverage`, `heavy make models-check`, `make test-job` (1 passed, 25 s), `UnchangedLookFramesTest` through the Makefile's frames recipe (5 passed; the baselines were NOT regenerated), and `make test-game` filtered to: MachineAssemblyTest, ModelsTest, AssetsTest, HoverTest, InsidePartsTest, CardFitTest, CardRemovalTest, HandViewTest, ScrewsTest, SceneDressingTest, StockTest, TicketTest, DataFixtureTest, FanSoundTest, PowerLightsTest, PartsBoxTest, BenchSceneTest, CoverTest, FpsBenchTest, ToolHoverTest, LookTest, CardHoverTest, PauseMenuTest, PowerTest, CaptionsCoverage, CameraTest, StartViewTest, SmokeTest, ProjectSettingsTest, GuardsTest, HandBackTest, PrimeTest, SoundLogTest, RightClickTest, ToolbarTest (317 passed, no orphans). No shutdown abort (exit 134) in any of the runs in M3.
  - **Not run (not approved):** the whole `make test-game`, `make frames`, `make check`, `make fps`, `make audio`, exports, `make play`. The frame suites InsidePartsFramesTest, TexturesTest, PointerScalingTest, OutlinesTest, ShadowsTest and HandViewFramesTest read the case through `bench.CaseBody` (and the card as `vga_card`), which still hold; they were not run in M3.
  - **Taking in 0021 (#109), from a trial merge on 17 Dec 2026 (compiled, tests not run):** `Makefile` conflicts in two lines (keep both sides) and `ShopDataPath.cs` in one (keep the test job, with `ShopLoader.Catalogue()`). `CaptionsCoverageTests`, `EngineSpeedTests` and `FullLoopTest` need the catalogue passed to `ShopData.Parse`; `MachineAssemblyTest` calls `ShopDataPath.TestJob()` in place of `Shipped()`. `tests/Game/Fixtures/test_job.json` is converted together with `data/first_job.json`.
  - **0021's guards, from its session:** the list in `start-states.md` may only shrink, so new tests reach a state with the `StartAt` helpers; new in-engine tests load with `SceneRunners.Load(scene, TestClock.Fast)` unless they measure real time; renaming a test named in `kept_at_normal_clock.txt`, `repeats.md` or `coverage-table.md` means updating that list; every time limit lives in `tests/time_limits.json` (`make_test` 240 s, `engine_speed` 10 s).

### M4. The props, and `models.blend` leaves git

- **Status:** todo
- **Goal:** the bench, monitor, parts box, power cable and screw get folders too, and the old script and `.blend` go.
- **Plan steps:** the rest of 2
- **Acceptance criteria:** AC11, AC12, AC13
- **Demo:** `make blend`, then open `build/models.blend` to see every model.
- **Done when:** `make lint`, `make validate`, `make test-tools`, `heavy make blend`, `heavy make models-check`, the filtered model suites and `UnchangedLookFramesTest`
- **Notes:**
  - **Added by Kieron, 17 Dec 2026** ("yes add both of those steps"), after M3's slow frame run was traced to a busy laptop, for more margin under the frame suites' 180 s limit:
    1. `PartPicker` keeps its list of pickable meshes instead of walking both pick roots on every pick (about 30% of a pick, and the hover pick runs every frame), refreshing it whenever meshes are added or removed under the roots. A test shows a mesh added or removed is picked or not, at once.
    2. `InsidePartsFramesTest` samples each view once and reuses that result for every part it checks, with no check weakened. The suite is timed alone before and after, with the load given.

### M5. Swap test with a second library

- **Status:** todo
- **Goal:** a machine with four different parts needs new folders and a job, and no code change.
- **Plan steps:** 7
- **Acceptance criteria:** AC6
- **Demo:** nothing in the shipped game; the test library's machine appears in the test only.
- **Done when:** `make lint`, `make coverage`, `make test-game` filtered to `PartSwapTest` (the reload case included), and `heavy make models-check` on both libraries
- **Notes:**

### M6. Power figures, documents and the PR

- **Status:** todo
- **Goal:** every power figure has a source, the documents are current, and the PR is open.
- **Plan steps:** 8, 9
- **Acceptance criteria:** AC2, AC15, AC19, AC21, and all the rest checked again
- **Demo:** the exported Linux game starts and loads the first job.
- **Done when:** `make lint`, `make validate`, `make coverage`, `make test-tools`; with Kieron's go-ahead each time, both exports with `check_zip.sh` and `smoke.sh`, `make fps`, and one full `make check` through `heavy`; then the `sdlc-verifier` subagent and the PR
- **Notes:** If no source turns up for a power figure, stop and ask Kieron.

## Deviations from the plan

- **Doesn't wait for 0021-test-speed** (plan.md, *Before step 1* and Risks). Kieron, 17 Dec 2026: "go with option B, proceed with this plan and we will reassess any impact of 0021 once we are ready". plan.md is amended on this branch. Engineer decides: yes, under `## Plan changes` in the PR.
- **Parts move a few at a time, the hard disk first, and the game works after each milestone** (plan.md, Steps: the branch was not playable between steps 3 and 6). Kieron, 17 Dec 2026: "i want to be able to migrate some models and have a working game", then the words under Approved above. plan.md is amended on this branch. Engineer decides: yes, under `## Plan changes` in the PR.
- **Until M3 the job file mixed both formats:** migrated parts were named, and the rest kept their facts there. None is left after M3.

- **M1: the case's slot types are in the job's data, not yet in a part.** The plan has the case as a part with `slots` in its `part.json`; until M3 it is `caseModels.<id>.slots` (Kieron's brief for M1 left the place to the build). Engineer decides: no.
- **M1: `tools/build_parts.sh` and `make models-check` stand in for `make models`.** The plan's `make models [PART=<id>]` is not built yet: `tools/build_parts.sh [--check] [PARTS_DIR]` writes or checks every part's `model.glb`, and `models_check.sh` runs the check. `tools/models/` holds `shared.py` only (the plan's `LIBRARY=` option and `make blend` come with M4). Engineer decides: no.
- **M1: `PartCatalogue` has no `power`, `price`, `slots` keys yet** (refused as unknown keys) and `pc_shop/shop/parts_paths` is not a setting yet: the parts folder is one constant, `ShopLoader.PartsRoot`. They come in M3 and M5 with the parts that need them. Engineer decides: no.
- **M2: a fan is found by its kind, and the case's slots stay in the job.** The power supply must hold a part of the kind `fan` in one of its slots; the code does not name `slot.fan`. The case's own slots (now including `slot.power_supply`) stay in `caseModels.<id>.slots` until M3, as in M1. Engineer decides: no.
- **M2: `Builder.turn` settles the faces' directions first** (a change to the shared drawing code, which M1's step 2 said should change no model): needed so that the fan's hub is cut like the old case's; every other `.glb`, the hard disk's included, is byte-identical. Engineer decides: no.
- **M2: the error for a repeated slot says "another part", not "another drive"**, because the one placing method serves the power supply and the drives alike. The fixture `drive_slot_repeated` is unchanged. Engineer decides: no.
- **M1: the hover name comes from the model's `label`, not from `part.json`'s `name`.** Both say the same; `MachineAssemblyTest` checks that they agree. Still so after M3 (the picker reads the model's label; `part.json`'s `name` is what the data holds and the test keeps them equal). Engineer decides: no.
- **M3: `fits` is optional for a case only.** The plan has `fits` optional; the catalogue requires it for every part except the kind `case`, which fits nowhere, so a forgotten `fits` is still an error. A slot taking a part that has none is refused ("fits no slot"). Engineer decides: no.
- **M3: the case's model was first checked only for the slots its data lists**, because the case has a mesh named `slot_covers` that looked like a slot point. Fixed on 17 Dec 2026 (Kieron: "yes, fix the slot check"): only a model's empties count as points, so every part, the case included, is checked both ways through `MachineAssembly.SlotProblem`. Engineer decides: no.
- **M3: `ScrewsTest.A_moved_point_in_a_fixture_model_moves_its_screw` moves the point after the scene starts,** as the case is no longer in `main.tscn` to be changed before it starts. The screw is the point's child, so it checks the same link. The fixtures `alt_shop` and `poor_shop` use the shipped graphics card part (price 45), so `DataFixtureTest` no longer compares a card price. Engineer decides: no.
- **M3: the temporary case exemption in `PartCatalogueTests` (kept for half A) is gone;** the `parts_paths` setting is still not added (M5). Engineer decides: no.

The test runs listed under Done when are approved (Kieron, 17 Dec 2026). `make fps`, the exports and the full `make check` are asked about each time.

- **`make play` added** (not in the plan): builds and opens the game for a playtest, with no faults in the job, or on any job file with `JOB=<file>`. Kieron, 17 Dec 2026, after playing M1: "for future tests we adjust the job to have no faults so i can just zip through it", and "maybe add a startup param for the job config file". Tooling only; nothing in `src/`. Tested by `tools/tests/play_test.sh`. Engineer decides: no.

- **The second fan on the back of the case is deleted** (issue #98, not in the plan). Kieron, 17 Dec 2026, after playing M2: "whilst you have the bonnet up please delete the extra fan on the back of the case (we have a bug for it)". It is the one other visible change against R9's "as before", with the "Motherboard" name. The failing test came first (`c1ee9dd`). Only the `behind` baseline frame was recorded again; the other three still match `main`'s. Moving the fan's sound to a future CPU fan, which #98 raises, is not part of this. Engineer decides: yes, under `## Plan changes` in the PR, which also says `Fixes #98`.

- **M4 also speeds up picking and `InsidePartsFramesTest`** (not in the plan): see M4's notes. Kieron, 17 Dec 2026: "yes add both of those steps". Engineer decides: no.

## Flaky tests

- **Godot sometimes aborts while shutting down, after every test has passed** (exit 134, SIGABRT), which fails `make test-game`. Seen once in three identical runs on 17 Dec 2026, after taking in 0021, and in none of the M3 runs (about ten Godot runs). It is older than this change: 0009 recorded it on CI (its spec, *Out of scope*). Not investigated here. Engineer decides: yes (its own bug, or leave it).

## Session log

- 17 Dec 2026: build plan written (draft), then reshaped with Kieron around a hard disk MVP; M1 approved.
- 17 Dec 2026: M1 built by a worker session (steps 1 to 5 and the documents, `5aaac80` to `a6c8832`, pushed to `build/0019-part-folders`). Run: `make lint`, `make validate`, `make test-tools` (28 cases), `make coverage` (Core 945, analyzers 77), `heavy make models-check`, `heavy tools/tests/models_check_test.sh`, `make test-game` filtered to MachineAssemblyTest, InsidePartsTest, HoverTest, PowerLightsTest, ModelsTest and FullLoopTest (69 passed, no orphans), `UnchangedLookFramesTest` (5 passed). M2 to M6 not started: waiting for Kieron to play M1.
- 17 Dec 2026: Kieron played M1: "done, it says 40mb". `make play` added for the next playtests.
- 17 Dec 2026: the five suites M1 left out (`DataFixtureTest`, `StockTest`, `TicketTest`, `CaptionsCoverageTest`, `AssetsTest`) run with Kieron's approval: 44 passed. M2 approved.
- 17 Dec 2026: M2 built by a worker session (`62fcf1a` models, `1f6004d` Core, `584db58` Game and documents, pushed to `build/0019-part-folders`). Run: the commands under M2's Notes. M3 to M6 not started: waiting for Kieron to play M2.
- 17 Dec 2026: Kieron played M2: "played it, all good". Issue #98 fixed. The suites M2 left out run with Kieron's approval: HandViewTest, PauseMenuTest, PowerTest, ToolHoverTest and LookTest, with HoverTest, ModelsTest and InsidePartsTest for the fix (115 passed); UnchangedLookFramesTest (5), InsidePartsFramesTest (6) and TexturesTest (7) passed one at a time. Run together at a load of 19, the three frame suites hit the 180 s session limit in `.runsettings.frames` and were cut off; alone they take 111 s in all.
- 17 Dec 2026: took in `main` with 0021 (#109, #111). `make lint`, `make coverage` (Core 1,000, analyzers 77), `make test-tools` (43), the 34 in-engine suites either change touched (293 passed, three times, one with the shutdown abort above) and `make test-job` (27.8 s, limit 90 s).
- 17 Dec 2026: M3 built by a worker session (`3450063`, `513267a`, `84c02de` and the documents, pushed to `build/0019-part-folders`). Run: the commands under M3's Notes. M4 to M6 not started: waiting for Kieron to play M3.
- 17 Dec 2026: the case's slots are checked both ways (`MachineAssembly.SlotProblem`, `The_cases_model_is_checked_against_its_slots_both_ways`). Run with Kieron's approval: `make lint`; MachineAssemblyTest, HoverTest and ModelsTest (43 passed); `make test-job` (28.8 s); the frame suites UnchangedLookFramesTest, TexturesTest, PointerScalingTest, OutlinesTest, ShadowsTest and HandViewFramesTest (28 passed). InsidePartsFramesTest took 169 s alone in that run, over the frame suites' 180 s session limit only in part: measured again side by side, M3 did not slow it. Alone it takes 1 m 28 s before M3 (743773b) and 1 m 29 s at 22bffbf, and 1 m 49 s each when both run at once; meshes, triangles and the cost of a pick are the same. It is CPU-bound (picking and llvmpipe), so other work on the laptop can double it. Options for more margin, none done: cache `PartPicker.Meshes()` instead of walking the tree on every pick (about 30% of a pick), or cache `Visible()` per view in the test.
