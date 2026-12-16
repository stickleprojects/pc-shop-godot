# Plan: Make the in-engine tests fast again

Spec: ./spec.md

## Approach

`make test` takes ~7 min 38 s in CI (ADR 0001 revisit trigger: 2 min). A few real-time tests (screw holds, cover trips, card swaps) take most of it. Spec: changes/0021-test-speed/spec.md (R1-R15, AC1-AC20). No per-test timings exist yet (the CI log has none), so the plan measures first and picks the tests to change from data.

The work goes in five milestones, measuring first, because no per-test timings exist yet. The slowest tests are chosen from data, not guessed. The clock trial uses GdUnit4's own `ISceneRunner.SetTimeFactor` (already a dependency), not a hand-built clock.

## Steps

**M1: measure and fence (tools, no test changes)**
- `tools/test_times.py <trx> <limit-key>`: reads a GdUnit TRX, prints total and the 15 slowest tests, exits non-zero over the limit (shows time and limit). Same style as `tools/orphan_check.py`; tested in `tools/tests/test_times_test.sh` (AC11 with a fabricated TRX), wired into `tools/tests/run.sh`.
- `tests/time_limits.json`: per limit (`make_test`, `make_test_job`, `engine_speed`) a list of entries `{date, limit_seconds, measured_seconds, reason}`; last is in force. `tools/time_limits.py` reads it (the one reader for Python; the core speed test reads it by path) and `check` fails an entry without reason or measurement (AC20; tested in tools/tests).
- Groups: move `FullLoopTest` to namespace `PcShop.Tests.FirstJob`. `make test-game` filter excludes Frames and FirstJob and runs `test_times.py` after `orphan_check.py`; new `make test-job` runs only FirstJob and checks `make_test_job`. `make check` gains `test-job` (AC4). `make test` stays `coverage test-game` (the engine speed test is in coverage).
- Visible groups (Kieron, 17 Dec 2026): `make check` and `make test` print a banner line before each group (`== group 1: engine ==`, `group 2/3: Godot, and Godot with the engine`, `group 4: the first job`, plus lint, frames, audio) and a line after it with its time, so the log shows which group is running and what each cost. Done in the Makefile with a small `tools/group.sh <name> <command...>` wrapper (shellcheck-clean, tested in `tools/tests`). No workflow file changes: CI already runs `make check`, and the banners show in its log; splitting CI into steps per group would need a workflow change, which only Kieron makes (left as a suggestion).
- Baseline: run `make test-game` once through `heavy` to get the per-test list that M4 works from (laptop, with the machine named). The recorded before/after pair (R9) is measured the same way on both sides: the same command, `make test`'s in-engine step, read from the CI log. The before number is a CI run on `main` before this change (the 16 Dec run, 7 min 38 s, its run URL recorded); the after number is the PR's CI log. A laptop pair is also recorded, both numbers taken with `tools/test_times.py` on the same machine (before from this baseline, after from the last M4 run). First limit entries are set generously from it.

**M2: clock trial (R6, AC7, AC8, AC17)**
- Trial in `SceneRunners.Load`, which takes a clock factor that **defaults to 1**: only suites that name a larger factor in a shared constant (`TestClock.Fast`, in `tests/Game/Support/`) get `runner.SetTimeFactor(n)` (Engine.TimeScale). A test that measures a real duration never names it, and asserts `Engine.TimeScale == 1` at its start through the helper `TestClock.AssertNormal()`. Try the slowest suites at several factors, check for flakiness, record time saved and the list of tests kept at 1x (those measuring real durations: screw hold, drop, cover trip timing) in `changes/0021-test-speed/trial.md`.
- A test checks the default: a fresh game scene has `Engine.TimeScale == 1`.
- Stop and tell Kieron if the numbers show 2 min cannot be reached without dropping checks.

**M3: fixed test job and start-state helpers (R5, R13, AC6, AC18)**
- `tests/Game/Fixtures/test_job.json`: a small fixed copy of the first job. `SceneRunners.Load` points `pc_shop/shop/data_path` at it unless a test sets another (`ShopDataPath`); `ShopDataPath.Shipped()` reads the test job. **The FirstJob test is the one exception:** it sets `ShopDataPath` to `ShopLoader.DefaultDataPath` explicitly and plays the real first job, and it asserts at its start that `ShopLoader.DataPath` is `data/first_job.json` (so `make test-job` fails if it ran on the fixture). Tests that check the shipped file's content (`DataFixtureTest`) move to core. Any such test that cannot move stays in engine, in the FirstJob group (which may read the real file); the list in `coverage-table.md` names each, and if one fits neither place the build stops and asks Kieron, so no check is lost (R2).
- A guard in `tools/tests` fails if any `tests/Game` file outside `FirstJob` and Frames names `first_job.json` or `ShopLoader.DefaultDataPath` (AC18); the test-game run also asserts the path in force.
- New helpers in `tests/Game/Support/` (e.g. `StartAt.CoverOff`, `StartAt.CardSwapped`, `StartAt.PoweredOn`) that set the core state, then let the views catch up, replacing "play there" code in suites that don't check the way there. List in `changes/0021-test-speed/start-states.md` (AC6).

**M4: speed the slow tests (R1, R2, R4, R7, AC2, AC5, AC9)**
- From the baseline, go down the slowest tests (the intent says 43 of 290 take 68%): start them at their state with the M3 helpers, run non-duration ones at the M2 factor, merge near-duplicates.
- Issue #86: for each repeat it names, delete the in-engine assertion where a core test asserts the same, or add the missing core test first. Table in `changes/0021-test-speed/repeats.md` (AC9).
- `changes/0021-test-speed/coverage-table.md` (AC2): every removed/merged/moved test, the test now covering it; a script `tools/tests/coverage_table_test.sh` compares the in-engine test names on `main` with the names now in `tests/Game` (not Frames) and fails for any name that is gone and not listed in the table, and for any listed covering test that does not exist.
- Keep four mouse-driven tests (screw, cover, card, power switch) at normal speed as the AC5 set; the full loop stays in FirstJob.
- `src/Game` untouched unless a test seam is needed (AC14).

**M5: engine speed test, limits, docs (R8, R9, R14, R15, AC10-AC13, AC19)**
- `tests/Core/EngineSpeedTests.cs`: loads the test job, plays it to the end N times via the core API (reuse what `JobTests`/`MachineTests` drive), asserts under `engine_speed` from the limits file; a second test proves it fails with a deliberate delay (injected via a parameter).
- Set limits (>=1.5x measured in CI), add entries with reasons.
- Docs: `CLAUDE.md` and `docs/review-rules.md` (in-engine tests do not repeat core rules, R7); README testing section: before/after time, command, machine (AC13); ADR 0001 wording only if needed.
- Close #86 in the PR description.

## Subagent models (Kieron, 17 Dec 2026)
Every Agent call in the build sets `model` explicitly: `haiku` for searches, reading TRX or CI logs and watching the PR; `sonnet` for the milestone builds from this plan, mechanical test edits and lint/test fixes; `opus` only for hard debugging (a flaky test) or a review needing judgement. The tier goes in each worker brief.

## Verification

- **Definition of done:** Any code, Command or CLI, Data or schema

|---|---|
| AC1, AC12 | CI log of the PR: `make test` <= 120 s; limit >= 1.5x |
| AC2 | `changes/0021-test-speed/coverage-table.md` + `tools/tests/coverage_table_test.sh` (fails for a test gone from `tests/Game` since `main` that the table does not list, and for a named covering test that does not exist); `make test` green |
| AC3 | `make coverage` (90% lines / 80% branches) |
| AC4 | `make test-job`; with limit lowered it exits non-zero showing time and limit; `make check` runs it, `make test` does not |
| AC5 | filtered run: the four mouse tests (`make test-game FILTER=...`) |
| AC6 | the list `start-states.md`; a guard in `tools/tests/start_states_test.sh` fails when a suite not named in that list calls a "play there" helper (`UndoCoverScrewsByHand`, `DragCoverOff`, `FitBoughtCard` and the like) outside the four AC5 tests and FirstJob; suites pass |
| AC9 | `repeats.md`; `tools/tests/repeats_test.sh` checks that each repeat's deleted in-engine assertion is gone and its named core test exists (as `coverage_table_test.sh` does for AC2); suites pass |
| AC7, AC8 | `trial.md`; every test on its "kept at 1x" list calls `TestClock.AssertNormal()` and fails if the factor is not 1; a guard in `tools/tests` fails when a suite on the list does not call it; the duration tests pass |
| AC10 | grep of CLAUDE.md and docs/review-rules.md |
| AC11 | `tools/tests/test_times_test.sh` (fabricated slow TRX) plus one real run with a sleeping test, exit non-zero, slowest listed |
| AC13 | the README testing section gives the before and after times as pairs, each pair naming one command and one machine (CI: `make test` in-engine step with both run URLs; laptop: `make test-game` through `test_times.py`); `tools/tests/readme_times_test.sh` fails if a pair lacks a command or machine, or the two sides of a pair name different ones; the CI numbers equal the CI logs |
| AC14 | `make frames` once at the end, unchanged references; `git diff main -- src/Game assets` limited |
| AC15 | in-engine suites 5x on the laptop (via `heavy`); 3 passing CI runs of the PR's final code: the run of the final push plus two re-runs that the build asks Kieron to start (only he runs workflows), the three run URLs and results recorded in `trial.md` before the PR is marked ready |
| AC16 | `git diff --stat main -- .github/workflows` empty |
| AC17 | default-clock test; full-loop, hover, fan sound, power light tests listed in the AC2 table; `make audio` in CI |
| AC18 | the guard in tools/tests; `make test-game` passes with steps added to first_job.json |
| AC19 | `EngineSpeedTests` (limit and delayed failure) |
| AC20 | `tools/tests/time_limits_test.sh`: entries without reason or measurement fail; and a guard fails when a time limit appears outside `tests/time_limits.json` and its readers (`tools/test_times.py`, `tools/time_limits.py`, `EngineSpeedTests`): it greps the Makefile, `tools/` and `tests/` for `--limit`, `limit_seconds` and a literal seconds value beside `limit` |

Definition of done kinds: code change with tests, tooling, docs (README, CLAUDE.md, review-rules).

Test runs (per CLAUDE.md, Kieron approves each): M1 baseline `make test-game` once; M2 filtered slow suites at several factors; M3-M4 filtered suites per milestone; before the PR one `make check` (lint, test, test-job, frames, audio) and the 5x repeat. All through `heavy`.

How the rows are met: *Any code* by the new and changed tests above (each fails without the change, and coverage per suite does not go down: AC3); *Command or CLI* by `tools/tests/test_times_test.sh` and the `make test-job` runs, which check output and exit code including the failing case (AC4, AC11); *Data or schema* by `tests/time_limits.json` with its check for valid and invalid entries (AC20).

## Risks

- Risk: 2 min may be unreachable without losing checks. The spec says stop and let Kieron decide; milestone 2 (trial) and the milestone 4 totals are the decision points.
- Risk: CI speed. Limits are set at >=1.5x the CI time measured on the PR; the limits file records each reason.
- Architecture: no ADR trigger except ADR 0001's own "make test > 2 min", which this change addresses. Build-or-adopt: GdUnit4's `ISceneRunner.SetTimeFactor` (already a dependency) is used for the clock trial, not a hand-built clock. `Architecture decision needed: none (ADR 0001, trigger: make test > 2 min, being resolved by this change)`.

## Descopes

None.
