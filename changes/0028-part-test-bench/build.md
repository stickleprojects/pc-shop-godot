# Build: A test bench for single parts

- **Change:** `changes/0028-part-test-bench/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0028-part-test-bench`
- **Built against:** `origin/main` at `f0a5f1f` (2026-12-18)
- **Coverage:** `make coverage` in CI and before the PR (the core suite, 90% lines and 80% branches); each milestone runs only the filtered suites its Done-when names (Kieron, 15 Dec: no full suites by habit)
- **First demo:** after M1: the hard disk's report, a markdown file committed under `changes/0028-part-test-bench/reports/`
- **Locked tests:** none
- **Status:** PR open (#184, merged 20 Dec 2026)
- **Approved:** Kieron, 2026-12-18 16:47, on Telegram: "Approved"

## Questions before approval

None.

<!-- Settled by the PO, 18 Dec: one PR, opened after M5; M1 to M4 are pushed and tryable on the branch meanwhile. -->

## Milestones

### M1. The report, no pictures

- **Status:** done (code a1bc947, 2026-12-18)
- **Goal:** `tools/part_bench.sh base/hard-disk/hd40` writes a markdown report (size against slot, slots and plugs, power, start-up answers, 0027's marks) for the hard disk, and it is committed.
- **Plan steps:** 1
- **Acceptance criteria:** AC1 (exit codes; pictures later), AC2, AC5, AC6, AC7, AC8, AC9 (incl. no-rules and no-verdict tests), AC10, AC14 (exit code)
- **Demo:** the committed `report.md` for the hard disk
- **Done when:**
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PartReport`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PartBench`
  - `make lint`, `make validate`
- **Notes:** `dotnet test --filter PartReport|PartBench`: 38 passed (PartReportTests 18, wording 8, no-rules 7, tool 5); `make lint` and `make validate` pass; shellcheck clean. Not run (heavy, to go to a PO first): `make coverage` (core 90% lines / 80% branches), `make check-docs`. The pretend PC's card is a working one unless the part is the card (the first job's dead card would stop every report at Video). `reports/` is git-ignored, so `.gitignore` lets `changes/*/reports/` through. A part the first job does not hold is fitted into the first slot that takes it, looking in the case and then in the parts in it, replacing the occupant in a copy.

### M2. Pictures of the part alone

- **Status:** done (code b87057d, 2026-12-18)
- **Goal:** `PartBenchPicturesTest` and four angles of the part alone, linked from the report; PNG checks.
- **Plan steps:** 2
- **Acceptance criteria:** AC3 (alone half), AC4, AC12
- **Demo:** the hard disk's report with four pictures
- **Done when:**
  - the core picture-file tests, and `PartBenchPicturesTest` through `~/.local/bin/heavy` under xvfb (test list to a PO agent first)
  - `make lint`
- **Notes:** `dotnet test --filter PartReport|PartBench`: 42 passed (4 new in PartBenchPictureFilesTests); `PartBenchPicturesTest` under xvfb through `heavy`: 1 passed, and `tools/part_bench.sh base/hard-disk/hd40` end to end: the four PNGs (4 to 21 KB each) are byte for byte the same as the first run; AC4 is checked in `PartBenchPicturesTest` itself: each angle is rendered twice in the run and the two must not differ in a pixel (the frame suites compare exactly, `FrameHelpers.Differing`), passed under xvfb through `heavy`; `make lint`, `make validate`, `tools/tests/part_bench_script_test.sh` (xvfb-run, `.runsettings.frames`, which carries the Dummy audio driver) pass. The bench scene is `scenes/part_bench.tscn`; the part is read from its glb with `GltfDocument` (assets/parts, then the test library). Pictures are `alone_front/left/right/above.png`, linked under "The part alone". Not run: `make coverage`, `make test`, full `make frames`.

### M3. Other parts, PR template, docs

- **Status:** done (code 1c92a82, 2026-12-18)
- **Goal:** the command works for the second test part and the faulty graphics card; `.github/pull_request_template.md`; README and `CLAUDE.md` text (one line there).
- **Plan steps:** 3
- **Acceptance criteria:** AC11, AC13, AC15, AC17 (window described as later)
- **Demo:** reports for a second part
- **Done when:**
  - `make check-docs`
  - the core tests for AC11
- **Notes:** `dotnet test --filter PartReport|PartBench`: 60 passed (3 new in PartBenchOtherPartsTests, 14 new cases in PartBenchDocumentedTests); `make check-docs` through `heavy` and `make lint` pass. The command was not changed: the second part is `test/hard-disk/hd-120` (test library given as a second `--parts` folder), the faulty card `base/graphics-card/vga16` (its Video line says the checks stop there, answered by the part). `PartPowerTests.Nothing_in_src_reads_the_figures...` failed since M1 (PartReport.cs, PartReportText.cs read the power figures): both added to its holders list. NAME `.github/pull_request_template.md` IN THE PR BODY. `.github/pull_request_template.md` is not a workflow; name it in the PR body. `part_bench.sh` gets Dummy audio the way `part_pictures.sh` does (`.runsettings.frames`).

### M4. The window

- **Status:** done (code 567998e, 2026-12-18)
- **Goal:** `make bench PART=<id>`: turn the part by mouse, step through the start-up checks, nothing else.
- **Plan steps:** 4
- **Acceptance criteria:** AC16, AC17 (how to open it)
- **Demo:** a window (needs Kieron's OK before any live window; tests are headless)
- **Done when:**
  - `make test-game FILTER=PartBench` through `heavy`
- **Notes:** `dotnet test --filter PartReport|PartBench`: 70 passed (7 new in PartBenchWindowCoreTests, 3 new README cases); `make test-game FILTER=PartBench` through `heavy`: 4 passed (3 new in PartBenchWindowTest, plus the M2 picture test, which the filter also matches); `make lint` and `tools/tests/bench_test.sh` (fake Godot, no window) pass. Core: `PartTurn` (yaw wraps, pitch limited to 80 degrees), `StageStepper`, and `PartReportText.StageLine` (the report and the window share it). Window: `scenes/part_bench_window.tscn` instances the M2 bench scene; the part comes after `--part`. `make bench PART=<id>` runs `tools/bench.sh` (CPU lock, quiet marker, like `make play`); not in `check`. Stepping is by keys (Right/Space, Left); turning is a left drag. No live window was opened. Not run: `make coverage`, `make test`, frames.

### M5. Pictures in place (after 0030's build PR has merged)

- **Status:** done (code 8eec9b4, 2026-12-18)
- **Goal:** call 0030's `tools/part_pictures.sh` unchanged, link at least four in-place angles, re-commit the hard disk's report.
- **Plan steps:** 5
- **Acceptance criteria:** AC3 (in place half and unchanged picture script), AC4, AC12
- **Demo:** the hard disk's report with in-place pictures
- **Done when:**
  - `git diff <0030 merge> -- tools/part_pictures.sh` is empty
  - the picture tests on the in-place pictures, then `make local-check`, the verifier and the PR
- **Notes:** `tools/part_pictures.sh` and `PartPicturesTest` are never edited here. The one PR of this build opens after this milestone.
  - Result: `dotnet test --filter PartReport|PartBench`: 85 passed (new: `PartBenchInPlaceTests` 9 cases incl. node mapping, 8 parts of the views file each map to one part of the first job, and the unchanged-script diff; 1 new in `PartBenchPictureFilesTests`, 4 new README/CLAUDE.md cases); `part_bench_script_test.sh`, `part_pictures_guard_test.sh`, `make lint` pass; `git diff 3bc5aaf -- tools/part_pictures.sh tests/Game/Frames/PartPicturesTest.cs tools/part_views.json` is empty (3bc5aaf is the merge of 0030's PR #183). `tools/part_bench.sh base/hard-disk/hd40` run twice through `heavy` (the second into a scratch folder): all eight PNGs and `report.md` are byte for byte the same (AC4: the frame suites accept 0 differing pixels, and equal bytes imply it); `PartBenchInPlaceTests` reads the second run when `PART_BENCH_SECOND_RUN` names its folder (otherwise that one case returns at once). In-place pictures are 20 to 33 KB, 640x480, in `reports/base-hard-disk-hd40/in_place/` with `mapping.txt`.
  - The node name `tools/part_pictures.sh` takes (`hard_disk`) is found by `InPlacePictures.NodeName`: the one key of `tools/part_views.json` that is a node of the part's own model, for a part the first job holds; `PartBench --views FILE --node-only` prints it for `part_bench.sh`. A part the job does not hold, or with no views (the graphics card), gets a line in the report and exit 0. The unchanged-script test compares the three files' git blob ids (`git hash-object`) with those held from commit 3bc5aaf, so it needs no git history (it also runs in a shallow CI clone).

## Deviations from the plan

- **The window's look and turning were rebuilt after Kieron's playtests (18 and 19 Dec 2026), beyond R14's wording.** Kieron, 18 Dec, after `make bench PART=base/hard-disk/hd40`: "the graphics are awful; the font is awful ... they didnt check whether it was set up the same as the game"; "its limited rotation along the xasis ... it doesnt do the full rotation or zoom". Kieron, 19 Dec, on the real GPU: "there is black background on the bench now (ie no background) and significant artefacts, are you sure this is the same as the game would have?"; he chose "Patch the look-alike" (relayed by the PO session). So: the window reuses `HandHold` for turn, zoom, roll and reset (`PartTurn` deleted); the game's environment moved to the shared `scenes/look_environment.tres` (same values, used by `main.tscn` and the bench scene); the bench scene has the outline pass and the game's label font; `HandView.StartTurnOf`, `NearShare` and `FarMultiple` are public so the window holds a part at the close view's own angle and depth range; a tan backdrop. Tests: `PartBenchWindowTest` (turn, zoom, roll, reset, start pose against the game's `HandView`), `PartBenchLookTest` (look pictures, bench against the game's close view; runs only with `PART_BENCH_ID`). The game's behaviour is unchanged.
- **The bench's code is no longer in the game (20 Dec 2026).** Kieron, 19 Dec (as relayed by the PO session): the released game holds only what it needs. `PartReport`, `PartReportText`, `PartReportFit`, `InPlacePictures`, `InPlaceSection` and `StageStepper` moved from `src/Core` to `tools/PartBench` (the core gives the tool its internals). The window script and its two scenes stay in place and are left out of export builds (`PcShop.csproj` conditions, `export_presets.cfg` `exclude_filter`). Placement agreed with the 0031 session (Kieron, 20 Dec: "liaise with 0031"). The coverage floor now counts `PartBenchTool` too, less `Program.cs`.
- **The power tests were changed on Kieron's review comments of 19 Dec:** typed reading of `typical_power.json`, the shipped machine's total draw instead of per-part rail lists, the source test removed, and (Kieron, 20 Dec, as relayed by the PO session: "if we dont need it, dont write it") the `Figures` helper and the test that only checked its own data removed (loading refuses a blank source; `PartPowerParseTests`).
- **The close view and the bench window share their mouse and key handling (20 Dec 2026).** Kieron: "the bench ... should not copy business logic or code". It is `HeldControls`, used by `HandView` and `PartBenchWindow`; the game behaves as before.
- **Picture and view names are unique sets (20 Dec 2026).** Kieron: "change the data storage to force unique values, and the input args ... to care - so store keys as sets not lists" and "we dont generate the same picture 99 times, we generate it once and its based on a unique request". `UniqueNames` refuses a repeated name; the report lists pictures in name order.
- **A card is made from its part in one place (20 Dec 2026).** The session's own choice; no person asked for this code change. It follows ADR 0004 (accepted direction: no new check on a kind of part outside where it is created), after a PO session pointed to that ADR, because the report classes moved by this PR checked the part's kind id. `CardKinds.CardFrom` is used by `ShopData` and `PartReport`; the game behaves as before. Core tests with coverage passed.

## Flaky tests

None.

## Session log

- 2026-12-18: build plan drafted.
- 2026-12-18: M1 built: core report, command, script, hard disk report.
- 2026-12-18: M2 built: bench scene, four-angle picture test, pictures linked in the report.
- 2026-12-18: M3 built: PR template, tests for the second part and the faulty card, README section and CLAUDE.md line.
- 2026-12-18: M4 built: bench window, `make bench`, tests, README and CLAUDE.md.
- 2026-12-18: M5 built: in-place pictures through 0030's script, report section, tests.
- 2026-12-20: bench code moved out of the game; PartPower review comments answered.
