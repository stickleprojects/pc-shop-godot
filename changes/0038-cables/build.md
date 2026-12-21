# Build: cables

- **Change:** `changes/0038-cables/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `0038-cables`
- **Built against:** `origin/main` at `706d40d` (2026-12-21)
- **Coverage:** `make coverage` (in `make check`, run once before the PR; milestones run only the filtered suites below); Domain, Core, Controller, Presentation, analyzer and tools: 90% lines, 80% branches each
- **First demo:** after M3: with the hint level set below 5 in `cable_settings.json`, `make play` shows the first job's cables and the mouse plugs and unplugs them (M1 gives a core-only first step: a loose lead stops a drive being found)
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 2026-12-21

## Questions before approval

None.

## Milestones

### M1. Connectors and the plugged-in fact

- **Status:** done (094a16f, ef63ef6, 2026-12-21; Core suite 1619 passed, the model and assembly in-engine suites 36 passed, `make models-check` 22 parts ok; coverage: in the one full run before the PR, a filtered instrumented run left only unreachable throws and lines already uncovered before this change)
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
  - 0039 is an intent and spec only (no branch, no build): nothing to merge with. Each `build.py` has its connector empties in one function, `_add_connector_points`, with named constants beside the part's other constants; the drawing code is unchanged and the five `.glb` are regenerated (the others stay byte for byte).
  - Where it lives: `src/Domain/Cables` (`Connector`, `Plug`, `Cable`, `IConnectorOwner`, `PowerRails`), `src/Core/Cables` (`ConnectorSpec`, `ConnectorKinds`, `ConnectorPoints`, `CableType`, `Cabling`, `MachineWiring`, `DropTarget`), `src/Core/Config` (`CablesConfig`, `CableSettings`), data in `src/Game/data/cables.json` and `cable_settings.json`, tests in `tests/Core/Cables`.
  - The rule for a live connector: a connector that takes what a cable carries is live when its plug is in and the cable's source end is in its connector; a source connector is live when it holds a plug; a connector the machine has no cable for needs none (no cables at level 10). A spare outlet of the supply that no cable starts from needs no plug.
  - Left for M3 (the game does not read the settings or draw a cable yet): reading `cable_settings.json` and passing `Cabling` to `Shop.Open` in `Bench.cs`; giving the monitor and the lights `PostScript.For(chassis.HardDisks, chassis.FloppyDrives)` at boot, so a drive that is not found has its own line on screen (the core answer and its tests are done); the click-one-end-then-a-connector state (`CablePlug`), which calls `Machine.TryPlug` and `Machine.TryUnplug`.
  - `Refusal` has the five new values (`WrongKind`, `ConnectorTaken`, `NotAConnector`, `EmptySpace`, `CablesPlugged`) with their reasons; `DropTarget` says what a drop landed on, so the controller of M3 only maps its hit.

### M2. The router and the checker

- **Status:** done (65b9340, 245a4e0, adbb7c8, 2026-12-21; Cables, GridRouter, CableCheck and RoutingTime core suites 69 passed; `make lint` clean; coverage of the new files from a filtered instrumented run: CableCheck 100% lines and 97.5% branches, GridRouter 98% and 98%, CableReport and RouteResult 100%; the per-suite floors are for the one full run before the PR)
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
  - Where it lives: `src/Core/Cables` (`ICableRouter`, `GridRouter`, `CableRequest`, `LaidCable`, `RouteResult`, `CableCheck`, `CableReport`), tests in `tests/Core/Cables` (`GridRouterTests`, `CableCheckTests`, `RoutingTimeTests`), the stand-in worlds in `tests/Core/Cables/router_scenarios.json` (read by `RouterWorld`, so the tests hold no bare numbers). `CableCheck.TurnLimitDegrees` is the 30 degree limit.
  - Changes from the spike: the failure reason is in the result (`RouteResult.Reason`), not in a static, so two routings on two threads cannot mix them up; a flood of the free cells gives up on an unreachable plug at once (a boxed-in plug took 12.6 s to give up without it, 0.2 to 0.5 s with it); a lead never sets off against its plug's direction nor arrives moving away from the plug it is going to; and the route leaves each plug for the middle of its exit cell instead of a point a few millimetres off it, which removed a 138 degree doubling back at the plug.
  - Time limit: `cable_routing` in `tests/time_limits.json`: limit 10 s, measured 1.8 s at the slowest of three laptop runs (laying all nine cables of the stress machine 0.45 to 1.8 s; giving up on a boxed-in plug, the worst single case, 0.2 to 0.5 s); 5.5 times the slowest, for CI and coverage. `tools/tests/time_limits_test.sh` lists `RoutingTimeTests.cs` as a reader of the file (tooling path).
  - **Automation confirmed.** Routing is tested automatically, end to end, in core (`dotnet test ... --filter FullyQualifiedName~Cables`, and the three router suites on their own): a route round a wall and never through it; a second cable beside the first; a cable that has to start or end at a point shared with a laid cable (one hole, a plug partway along a lead); laid cables unchanged when another is laid; a boxed-in plug, and a plug inside a laid cable's clearance, each with no route and its reason; the same route, reason and result for the same request on 8 worker threads at once as on the main thread (and two different failures on two threads keep their own reasons); no turn over 30 degrees between samples on the wall, the across-the-case, the first job and the stress scenarios; the worst-case time inside its limit; and `CableCheck` finds each fault it is built for (overlap, part hit, out of the case, the gap, the length, the turn) and reports the first job's machine and the stress machine clean after every cable is laid one after another.
  - **Not automated here, so they go to M3's tests and to Kieron's manual playthrough:** (1) the machines of these tests are stand-ins (boxes with the real parts' sizes, in `router_scenarios.json`), because the real parts' places exist only in the game's scenes; M3's in-engine test routes the real first job and the real stress machine headless and runs `CableCheck` on them, as the spike's test did, and that test is automatic too; (2) that each end is on the right connector of the right part (an in-engine test in M3); (3) the drawn look: that a cable the player sees reaches both its plugs, does not pass through another cable or a component or out of the case, readable at 640 by 480, and hover and click on a thin lead; the frame test's picture goes to Kieron's eye, and the live playthrough (`make play`, zoom and orbit, first job and stress machine) is the M3 manual check; (4) no frame over 50 ms while a cable is laid (an M3 frame test, as it needs a render); (5) whether the order in which a player plugs cables by hand gives routes that look natural: the router needs room round a plug (two plugs side by side, closer than about 15 mm, close each other's exit, and the stand-in lays the nearer of two plugs first); the manual playthrough tries plugging P8 and P9 in either order.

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

- Questions answered by Kieron, 21 Dec 2026: 1. agreed, filtered suites per milestone and one full `make check` at the end; 2. one PR, with routing checks in Done when (M2, M3, M5).
- Plan says one PR per milestone; this build opens one PR at the end of M5 (skill rule). Kieron, 21 Dec 2026. Engineer decides: no.
- M1: plugging and unplugging go through `Machine`, which refuses with the cover on (`CoverMustBeOff`) or the power on (`PowerMustBeOff`), as for a card. The spec is silent on both; this follows the card guards and costs nothing to drop. Engineer decides: yes.
- M1: the plan says `PowerRule` reads the connection. It does not: `PowerRule` is the machine check's comparison of the fitted parts' figures with the supply's, with no plug state in it; the connection is read by the Drives stage and the board's rails. Engineer decides: no.
- M1: a card pulled from the board with a cable still plugged in is refused (`CablesPlugged`), so a ribbon cannot be left plugged in a card that is out of the machine. Not in the spec; it keeps the plugged-in fact true. Engineer decides: yes.
- M1: the board feeds a card by the names of the rails the card's `power.draws` gives (`Part.DrawnRails`); the amperes are still read by nothing. `PartPowerTests` still passes, and `docs/model-data.md` says so. Engineer decides: yes.
- M2: the router's request and result records (`CableRequest`, `LaidCable`, `RouteResult`) and `ICableRouter` are in `src/Core/Cables`, not in `src/Domain` as the plan says: they hold Godot's value types and `src/Domain` has no reference to `GodotSharp` (adding one is a decision on ADR 0001's allowlist for the domain, not a detail of this change). A reason is returned in the result and not kept in a static. Engineer decides: yes.
- M2: the first job's machine and the stress machine are stand-in boxes in the core tests, not the real parts' places (see M2's notes for what covers the real ones). Engineer decides: yes.
- M1: `machine.unplugged` naming a cable the machine does not have is refused when the shop opens (`InvalidOperationException` naming the key), not when the job is parsed, because parsing does not know the cable types. Engineer decides: no.

## Flaky tests

None.

## Session log

- 2026-12-21, worker: M1 done (094a16f core, data and models; ef63ef6 tests and docs).
- 2026-12-21, worker: M2 done (65b9340 router and checker, 245a4e0 tests and time limit, adbb7c8 docs).
