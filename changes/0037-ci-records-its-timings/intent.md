# Intent: CI records its timings

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0031-ci-timings

## Problem

CI jobs are meant to record their timings so nobody has to guess, but the timings are only in the raw job log. On 21 Dec 2026 a PO question ("why does a PR take 25 minutes?") needed an agent to download three job logs and parse them by hand.

- **Not readable without the log.** `tools/group.sh` prints `== <group>: done in N s ==` for each group of `make check`, and `tools/test_times.py` lists the slowest tests. Both go to the log only. Nothing puts them where a person or agent can read them without downloading the log.
- **Per-test times are not kept either.** `tools/test_times.py` prints the slowest tests from the TRX files, but only into the log, and only for the in-engine run. To find which tests take the most of the 3 minutes of a test run, someone has to download the log. The same holds for the core, tool and frame suites, local runs included.
- **Some groups are too coarse to act on.** `test-tools` takes about 134 s, but its tests take seconds, so the rest is building, restoring or coverage, and the log can't say which. `test-game` and `frames` lack the same split between build and run.
- **No history.** A slow-down can't be spotted, or compared between PRs, without repeating the manual work.

Measured on #210, #218 and #219: `check` took 9 to 10 minutes, all serial (test-game 2.4 min, test-tools 2.2, frames 2.1 to 2.6, audio 1, setup about 1). Push to green was about 10 minutes; the rest of "25 minutes" was waiting for approval. Kieron, the PO and the Claude sessions need these numbers to decide what to speed up.

## Proposed outcome

1. **Each CI run states its timings where they can be read without the log:** the time of every group of `make check`, and of the longest steps, in the job summary or a small results file kept with the run.
2. **The test timings are recorded too, not only CI's:** the slowest tests of each suite (name, suite, seconds, and their share of the suite's run time), from CI and from a local `make test`, in the same place as the group times, so "which tests take the most time" is answered without the log.
3. **Build and run are timed apart** for `test-tools`, `test-game` and `frames` (and for setup, restore and coverage where they matter), so a slow group shows which part is slow.
4. **There is a history across runs**, so a person or agent can compare a PR with main, or see a slow-down arrive (a group, or a single test getting slower), with one command and no log download.
5. **Part of this needs a workflow change** (writing the summary, keeping the file). That part is small, kept apart in the plan, and pushed by Kieron. The timing code in `tools/` and the `Makefile` does not depend on it.

## Non-goals

- Making CI faster, such as running jobs in parallel. That comes after, using these timings.
- Changing or loosening the limits in `tests/time_limits.json`.

## Affected users and systems

Kieron, the PO and every session that waits on a PR. `tools/group.sh`, `tools/test_times.py` and the test reports it reads, the `Makefile`, and `.github/workflows/sdlc-ci.yml` (Kieron's to push).

## Constraints

- Only Kieron changes or runs workflows (CLAUDE.md). No extra branches or CI runs to try things out.
- Keep the check's total time as it is: recording must cost seconds.

## Open questions

- Where the history lives (a file on a branch, workflow artifacts, or the job summary alone) and how long it is kept: for the plan to propose.
- This is process tooling in M3, like 0021 to 0023, via a new adjustment record. Is that the right place?
