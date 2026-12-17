# Build: A folder for each part

- **Change:** `changes/0019-part-folders/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0019-part-folders`
- **Built against:** `origin/main` at `d6ef50f` (17 Dec 2026)
- **Coverage:** `make coverage`; Core (`tests/Core`) and the analyzer suite, 90% lines and 80% branches each. `src/Game` has no line coverage (approved descope of change 0001). This repo has no `make local-check`: each milestone's check is `make lint`, `make validate` and the suites named below. Heavy runs go through `~/.local/bin/heavy`.
- **First demo:** after M1: `make blend` writes `build/models.blend`, which opens in Blender with every model in it. In the game, the first visible change is after M5: the bare board shows "Motherboard" on hover.
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **When does the code start?** plan.md says this build waits until 0021-test-speed has merged. On 17 Dec 2026 Kieron chose "Build 0019 now" while 0021 is being built in another session (its M1 of 5 is done). Both changes edit the in-engine tests, the job data and the `Makefile`.
   - **A (recommended): build M1 to M3 now, and start M4 only once 0021 has merged** and main is merged into this branch. M1 to M3 mostly add or move files. They share only small edits with 0021: the `Makefile`, `tools/tests/run.sh` and the model paths in a few tests. M4 and M5 rewrite the job data and in-engine tests that 0021 is also rewriting.
   - **B: build all six now.** Whichever change merges second then has to redo part of its work: 0021 adds a copy of the first job in the old format, which M4 does away with.
   - **C: wait for 0021,** as the plan says. No overlap, but nothing starts yet.

   A or B changes the plan's "Before step 1" line and its Risks entry. The change would be recorded under Deviations, made in plan.md on this branch, and listed under `## Plan changes` in the PR for approval there.
2. **Does approving this file also approve the filtered test runs listed under each Done when?** Recommended: yes. Each list holds only suites that can catch something in that milestone. `make fps`, the exports and the full `make check` in M6 would still be asked about each time. The alternative is to ask before every run.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

The plan groups its steps into four milestones. Here they are six, because steps 1 to 3 and steps 4 and 5 are each more than one session's work. The order is the plan's.

**The game doesn't run properly from M2 until the end of M5:** once the case model is split, nothing puts the machine back together until `MachineAssembly` exists (plan.md, Steps). Every commit still builds. In-engine and frame runs marked *(once)* are therefore run when their milestone finishes, and not again by later sessions until M5, which runs them all.

### M1. Baseline frames, and the Python split by part

- **Status:** todo
- **Goal:** today's look is saved as four comparison frames, and every model is built from its own folder's `build.py`, with no model changed.
- **Plan steps:** 1, 2
- **Acceptance criteria:** AC11, AC12 (both partial: the new part models come in M2), AC15 (partial: baseline and test)
- **Demo:** `make blend`, then open `build/models.blend` in Blender to see every model. The game looks the same.
- **Done when:**
  - `make lint`, `make validate`, `make test-tools` (includes `part_folders_test.sh`)
  - `heavy make blend` and `heavy make models-check`
  - every moved `.glb` is byte-identical to the one on `main`
  - *(once)* `UnchangedLookFramesTest`, which also fails with one part hidden
  - *(once)* `make test-game` filtered to `AssetsTest`, `ModelsTest`, `ScrewsTest` and `HandViewTest`, whose model paths change
- **Notes:** Take the frames from `main` before anything moves, and keep a copy of today's `.glb` files outside the repo for M2's check too.

### M2. The case model split into parts

- **Status:** todo
- **Goal:** the motherboard, power supply, fan and hard disk are models of their own, and the case, power supply and motherboard have their slot points.
- **Plan steps:** 3
- **Acceptance criteria:** AC11, AC12; AC5, AC8 (both partial: the models only)
- **Demo:** `build/models.blend` shows the four parts as separate models. The game itself is incomplete until M5.
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`
  - `heavy make blend` and `heavy make models-check`
  - the throwaway script shows the assembled triangles match the old case in place and material, to 0.01 mm (its output goes in Notes)
- **Notes:** A slot's up axis points the way the fitted part comes out (plan.md, *Which way a slot faces*).

### M3. Core: parts, slots and their checks

- **Status:** todo
- **Goal:** Core reads a part's data file, checks its facts and slots, and decides which part fits which slot.
- **Plan steps:** 4
- **Acceptance criteria:** AC1, AC7, AC9, AC16, AC17, AC20; AC2 (partial: the power figures come in M6)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make coverage`
  - these pass within it: `PartCatalogueTests`, `SlotFitTests`, `SlotPointsTests` (slot direction included), `PartFoldersTests`, and `LibraryChecks` failing on a broken library
- **Notes:** This milestone writes the six `part.json` files, without power figures. `data/first_job.json` still holds its own facts until M4.

### M4. Core: the job names its parts

- **Status:** todo
- **Goal:** a job is a tree of named parts in slots, and the first job's file holds no part facts.
- **Plan steps:** 5
- **Acceptance criteria:** AC3, AC4, AC18
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make coverage`
  - these pass within it: `FirstJobPartsTests`, `ShopDataTests`, and the valid and invalid fixtures, each old-format key included
- **Notes:** Start by merging `origin/main`. If 0021 has merged, convert its `tests/Game/Fixtures/test_job.json` too, and keep its guard that only the FirstJob tests read the real job.

### M5. Game: the machine put together through its slots

- **Status:** todo
- **Goal:** one method places every part, the game plays as before, and a machine with four different parts needs no code change.
- **Plan steps:** 6, 7
- **Acceptance criteria:** AC5, AC6, AC8, AC10, AC14; AC15 (partial: frames, not frame rate)
- **Demo:** the first job plays from start to finish as before, and the bare board shows "Motherboard" on hover.
- **Done when:**
  - `make lint`, `make validate`, `make coverage`
  - `make test-game` filtered to `MachineAssemblyTest`, `PartSwapTest` (the reload case included), `CardFitTest`, `FullLoopTest`, `HoverTest`, `InsidePartsTest`, `FanSoundTest`, `PowerLightsTest`, `AssetsTest`, `ModelsTest`, `ScrewsTest` and `HandViewTest`
  - `UnchangedLookFramesTest`
  - `heavy make models-check` on both libraries, and `models_check_test.sh`
  - the commit that adds the test library's parts changes nothing in `src/`
- **Notes:** If this runs out of room, stop after step 6 and leave the milestone in progress. If 0021 has merged, `FullLoopTest` runs through `make test-job`.

### M6. Power figures, export, documents and the PR

- **Status:** todo
- **Goal:** every power figure has a source, the exported game holds the parts, the documents are current, and the PR is open.
- **Plan steps:** 8, 9
- **Acceptance criteria:** AC2, AC13, AC15, AC19, AC21, and all the rest checked again at the end
- **Demo:** the exported Linux game starts and loads the first job.
- **Done when:**
  - `make lint`, `make validate`, `make coverage` (includes `PartPowerTests` and `DocumentedPartsTests`), `make test-tools` (includes `release_files_test.py` and the two-branch merge test)
  - with Kieron's go-ahead each time: both exports with `check_zip.sh`, `smoke.sh` on the Linux one; `make fps` at 60 fps or better; one full `make check` through `heavy`
  - the `sdlc-verifier` subagent, then the PR (milestone M3, merge commit)
- **Notes:** If no source turns up for a power figure, stop and ask Kieron; never invent one.

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 17 Dec 2026: build plan written (draft).
