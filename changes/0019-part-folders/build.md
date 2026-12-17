# Build: A folder for each part

- **Change:** `changes/0019-part-folders/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0019-part-folders`
- **Built against:** `origin/main` at `d6ef50f` (17 Dec 2026)
- **Coverage:** `make coverage`; Core (`tests/Core`) and the analyzer suite, 90% lines and 80% branches each. `src/Game` has no line coverage (approved descope of change 0001). This repo has no `make local-check`: each milestone's check is `make lint`, `make validate` and the suites named below. Heavy runs go through `~/.local/bin/heavy`.
- **First demo:** after M1: the first job plays from start to finish with the hard disk loaded from its own folder, and everything else as it is today.
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 17 Dec 2026, for M1: "focus on doing 1 first for mvp so the game works with the as-is and that one model". M2 to M6 are an outline, to be agreed with Kieron after M1.

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

Parts move into folders a few at a time, and **the game plays from start to finish after every milestone**. Until a part's turn comes, it stays as it is: drawn by `tools/make_models_blend.py`, with its facts in the job's file. Stop after M1 and let Kieron try it before any more parts move.

### M1. MVP: the hard disk in its own folder

- **Status:** todo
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

### M2. The power supply and its fan

- **Status:** todo
- **Goal:** both are parts in their own folders, with the fan in the power supply's slot.
- **Plan steps:** their share of 2 to 6
- **Acceptance criteria:** AC2, AC3, AC5, AC8, AC9, AC10 (partial: these two)
- **Demo:** the first job plays as before, fan sound included.
- **Done when:** as M1, with the fan's sound suite
- **Notes:**

### M3. The motherboard, graphics card and case

- **Status:** todo
- **Goal:** every part has its folder, and the job is a tree of named parts with no part facts. Old job data is refused by name.
- **Plan steps:** the rest of 3 to 6
- **Acceptance criteria:** AC1, AC3, AC4, AC5, AC7, AC8, AC9, AC10, AC14, AC16, AC17, AC18, AC20
- **Demo:** the first job plays as before, and the bare board shows "Motherboard" on hover.
- **Done when:** as M1, with the card and hover suites
- **Notes:** The largest milestone, and the one most affected by 0021's test job.

### M4. The props, and `models.blend` leaves git

- **Status:** todo
- **Goal:** the bench, monitor, parts box, power cable and screw get folders too, and the old script and `.blend` go.
- **Plan steps:** the rest of 2
- **Acceptance criteria:** AC11, AC12, AC13
- **Demo:** `make blend`, then open `build/models.blend` to see every model.
- **Done when:** `make lint`, `make validate`, `make test-tools`, `heavy make blend`, `heavy make models-check`, the filtered model suites and `UnchangedLookFramesTest`
- **Notes:**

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
- **Until M3 the job file mixes both formats:** migrated parts are named, and the rest keep their facts there. It follows from the line above, and none of it is left after M3. Engineer decides: no.

The test runs listed under Done when are approved (Kieron, 17 Dec 2026). `make fps`, the exports and the full `make check` are asked about each time.

## Flaky tests

None.

## Session log

- 17 Dec 2026: build plan written (draft), then reshaped with Kieron around a hard disk MVP; M1 approved.
