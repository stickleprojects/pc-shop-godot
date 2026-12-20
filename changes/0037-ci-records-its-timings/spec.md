# Spec: CI records its timings

Intent: ./intent.md

## Summary

Timings of `make check` stop living only in the raw job log. Each run (CI or local) writes the time of every group, the build and run parts of the slow groups, and the slowest tests of each suite (name, suite, seconds, share of the suite's run time) to a machine-readable results file. CI shows them in the job summary and keeps them as a history across runs, and one command compares a run with main and shows a group or a test getting slower. The timing code in `tools/` and the `Makefile` stands alone; the workflow part (writing the summary, keeping the file) is small, separate, and pushed by Kieron.

## Requirements

- R1. Each run of `make check` records the time of every one of its groups, and of the longest steps, in a results file written by the timing code, with no need for the job log.
- R2. Each CI run shows those timings in the job summary, so they can be read without downloading the log.
- R3. The slowest tests of each suite (core, tools, in-engine, frames) are recorded with name, suite, seconds and share of the suite's run time, from CI and from a local `make test`, in the same place as the group times.
- R4. `test-tools`, `test-game` and `frames` record their build time and run time apart, and setup, restore and coverage are timed apart where they matter, so a slow group shows which part is slow.
- R5. A history of runs is kept across CI runs, and one command compares a run with main and shows a slow-down in a group or in a single test, with no log download.
- R6. The workflow change (writing the summary, keeping the file) is kept apart from the rest: the timing code in `tools/` and the `Makefile` works, and is tested, without it.
- R7. Recording costs seconds: the total time of `make check` stays as it was, and `tests/time_limits.json` is not changed.

## Acceptance criteria

- AC1 (R1): After a `make check` run (or a run of `tools/group.sh` for a group), the results file holds an entry for each group with its name, seconds and exit status, and a failed group is recorded as failed; checked in a tool test with a stub command.
- AC2 (R1): The results file is readable on its own: a tool test reads it back, and a missing or unreadable file is reported, not read as zero timings.
- AC3 (R1): The longest steps of a run are in the results file as well as the groups; a tool test with several timed steps finds the longest ones in it.
- AC4 (R2): The job-summary text built from a results file lists every group with its seconds, and the slowest tests; a tool test checks the text for a sample file. The workflow step that writes it to the job summary is in the workflow change (AC11).
- AC5 (R3): Given TRX files of a suite, the timing code records the slowest tests with name, suite, seconds and share of the suite's run time; a tool test checks the share against a hand-computed value.
- AC6 (R3): The slowest tests are recorded for each of the core, tools, in-engine and frame suites, not only the in-engine one; a tool test shows one record per suite.
- AC7 (R3): A local `make test` writes the slowest tests to the same results file as the group times (checked on a run of the tool against sample TRX files, without running Godot).
- AC8 (R4): The results file for `test-tools`, `test-game` and `frames` holds build and run as separate timed entries, and setup, restore and coverage as their own entries; checked in a tool test, and the `Makefile` targets are shown to call the timing wrapper by a core or tool test that reads the `Makefile`.
- AC9 (R5): One command, given two results files or a history, prints per group and per test the change in seconds against main, and marks a group or test that got slower; a tool test shows a sample slow-down being reported and an unchanged run being reported clean. A group is marked when it is at least 20% and 2 s slower, and a test when it is at least 20% and 0.5 s slower, both as named settings; the test uses a slow-down well above it and an unchanged run. Given a history holding main runs and a PR run, the command uses main's latest run as the baseline and prints a clear message when the history has no main run; it reads only the history or results files, with no log.
- AC10 (R5): The history keeps runs across CI runs, adds a run without losing earlier ones and keeps the last 50 runs; a tool test adds more runs than the bound and checks the oldest are dropped.
- AC11 (R2, R5, R6): The workflow change that writes the job summary and keeps the history file is listed as its own file or commit, apart from the `tools/` and `Makefile` change, and is not applied by the agent: it is handed to Kieron to push. Checked by reading the PR's changed files: no file under `.github/workflows/` is in the code commit.
- AC12 (R6): The timing tools and `Makefile` targets pass their tests with the workflow unchanged: `make coverage` exits 0, and `make lint` exits 0.
- AC13 (R7): `tests/time_limits.json` is unchanged by the change (`git diff main -- tests/time_limits.json` is empty).
- AC14 (R7): Recording a run adds at most a few seconds: the wrapper's overhead for a group, measured in a tool test with a stub command, is under 1 s.
- AC15 (R7): The whole recording work for one `make check` (the group wrapper for every group, TRX parsing for all suites, summary text and history append) adds under 5 s, measured on sample files in a tool test.
- Untestable (R2): "each CI run shows those timings in the job summary": the workflow step is Kieron's to push (AC11) and the agent cannot run it; checked by the owning session reading the job summary of the first CI run after his push.
- Untestable (R3): "from CI": same reason; checked on that first CI run, where the results file holds a record per suite, the frame suite included.
- Untestable (R5): "kept across CI runs": the workflow keeps the history file (Kieron's push); checked when a second CI run's history holds the first run.
- Untestable (R7): "the total time of `make check` stays as it was": CI timing noise is larger than a few seconds, so the total is covered by AC15.

## Policy concerns

- `sdlc-security-policy`: the history and summary hold only timings and test names, no user data, credentials or network access; none found. If the history is kept as a workflow artifact or on a branch, who may write to it is a question for the plan (see Open questions).
- CLAUDE.md: only Kieron changes or runs workflows. The spec keeps the workflow part apart (R6, AC11) so the agent never changes a workflow. No contradiction with another policy.

## Open questions

For the product owner, not decided here:

- Where the history lives (a file on a branch, workflow artifacts, or the job summary alone) and how long it is kept. The intent leaves this to the plan; AC10 requires only that a history exists and is bounded, not where it is kept.
- The number of runs the history keeps, and the size of a slow-down that is marked (AC9, AC10): the intent gives no figure. Settled (Kieron, 21 Dec 2026), now in AC9 and AC10: 20% and 2 s per group, 20% and 0.5 s per test, 50 runs kept.
- N in AC15, the most the recording may add to one `make check`. Settled (Kieron, 21 Dec 2026), now in AC15: 5 s, from the intent's "recording must cost seconds".
- AC5 to AC7 assume the "slowest tests" count is a fixed number per suite (today 15 in `tools/test_times.py`); say if another number is wanted.

## Out of scope

- Making CI faster, such as running jobs in parallel; that comes after, using these timings.
- Changing or loosening the limits in `tests/time_limits.json`.
- Writing or running the workflow change itself (Kieron's to push).
