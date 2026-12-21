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

None. (Answered by Kieron, 21 Dec 2026: 1. agreed, filtered suites per milestone and one full `make check` at the end; 2. one PR, with routing checks added to Done when: see M2, M3, M5 and Deviations.)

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
  - **automation confirmed:** the notes record that routing is tested automatically end to end (walls, neighbours, boxed-in plug, worker thread, `CableCheck` on the first job and the stress machine), and which parts of the routing cannot be automated and so go to the manual check in M3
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
  - **manual check of the routing (Kieron plays it himself):** a live playthrough of `make play` at a cable level, on the first job and on the stress machine (second hard disk, graphics card with two leads). He zooms in and orbits to check that each cable reaches both its endpoints, and that none passes through another cable or through a component or out of the case. Pictures are not enough for this. The session tells him when it is ready and which command to run; he says whether it is correct (his OK for the window first, and the CPU quiet marker while he plays)
- **Notes:** the frame test's picture is for Kieron's by-eye check of the look (plan, Descopes); attach it to the PR. The routing check is the playthrough above, not the picture.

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
  - **proven routing suite:** after the straight or curved approach is agreed (the gate result and Kieron's eye), the suite for the agreed router is complete and passing: the same walls, neighbours, boxed-in, worker-thread, `CableCheck` and corner-limit tests, run against the agreed router, plus a repeated run (20 times) showing it is not flaky. The other router keeps its tests
  - `make fps` with every cable in place, both pairs: a laptop run by a session, after Kieron's OK for the window
  - `make check` (the one full run), then the `sdlc-verifier`, then the PR
- **Notes:** `curved` is the default only at 60 fps or better; otherwise `straight` stays.

## Deviations from the plan

- Plan says one PR per milestone; this build opens one PR at the end of M5 (skill rule). Kieron, 21 Dec 2026. Engineer decides: no.

## Flaky tests

None.

## Session log
