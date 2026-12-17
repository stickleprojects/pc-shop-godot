# Build: Make the in-engine tests fast again

- **Change:** `changes/0021-test-speed/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0021-test-speed`
- **Built against:** `origin/main` at `345eba3` (17 Dec 2026)
- **Coverage:** `make coverage`, run by `make test`; Core (`tests/Core`) 90% lines, 80% branches, and no lower than its figures on `origin/main` (AC3); analyzer suite unchanged. `src/Game` has no line coverage (approved descope of change 0001). This repo has no `make local-check`: each milestone's check is `make lint`, `make validate`, the tools tests and the filtered suites named below. Per CLAUDE.md (*Running tests*) and plan.md, Kieron approves each test run first, and all heavy runs go through `~/.local/bin/heavy`.
- **First demo:** none: backend only. The change is test speed; the visible result is the banner and timing lines in `make check` (after M1) and the shorter `make test` (after M4).
- **Locked tests:** none
- **Status:** PR open (#109, merged 17 Dec 2026)
- **Approved:** Kieron, 17 Dec 2026 ("approved")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

One milestone per plan milestone (plan.md, Steps). Subagent tiers per plan.md: `sonnet` for milestone builds and mechanical test edits, `haiku` for reading TRX or CI logs, `opus` only for a flaky-test hunt. Commits are small, one logical step each (memory: small logical commits).

### M1. Measure and fence (tools, no test changes)

- **Status:** done (see sha in session log, 17 Dec 2026, 333 tests baseline pass, 15 tools cases + 3 new tools suites pass; core coverage not run, not in scope)
- **Goal:** `tools/test_times.py`, `tests/time_limits.json` with `tools/time_limits.py`, `tools/group.sh` banners, the FirstJob group and `make test-job`, and the baseline per-test list.
- **Plan steps:** M1 (all)
- **Acceptance criteria:** AC4, AC11 (partial: tool and fabricated TRX), AC16, AC20 (partial: file, reader, check)
- **Demo:** nothing, backend only (`make check` prints a banner and a time per group)
- **Done when:**
  - `make lint`, `make validate`
  - `make test-tools` (includes `test_times_test.sh`, `time_limits_test.sh`, the group wrapper test)
  - `make test-job` passes, and exits non-zero with the limit lowered, showing time and limit
  - one baseline `make test-game` through `heavy`, its per-test list and machine recorded in build.md notes
  - `git diff --stat origin/main -- .github/workflows` empty
- **Notes:** Baseline (laptop i7-8565U, 8 threads, 15 GB, through heavy): `make test-game` 333 tests pass, total 436.5 s (dotnet: 7 m 17 s); the 43 slowest tests are 59% of it. Slowest: PowerLightsTest hard disk LED (13.2 s), InsidePartsTest card swap (11.4 s), CoverTest screws back (9.5 s), then HandBackTest (about 10 tests of 7 to 8 s). Full per-test list: `baseline-times.md`. `make test-job`: first job 25.9 s on the laptop, limit set to 90 s; with a lowered limit file (`make test-job LIMITS=<file>`) it exits non-zero: "total 25.9 s is over the limit 10 s (make_test_job ...)". `FullLoopTest` moved to `tests/Game/FirstJob/` (namespace `PcShop.Tests.FirstJob`). `make_test` first limit is 600 s (CI measured 458 s before); `engine_speed` is added in M5. `make check` and `make test` now run through `tools/group.sh` banners. test_times.py sums the tests' own durations (CI's 7 min 38 s is dotnet's wall time, a little more).

### M2. Clock trial

- **Status:** done (see session log, 17 Dec 2026, ClockTest 2 + 11 kept-at-1x tests pass; clock guard in tools tests)
- **Goal:** `SceneRunners.Load` takes a clock factor (default 1), `TestClock.Fast` and `TestClock.AssertNormal()`, the default-clock test, and `trial.md` with times saved and the tests kept at 1x.
- **Plan steps:** M2
- **Acceptance criteria:** AC7, AC8, AC17 (partial: default clock)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`
  - filtered slow suites at several factors through `heavy` (numbers in `trial.md`); the duration tests pass
  - the guard that every "kept at 1x" test calls `TestClock.AssertNormal()`
- **Notes:** Trial in `trial.md`: 4x chosen (set A 175 s to 77 s, set B 222 s to 89 s); clock alone gives about 180 s on the laptop, so M3 and M4 must cut about 40% more; not a stop. Real-`Stopwatch` waits do not speed up (PowerLights stays 25 s): scale them in M4. If the numbers show 2 min cannot be reached without dropping checks: stop and tell Kieron.

### M3. Fixed test job and start-state helpers

- **Status:** done (c570b7f, 17 Dec 2026, 26 filtered in-engine tests + test-job 1 pass, core 883 tests; coverage Core 99.78% lines / 97.96% branches, Analyzers 98.92% / 93.02%)
- **Goal:** `tests/Game/Fixtures/test_job.json`, `ShopDataPath`, FirstJob keeping the real job, `StartAt.*` helpers, `start-states.md`, and the guards.
- **Plan steps:** M3
- **Acceptance criteria:** AC6, AC18
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make test-tools` (the first_job.json guard and `start_states_test.sh`)
  - filtered suites for the changed tests; `make test-job` still plays the real first job
  - `make coverage` (shipped-file tests moved to core)
- **Notes:** A test that fits neither core nor FirstJob: stop and ask Kieron. None did. `test_job.json` is a copy of the shipped first job today; `SceneRunners.Load` points `pc_shop/shop/data_path` at it when no test has named a file (`ShopDataPath.EnsureTestJob`), `ShopDataPath.Shipped()` became `TestJob()`, and `FullLoopTest` names `ShopLoader.DefaultDataPath` itself and asserts it. Moved to core: the four `CaptionsCoverageTest` checks (now `tests/Core/CaptionsCoverageTests.cs`, same method names) for M4's `coverage-table.md`; `DataFixtureTest` stays in engine (it compares fixtures with the test job, not the shipped file). `StartAt.CoverOff`, `CardSwapped`, `PoweredOn` and `StartAtTest`; `start-states.md` lists the suites that still play there (13, all today's users; M4 shortens it, the guard only lets it shrink). Guards: `tools/tests/test_job_guard_test.sh` (AC18) and `start_states_test.sh` (AC6), each with a self-test in `run.sh`. Not done here: no existing suite was switched to `StartAt` (that is M4); "make test-game passes with steps added to first_job.json" (AC18) was not run, only the guard and `make test-job` on the real job. A mouse card swap takes about 10 s; `StartAt.CardSwapped` 0.7 s.

### M4. Speed the slow tests

- **Status:** done (see session log, 17 Dec 2026; 321 in-engine tests pass, 883 core, 77 analyzer; coverage Core 99.78% lines / 97.96% branches, Analyzers 98.92% / 93.02%)
- **Goal:** the slowest tests start at their state, run at the M2 factor where allowed, near-duplicates merged, #86 repeats removed; `coverage-table.md` and `repeats.md` with their scripts.
- **Plan steps:** M4
- **Acceptance criteria:** AC2, AC5, AC9, AC1 (laptop figure), AC3
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make test-tools` (`coverage_table_test.sh`, `repeats_test.sh`)
  - `make coverage`
  - filtered suites per touched group; the four mouse tests at normal speed
  - `make test-game` through `heavy`, laptop after-time recorded with `tools/test_times.py`
  - `git diff origin/main -- src/Game assets` limited to test seams
- **Notes:** Laptop `make test-game`: 436.5 s of tests (444 s wall) before, 113.6 s (120.9 s wall, dotnet 1 m 54 s) after, on 321 tests (15 repeats of #86 removed, listed in `repeats.md` and `coverage-table.md`, with `tools/coverage_table.py` and its two guards). Steps and numbers in `trial.md` (*Changed in M4*). What moved the time: the clock at 8x (`TestClock.Fast`), `StartAt.*` helpers in place of mouse set-ups (new: `BracketScrewOut`, `DeadCardBinned`, `DeadCardInBox`, `SlotCardToBox`, `BoughtCardFitted`, `FitBought`, `BracketScrewIn`), `Wait.ForGameSeconds` for waits by game time, the disk LED tests off the 1x list, the repeats removed. The AC18 check (`make test-game` with a longer shipped first job) was run: it passed apart from one flaky disk LED test, which then moved to `TestClock.Sampled` (4x) and passed 3 times in a row on its own. `git diff origin/main -- src/Game assets .github` is empty. **Open for M5:** the laptop run is just under 2 min; CI is usually a little slower, so M5's CI number may be over; if so the report is that, with numbers. Suites still playing to a state with the mouse: `CardFitTest`, `CardRemovalTest`, `FanSoundTest`, `HandBackTest` (R10), `HandViewTest` (the drag cases), `InsidePartsTest`, `PartsBoxTest`, `PanelsFramesTest` (`start-states.md`). Issue #86 step 3 (break each Core rule on purpose) was done afterwards, 17 Dec 2026: every row's Core test fails on its mutation; one weak counterpart was strengthened. Table in `repeats.md` (*Mutation run*).

### M5. Engine speed test, limits, docs, PR

- **Status:** done, ready for verify (17 Dec 2026; make check exit 0, 321 in-engine tests, 5 of 5 repeat runs pass; CI figures and re-runs wait for Kieron)
- **Goal:** `EngineSpeedTests` with a deliberate-delay failing case, set limits (>= 1.5x measured), the CLAUDE.md, review-rules and README changes, `readme_times_test.sh`, then verify and open the PR (closes #86).
- **Plan steps:** M5
- **Acceptance criteria:** AC10, AC12, AC13, AC19, AC20, plus AC14 and AC15 at the end
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make coverage`, `make test-tools`
  - one full `make check` through `heavy`, then the 5x in-engine repeat (Kieron approves each)
  - `make frames` unchanged references; the sdlc-verifier; the PR (merge commit, milestone and `Closes #86` set)
  - CI numbers (before, after) and the two re-runs of the final push asked of Kieron (only he runs workflows); run URLs in `trial.md`
- **Notes:** AC1, AC12, AC13 and AC15's CI parts need the PR's CI logs; the README figures are filled from them before the PR is marked ready.

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 17 Dec 2026: build plan written (draft).
- 17 Dec 2026: build plan approved by Kieron.
- 17 Dec 2026: M1 built (tools, limits file, groups, test-job, baseline).
- 17 Dec 2026: M2 built (clock factor, TestClock, ClockTest, kept-at-1x list and guard, trial.md).
- 17 Dec 2026: M3 built (fixed test job, StartAt helpers, start-states list, guards).
- 17 Dec 2026: M4 built (clock 8x, StartAt in the slow suites, repeats removed, coverage and repeats tables).
- 17 Dec 2026: M5 built (EngineSpeedTests, limits, limit-literal guard, docs, README table with readme_times_test.sh, roadmap row and change.toml done); make check and the 5x repeat pass on the laptop.
