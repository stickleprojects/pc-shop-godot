# Build: Coding standards, enforced by tools and the review

- **Change:** `changes/0005-coding-standards/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0005-coding-standards`; each milestone merges as its own PR (plan.md, Steps: decided by Kieron, 14 Dec 2026). Each later milestone starts from `origin/main` after the previous PR merges.
- **Built against:** `origin/main` at `ab1fa2a` (14 Dec 2026)
- **Coverage:** `make coverage`, run by `make test`; Core (`tests/Core`): 90% lines, 80% branches as the floor, and no lower than today's 100% lines and 97% branches (plan.md, Verification); analyzer (`tests/Analyzers`, added in M1): 90% lines, 80% branches
- **First demo:** after M1: adding `var x = 42;` to any C# file makes `make lint` and the build fail with `error PCS0001` (the folders not yet brought up to the rules carry interim `none` lines, so the demo file goes in a folder M1 switches on, or a probe)
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **PCS0005, the GodotSharp reference and `GodotAllowlistTests` move into M1.** plan.md's Approach lists five rules, but step 1 says "PCS0001–PCS0004" and the GodotSharp work sits under step 5 as "Step 3 also" (the plan review's one Nit). Options: (a) build all five rules in M1, with the GodotSharp reference on PcShop.Core, `GodotAllowlistTests` replacing `NoGodotReferenceTests`, its `OutsideAllowlist` fixture and `tools/tests/godot_version_test.sh`, and record this as a deviation (recommended: the rule is cheapest to land before any Core code uses Godot types, and M3's moves need it); (b) follow step 3's placement and add it in M3. **Recommendation: (a).**
2. **No `make local-check` target.** The repo has no `local-check`; `make check` (what CI runs) includes `make frames`, which is heavy. Options: (a) each milestone's Done when runs `make lint`, `make test-tools`, `make validate` and `heavy make test`, plus `heavy make frames` where the milestone touches `src/Game` or the frame suites, and the last milestone runs `heavy make check`; each milestone's PR also runs the full `make check` in CI before it merges (recommended); (b) run `heavy make check` at the end of every milestone. **Recommendation: (a).**
3. **Step 3 split in two.** Step 3 moves logic out of 8 `src/Game` files and names about 60 literals in `src/`: more than one session, and the biggest conflict window with 0006-first-customer's game code. Options: (a) M3 moves CoverView, PartPicker and Screwdriver; M4 moves Hud, FpsBench, Bench, CameraRig and ScrewView, names the rest of `src/` and switches PCS0001 on for `src/` (seven milestones in all, recommended: two smaller PRs touching `src/Game`); (b) keep step 3 as one milestone (six in all). **Recommendation: (a).**

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

Commits within each milestone are small, one logical step each (Kieron, 14 Dec 2026), and each builds and passes `make lint`.

### M1. The analyzer, all five rules

- **Status:** todo
- **Goal:** `src/Analyzers` with PCS0001–PCS0005 at error severity, tested in `tests/Analyzers`, loaded into every project, failing `make lint` and the build; Core references GodotSharp under the allowlist.
- **Plan steps:** 1, and the GodotSharp part of 5 (question 1)
- **Acceptance criteria:** AC2, AC5, AC5a, AC6, AC26 (partial: build only; probe in M2), AC26a (partial: analyzer test and Core fixture), AC27, AC28; AC1, AC1a, AC1b, AC1c, AC3, AC4, AC4a (partial: analyzer tests; the probe in M2 proves them in the real projects)
- **Demo:** an unnamed `42` in a switched-on file makes `make lint` and `dotnet build` fail with `error PCS0001`; `Godot.Node` in `src/Core` fails with `error PCS0005`
- **Done when:**
  - `make lint` (now also building the solution)
  - `make test-tools` (with `godot_version_test.sh`)
  - `make validate`
  - `heavy make test` (`make coverage` with the analyzer suite at 90/80 or above, Core unchanged)
  - `env -u GODOT -u GODOT_BIN make coverage`
  - `test ! -e tests/Core/NoGodotReferenceTests.cs`; `grep -c 'GodotSharpEditor\|Godot.NET.Sdk' src/Core/PcShop.Core.csproj` prints 0
  - `git diff origin/main -- global.json` is empty
  - the PR's CI `make check` passes, then the PR merges
- **Notes:**

### M2. Shared test support, docs and the probe

- **Status:** todo
- **Goal:** `tests/Game/Support/` (Wait, Nodes, the moved helpers, the four constants classes) documented under PCS0004 and tested in engine; `docs/review-rules.md` and the CLAUDE.md Conventions section, so the review applies the rules from here on; `standards_probe.sh` proving every rule in the real projects.
- **Plan steps:** 2
- **Acceptance criteria:** AC7, AC8, AC10 (helper part), AC15, AC16, AC17, AC18, AC21, AC22 (helper part), AC24 (rule text); AC1, AC1a, AC1b, AC1c, AC3, AC23 (probe part), AC26 (fully, with the probe), AC26a (fully)
- **Demo:** `docs/review-rules.md` readable with the 13 PR #15 comments mapped; `make test-tools` shows the probe failing and passing each rule
- **Done when:**
  - `make lint`, `make test-tools` (with `standards_probe.sh`), `make validate`
  - `heavy make test`
  - `make test-game FILTER=WaitTest`; `make test-game FILTER=NodesTest`
  - `heavy make frames` (FrameHelpers moved)
  - `git diff origin/main --stat -- .sdlc/` is empty
  - the PR's CI passes, then the PR merges
- **Notes:**

### M3. Core: cover, picking and screwdriver logic

- **Status:** todo
- **Goal:** CoverView's decisions, lift and shake, PartPicker's countdown, hover and nearest hit (with the zero `LengthSquared` guard), and Screwdriver's state machine live in `src/Core` with xUnit tests and allowlisted Godot types; the Game classes only wire them.
- **Plan steps:** 3 (CoverView, PartPicker, Screwdriver)
- **Acceptance criteria:** AC13, AC14, AC24, AC29 (partial: these three)
- **Demo:** nothing new to see; the game behaves as before (the in-engine and frame suites pass)
- **Done when:**
  - `make lint`, `make test-tools`, `make validate`
  - `heavy make test`; `env -u GODOT -u GODOT_BIN make coverage`
  - `heavy make frames`
  - the PR's CI passes, then the PR merges
- **Notes:**

### M4. Core: the rest of src/Game, and src/ named

- **Status:** todo
- **Goal:** Hud, FpsBench, Bench, CameraRig and ScrewView logic moved to Core with xUnit tests; every remaining literal in `src/` named with its reason; PCS0001's interim lines for `src/` removed.
- **Plan steps:** 3 (the rest)
- **Acceptance criteria:** AC1, AC1a, AC1b (src projects, now without interim lines), AC12 (partial: `src/`), AC12a, AC13, AC14, AC29
- **Demo:** nothing new to see; behaviour unchanged
- **Done when:**
  - `make lint`, `make test-tools`, `make validate`
  - `heavy make test`; `env -u GODOT -u GODOT_BIN make coverage`
  - `heavy make frames`
  - `grep -n 'src/' .editorconfig` shows no PCS line
  - the PR's CI passes, then the PR merges
- **Notes:**

### M5. tests/Core named

- **Status:** todo
- **Goal:** every literal in `tests/Core` named (per-file `const`s, shared ones in `tests/Core/TestValues.cs`), `[InlineData]` kept; PCS0001 on for `tests/Core`.
- **Plan steps:** 4
- **Acceptance criteria:** AC1c (tests/Core), AC12 (partial), AC12a
- **Demo:** nothing new to see
- **Done when:**
  - `make lint`, `make test-tools`, `make validate`
  - `heavy make test`
  - the PR's CI passes, then the PR merges
- **Notes:**

### M6. tests/Game outside Frames

- **Status:** todo
- **Goal:** CameraTest (8 PR #15 comments) and CoverTest (4) first, then the other suites: lookups through `Nodes`, literals named or shared from `Support/`, waits through `Wait.Until`, no `!` on a lookup, the CameraTest division guarded; PCS0001–PCS0003 on for `tests/Game` outside Frames.
- **Plan steps:** 5
- **Acceptance criteria:** AC11, AC11a, AC22, AC23, AC24, AC25 (partial: outside Frames), AC12 (partial)
- **Demo:** nothing new to see
- **Done when:**
  - `make lint`, `make test-tools`, `make validate`
  - `heavy make test`; `make test-game FILTER=CameraTest`; `make test-game FILTER=CoverTest`
  - `grep -rnE '(FindChild|FindChildren|GetNode\w*|GetNodesInGroup)\([^)]*\)!' tests` finds nothing
  - the PR's CI passes, then the PR merges
- **Notes:**

### M7. tests/Game/Frames, no interim lines, verify

- **Status:** todo
- **Goal:** LidOffFramesTest's wait through `Wait.Until` with named timeout and step, the other frame suites named, the two test divisions asserted; every interim `.editorconfig` line removed; the whole change verified.
- **Plan steps:** 6
- **Acceptance criteria:** AC9, AC10, AC12, AC19, AC20, AC20a, AC25, and every criterion re-checked by the verifier
- **Demo:** nothing new to see; `.editorconfig` holds only the three approved test relaxations
- **Done when:**
  - `heavy make check`; `heavy make test`; `heavy make frames`
  - `grep -rn '#pragma warning disable\|SuppressMessage' src tests` finds nothing
  - `grep -n 'severity *= *\(none\|silent\|suggestion\)' .editorconfig` finds only CA1707, CA1861 and CA1822 under `[tests/**.cs]`
  - the AC25 search of `tests/` finds the shared values only in `Support/`
  - `make sync-changes CHANGE=0005-coding-standards STATUS=done FIX=1`, the roadmap row, the `sdlc-verifier` subagent, then the PR
- **Notes:**

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 14 Dec 2026: draft build plan written.
