# Build: Make the in-engine tests fast again

- **Change:** `changes/0021-test-speed/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0021-test-speed`
- **Built against:** `origin/main` at `345eba3` (17 Dec 2026)
- **Coverage:** `make coverage`, run by `make test`; Core (`tests/Core`) 90% lines, 80% branches, and no lower than its figures on `origin/main` (AC3); analyzer suite unchanged. `src/Game` has no line coverage (approved descope of change 0001). This repo has no `make local-check`: each milestone's check is `make lint`, `make validate`, the tools tests and the filtered suites named below. Per CLAUDE.md (*Running tests*) and plan.md, Kieron approves each test run first, and all heavy runs go through `~/.local/bin/heavy`.
- **First demo:** none: backend only. The change is test speed; the visible result is the banner and timing lines in `make check` (after M1) and the shorter `make test` (after M4).
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 17 Dec 2026 ("approved")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

One milestone per plan milestone (plan.md, Steps). Subagent tiers per plan.md: `sonnet` for milestone builds and mechanical test edits, `haiku` for reading TRX or CI logs, `opus` only for a flaky-test hunt. Commits are small, one logical step each (memory: small logical commits).

### M1. Measure and fence (tools, no test changes)

- **Status:** todo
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
- **Notes:**

### M2. Clock trial

- **Status:** todo
- **Goal:** `SceneRunners.Load` takes a clock factor (default 1), `TestClock.Fast` and `TestClock.AssertNormal()`, the default-clock test, and `trial.md` with times saved and the tests kept at 1x.
- **Plan steps:** M2
- **Acceptance criteria:** AC7, AC8, AC17 (partial: default clock)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`
  - filtered slow suites at several factors through `heavy` (numbers in `trial.md`); the duration tests pass
  - the guard that every "kept at 1x" test calls `TestClock.AssertNormal()`
- **Notes:** If the numbers show 2 min cannot be reached without dropping checks: stop and tell Kieron.

### M3. Fixed test job and start-state helpers

- **Status:** todo
- **Goal:** `tests/Game/Fixtures/test_job.json`, `ShopDataPath`, FirstJob keeping the real job, `StartAt.*` helpers, `start-states.md`, and the guards.
- **Plan steps:** M3
- **Acceptance criteria:** AC6, AC18
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`, `make validate`, `make test-tools` (the first_job.json guard and `start_states_test.sh`)
  - filtered suites for the changed tests; `make test-job` still plays the real first job
  - `make coverage` (shipped-file tests moved to core)
- **Notes:** A test that fits neither core nor FirstJob: stop and ask Kieron.

### M4. Speed the slow tests

- **Status:** todo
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
- **Notes:**

### M5. Engine speed test, limits, docs, PR

- **Status:** todo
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
