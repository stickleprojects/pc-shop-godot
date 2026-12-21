# Build: cables

- **Change:** `changes/0038-cables/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `0038-cables`
- **Built against:** `origin/main` at `706d40d` (2026-12-21)
- **Coverage:** `make coverage` (in `make check`, run once before the PR; milestones run only the filtered suites below); Domain, Core, Controller, Presentation, analyzer and tools: 90% lines, 80% branches each
- **First demo:** after M3: with the hint level set below 5 in `cable_settings.json`, `make play` shows the first job's cables and the mouse plugs and unplugs them (M1 gives a core-only first step: a loose lead stops a drive being found)
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **Done when without a full local check per milestone.** The skill puts `make local-check` in every milestone's Done when. CLAUDE.md (*Running tests*, *Test speed*) and Kieron's rule "big test runs once per feature" say milestones run small filtered suites approved by a PO, and the full `make check` runs once before the PR (CI runs it again). Options: (a) **recommended**: each milestone's Done when is `make lint` plus the filtered suites listed; the last milestone runs the full `make check`; (b) full `make local-check` in every milestone (about 5 heavy runs on a shared laptop). Consequence of (a): a milestone can break earlier work that only CI or M5 finds.
2. **One PR for five milestones.** The plan says "one PR per milestone"; the skill says every build ends in exactly one PR. Options: (a) **recommended**: one PR at the end of M5 (the plan's per-milestone PRs read as milestone commits; M5's gate can then only change the default); (b) five PRs, as the plan says, each a separate build of its own. Consequence of (a): a large PR for review (about five milestones of code).

## Milestones

### M1. Connectors and the plugged-in fact

- **Status:** todo
- **Goal:** parts have connectors, the machine has its cables, a loose cable makes a part not connected, and the board feeds its slots from P8/P9, all in core with no drawing.
- **Plan steps:** 1–5
- **Acceptance criteria:** AC1, AC2, AC3 (core part), AC4 (core part), AC5, AC6, AC9 (core part), AC11 (core part), AC13
- **Demo:** nothing visible, backend only (first job still plays at the default level)
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~Cables`
  - the existing power, drive and first-job core suites still pass (filtered by the PO-approved list)
  - `~/.local/bin/heavy make models-check` (the regenerated `.glb`s)
- **Notes:** read 0039's state first (it redraws parts); keep each connector empty in its `build.py` apart from the drawing code.

### M2. The router and the checker

- **Status:** todo
- **Goal:** `ICableRouter`, `GridRouter` and `CableCheck` with named numbers, tested on the first job's machine and the stress machine, no Godot node.
- **Plan steps:** 6–7
- **Acceptance criteria:** AC7 (core: widths, corner limit), AC8 (core)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~Cables`
  - the worst-case time is inside its entry in `tests/time_limits.json` (at least 1.5 times the CI measurement)
- **Notes:** spike code is on the local branch `spike/0038-cables`; port, never copy unnamed numbers (review rule 2).

### M3. The cables in the machine, straight pair

- **Status:** todo
- **Goal:** the cables are drawn and plugged by mouse at a cable level; none at level 10.
- **Plan steps:** 8–9
- **Acceptance criteria:** AC3, AC4, AC7 (engine, frame test), AC8 (frame test, no frame over 50 ms), AC9 (engine), AC11
- **Demo:** `make play` at a cable level shows the cables; click one end, then a connector; refusals show their reason
- **Done when:**
  - `make lint`
  - `make test-game FILTER=Cables` (through `~/.local/bin/heavy`)
  - the frame tests for the cables (`make frames`, through `~/.local/bin/heavy`)
  - `make test-job` at level 10 and at a cable level
- **Notes:** the frame test's picture is for Kieron's by-eye check (plan, Descopes); attach it to the PR.

### M4. The machine check and the part bench

- **Status:** todo
- **Goal:** an unplugged cable is a machine-check error at a cable level, and the part bench report lists a part's cables and state.
- **Plan steps:** 10
- **Acceptance criteria:** AC10
- **Demo:** `make check-machines` and `tools/part_bench.sh <part>` print the cables
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~Cables`
  - `make check-machines`
  - the part bench report tests (`tools/part_bench` tests)

### M5. The curved pair, with its gate; finish

- **Status:** todo
- **Goal:** `SmoothedRouter` and `TubeShape` behind the `routing` switch, the gate run, the default chosen, the docs finished and the PR opened.
- **Plan steps:** 11–12
- **Acceptance criteria:** AC7 (both routers), AC12
- **Demo:** `routing: curved` in `cable_settings.json` shows tube cables
- **Done when:**
  - `make lint`
  - the Cables core and in-engine suites for both routers
  - `make fps` with every cable in place, both pairs: a laptop run by a session, after Kieron's OK for the window
  - `make check` (the one full run), then the `sdlc-verifier`, then the PR
- **Notes:** `curved` is the default only at 60 fps or better; otherwise `straight` stays.

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log
