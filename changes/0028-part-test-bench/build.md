# Build: A test bench for single parts

- **Change:** `changes/0028-part-test-bench/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0028-part-test-bench`
- **Built against:** `origin/main` at `f0a5f1f` (2026-12-18)
- **Coverage:** `make coverage` in CI and before the PR (the core suite, 90% lines and 80% branches); each milestone runs only the filtered suites its Done-when names (Kieron, 15 Dec: no full suites by habit)
- **First demo:** after M1: the hard disk's report, a markdown file committed under `changes/0028-part-test-bench/reports/`
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **One PR or several?** The framework gives a build exactly one PR, but M5 (in-place pictures) cannot start until 0030's build PR has merged. Options: (a) one PR after M5, M1 to M4 pushed and tryable on the branch meanwhile (recommended: 0030's build is running now, so the wait is short, and the plan's "each PR" wording was looser than the framework); (b) a PR after M4 that does not mark the change done, and M5 as a follow-up PR on a second branch (breaks "one PR per build"; the change would be marked done only by the second).
2. **Who approves this file?** The handoff says to go from milestone to milestone without asking Kieron. Needs a PO answer: does Kieron approve build.md, or may a PO?

## Milestones

### M1. The report, no pictures

- **Status:** todo
- **Goal:** `tools/part_bench.sh base/hard-disk/hd40` writes a markdown report (size against slot, slots and plugs, power, start-up answers, 0027's marks) for the hard disk, and it is committed.
- **Plan steps:** 1
- **Acceptance criteria:** AC1 (exit codes; pictures later), AC2, AC5, AC6, AC7, AC8, AC9 (incl. no-rules and no-verdict tests), AC10, AC14 (exit code)
- **Demo:** the committed `report.md` for the hard disk
- **Done when:**
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PartReport`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PartBench`
  - `make lint`, `make validate`
- **Notes:**

### M2. Pictures of the part alone

- **Status:** todo
- **Goal:** `PartBenchPicturesTest` and four angles of the part alone, linked from the report; PNG checks.
- **Plan steps:** 2
- **Acceptance criteria:** AC3 (alone half), AC4, AC12
- **Demo:** the hard disk's report with four pictures
- **Done when:**
  - the core picture-file tests, and `PartBenchPicturesTest` through `~/.local/bin/heavy` under xvfb (test list to a PO agent first)
  - `make lint`
- **Notes:**

### M3. Other parts, PR template, docs

- **Status:** todo
- **Goal:** the command works for the second test part and the faulty graphics card; `.github/pull_request_template.md`; README and `CLAUDE.md` text (one line there).
- **Plan steps:** 3
- **Acceptance criteria:** AC11, AC13, AC15, AC17 (window described as later)
- **Demo:** reports for a second part
- **Done when:**
  - `make check-docs`
  - the core tests for AC11
- **Notes:** `.github/pull_request_template.md` is not a workflow; name it in the PR body. `part_bench.sh` gets Dummy audio the way `part_pictures.sh` does (`.runsettings.frames`).

### M4. The window

- **Status:** todo
- **Goal:** `make bench PART=<id>`: turn the part by mouse, step through the start-up checks, nothing else.
- **Plan steps:** 4
- **Acceptance criteria:** AC16, AC17 (how to open it)
- **Demo:** a window (needs Kieron's OK before any live window; tests are headless)
- **Done when:**
  - `make test-game FILTER=PartBench` through `heavy`
- **Notes:**

### M5. Pictures in place (after 0030's build PR has merged)

- **Status:** todo
- **Goal:** call 0030's `tools/part_pictures.sh` unchanged, link at least four in-place angles, re-commit the hard disk's report.
- **Plan steps:** 5
- **Acceptance criteria:** AC3 (in place half and unchanged picture script), AC4, AC12
- **Demo:** the hard disk's report with in-place pictures
- **Done when:**
  - `git diff <0030 merge> -- tools/part_pictures.sh` is empty
  - the picture tests on the in-place pictures, then `make local-check`, the verifier and the PR
- **Notes:** `tools/part_pictures.sh` and `PartPicturesTest` are never edited here.

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 2026-12-18: build plan drafted.
