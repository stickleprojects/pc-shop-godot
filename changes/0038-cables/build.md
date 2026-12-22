# Build: cables

- **Change:** `changes/0038-cables/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `0038-cables`
- **Built against:** `origin/main` at `706d40d` (2026-12-21)
- **Coverage:** `make coverage` (in `make check`, run once before the PR; milestones run only the filtered suites below); Domain, Core, Controller, Presentation, analyzer and tools: 90% lines, 80% branches each
- **First demo:** after M3: with `hintLevel` set below 5 (`hintThreshold` in `cable_settings.json`) in `src/Game/data/career_settings.json` (shipped 10; never commit the change), `make play` shows the first job's cables, and the Cable tool removes and connects them (M1 gave a core-only first step: a lead left out stops a drive being found)
- **Locked tests:** none
- **Status:** PR open (#239), 22 Dec 2026: built, with two items not delivered and waiting for Kieron (the part bench half of M4, the curved routing of M5; *Descope: needs approval* under M3 and M5)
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

- **Status:** done, 22 Dec 2026. First built with held plugs (69eb2ce to 5b872af) and failed Kieron's playtest of 21 Dec 2026 with twelve findings; he then set a new scope ("we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them"), rebuilt from dafaeff. The rebuild was played twice in a real window on 22 Dec, by a session and by Kieron, and their findings fixed. Kieron has not seen the fixes from his own playtest.
- **What was built:** a new Cable tool on the toolbar (Kieron: "tool only works with cables, IF there were cables outside the case it would still work, yes you can't disconnect or reconnect with power on"). A click on a plugged cable removes it whole; a click on an empty connector brings its cable back, plugged in at every end; with the power on both are refused. No plug is held, dropped or left loose: `CablePlug`, `CableRoom`, the held-plug cursor, the put-down logic and the fixed-supply-end refusal are gone. Also: the board needs both P8 and P9; separate Berg and Molex drive power kinds; off-white ribbons, 9 mm, flat at each plug; one stable layout (`CableLayout`); straightened runs; a hovered cable highlighted by its own shape; connector tooltips; `machine.unplugged` kept (Kieron: "keep the job").
- **Descope: needs approval** (Kieron to approve each; these are in the spec and are not delivered):
  - R7 / AC7, curved routes (M5's curved pair). Kieron, 22 Dec 2026: "straighten the steps for now, curves later".
  - R10 / AC10, the part bench listing a part's cables and state. Kieron, 22 Dec 2026: "m4 needs to report missing cable as an error, part bench can come later".
- **Dropped from the spec by the 21 Dec amendment** (not descopes, the spec no longer asks for them): holding and dropping a plug and its refusals, the "Holding <cable>" line, plugs left loose, the hand acting on cables; the wrong-way-round mistakes are future work (spec, Out of scope).
- **Goal:** the cables are drawn, and removed and connected with the mouse, at a cable level; none at level 10.
- **Plan steps:** 8-9
- **Acceptance criteria:** AC3, AC4, AC7 (engine, frame test), AC8 (frame test), AC9 (engine), AC11
- **Demo:** `make play` at a cable level shows the cables; with the Cable tool a click on a cable removes it and a click on an empty connector brings it back
- **Tests:** in engine `tests/InEngine/Cables` (`CableToolScenarioTest`, one scenario for each row of `playtest-plan.md` except A3 and the F feel questions; `CableRoutingTest`, `CableDrawnTest`, `CablePickTest`, `ConnectorTooltipTest`, `RibbonEndTest`), frames `CableFramesTest`, `CableHighlightFramesTest`, `CableToolPicturesFramesTest`, and `FullLoopTest` at level 10 and a cable level (`make test-job`). Core under `tests/Core/Cables`.
- **Notes:**
  - A changed cable is laid on a worker (`CableLayer`: one `Task.Run` worker, one request at a time, build and apply on the main thread). Routing is in the turntable-local frame, so turning the case changes nothing.
  - Real machine: the supply's four outlets stand 6 to 12 mm apart, closer than the room two cables need beside each other. So ends within `GridRouter.PlugBlockReach` (16 mm) share clearance near the start (router and `CableCheck`), `CableLaying` tries up to 12 orders, and the board's P8 and P9 points face the board's middle (the second block lies under the supply).
  - `FirstJobLayoutTests` runs on the real first job's layout (`first_job_layout.json`, written from the shipped `.glb` files by `tools/cable_layout/src/first_job_layout.py`; run it again when a first-job model changes). The stress machine in the in-engine test is the first job's parts plus a phantom second disk and a phantom graphics card with two leads.
  - AC8 on the frame test: the software renderer's ordinary frame is about 50 ms (155 ms with the cover off and no cables), so the test asserts the cables' own main-thread time (`CableView.LongestMainThread`, 50 ms limit) and reports the slowest whole frame in its message.
  - Cables are drawn only with the cover off (`CableView`), so with the cover on there is nothing to click; the core rule does not look at the cover.
  - Follow-up changes, out of 0038 (Kieron agreed, 21 Dec 2026: "agree with the 2 out of scope items"): a bracket screw for the drive controller card, which has none by design since 0026, and the floppy drive's light, a fixed bright-green box in its model with nothing driving it.
- **Manual check:** `playtest-plan.md`, played in a real window (needs Kieron's OK and the CPU quiet marker). The frame tests' pictures are for his by-eye look at 640x480 (plan, Descopes).

### M4. The machine check and the part bench

- **Amended 21 Dec 2026:** holds what it held (an unplugged, that is removed, cable is a machine-check error; the part bench lists a part's cables and state).
- **Status:** in progress: the machine-check half done (22 Dec 2026: `UnpluggedCables`, `MachineCheck --hint-level`, `make check-machines` at level 1); the part bench half is not built and waits for Kieron (M3, *Descope: needs approval*)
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

- **Amended 21 Dec 2026:** holds what it held (the curved pair, the gate, `make fps`, the one full `make check`, the verifier, the PR text with its `## Assumptions`). The curved pair and its gate are deferred (see the descope list). `make fps` with the cables in (AC12) has run (result below).

- **Status:** todo: curves deferred (not built, waiting for Kieron). `make fps`, cover off, hint level 1: 134/118/123/111 fps average (1280x960, held, 1920x1024, held), slowest frames 29.2/10.9/26.6/11.4 ms; without cables 160/123/143/112 fps, slowest 16.1/11.1/13.8/15.5 ms. The PR (#239) is open; CI runs the full check.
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

Entries about held or loose plugs, `TryPlug`/`TryUnplug`, the fixed supply end and drops are history: the 21 Dec 2026 amendment (the Cable tool) replaced that design.

- Kieron, 21 Dec 2026, "split them into separate kinds": the floppy's Berg and the hard disk's Molex power connectors are different connector kinds (`drive-power-berg`, `drive-power-molex`; the plan's Connectors line is amended, and `cables.json` gives the drive lead's far plugs those kinds). Engineer decides: no.
- Kieron, 21 Dec 2026, the Cable tool (plan amendment, spec R3, AC3, AC4): a cable is removed whole or connected whole and never held; a click on any part of a cable removes it, the supply end too; the cover is not part of the rule (the core does not refuse with the cover on; the cables are only drawn with it off); only the power is. Engineer decides: no.
- A part with a cable in it cannot be taken out, a drive cage holding a cabled drive included (`CablesPlugged`). Engineer decides: yes.
- Questions answered by Kieron, 21 Dec 2026: 1. agreed, filtered suites per milestone and one full `make check` at the end; 2. one PR, with routing checks in Done when (M2, M3, M5).
- Plan says one PR per milestone; this build opens one PR at the end of M5 (skill rule). Kieron, 21 Dec 2026. Engineer decides: no.
- M1: plugging and unplugging went through `Machine`, which refused with the cover on or the power on, as for a card. Replaced by the Cable tool entry above: `Machine.TryRemoveCable` and `TryConnect` refuse with the power on only.
- M1: the plan says `PowerRule` reads the connection. It does not: `PowerRule` is the machine check's comparison of the fitted parts' figures with the supply's, with no plug state in it; the connection is read by the Drives stage and the board's rails. Engineer decides: no.
- M1: a card pulled from the board with a cable still plugged in is refused (`CablesPlugged`), so a ribbon cannot be left plugged in a card that is out of the machine. Not in the spec; it keeps the plugged-in fact true. Engineer decides: yes.
- M1: the board feeds a card by the names of the rails the card's `power.draws` gives (`Part.DrawnRails`); the amperes are still read by nothing. `PartPowerTests` still passes, and `docs/model-data.md` says so. Engineer decides: yes.
- M2: the router's request and result records (`CableRequest`, `LaidCable`, `RouteResult`) and `ICableRouter` are in `src/Core/Cables`, not in `src/Domain` as the plan says: they hold Godot's value types and `src/Domain` has no reference to `GodotSharp` (adding one is a decision on ADR 0001's allowlist for the domain, not a detail of this change). A reason is returned in the result and not kept in a static. Engineer decides: yes.
- M2: the first job's machine and the stress machine are stand-in boxes in the core tests, not the real parts' places (see M2's notes for what covers the real ones). Engineer decides: yes.
- M1: `machine.unplugged` naming a cable the machine does not have is refused when the shop opens (`InvalidOperationException` naming the key), not when the job is parsed, because parsing does not know the cable types. Engineer decides: no.

- M3: `GridRouter.SameEndTolerance` (2 mm) became the public `PlugBlockReach` (16 mm), shared with `CableCheck`; `CableLaying` retries up to 12 orders, so a laid cable may move when a later one finds no room (the plan said laid cables never move). Engineer decides: yes.
- M3: `Plug.Home`/`WireTo`, `ThingKind.Cable`, `ConnectorBinding` and `CableType.ClearanceRadius` were added to the domain and core; the board's P8 and P9 connector points were moved and `mb386/model.glb` rebuilt. Engineer decides: yes.
- M3: while a plug is held the pointer is a plug (`cursor_plug.png`, tools/make_cursors.py), the parts' hover is off, every connector shows a mark drawn through the parts (lit where the plug fits, `ConnectorPick.Fits`; dim elsewhere), and the message line says "Holding <cable>: click a connector, right-click to let go". Kieron, 21 Dec 2026: "change the pointer and highlight connectors only". Engineer decides: no. Not done here: a hover label on each connector while nothing is held, and lighting a connector's own housing, which need each connector drawn as a piece of its own in its part's model (the controller card's two headers are drawn but are part of the card's one mesh).
- M3: AC8's "no frame over 50 ms" is asserted on the cables' main-thread time, not the whole frame, because the software renderer's ordinary frame is about 50 ms (see M3 notes). Engineer decides: yes.
- M3: `FullLoopTest` now has a second test case (a cable level); `make_test_job` limit 90 s unchanged (two runs total 50.6 s). Engineer decides: no.
- M3 (Kieron, 21 Dec 2026: "you cant disconnect the psu-end of psu connectors on a real psu - our disconnect can be done for the data cables tho"): plan R1/R3 amended: the plugs at the supply end of the power leads (P8, P9, the drive lead) are fixed (`fixedSource` in `cables.json`, `Plug.IsFixed`, refused by `Machine.TryUnplug` with `Refusal.PlugFixed`); wrong-way and modular supplies stay out of scope. Only the board end, the hard disk end and the floppy middle plug come out; the ribbons come out at both ends. Engineer decides: no.
- M3 (Kieron's playthrough, 21 Dec 2026): a drop on a connector the plug does not fit is refused with its reason and the plug rests by its own connector (it was put down beside the other block with "put down at the nearest clear spot" in place of the reason, which read as "connected on the side"); a put-down spot's rise must be clear along its whole length (`CableRoom.IsColumnClear`), not only at its end. Engineer decides: yes.

- Kieron, 22 Dec 2026: the ribbons are drawn at the size the routing assumed: `width` 0.009 (was 0.018), clearance is the true half width (`RibbonClearanceShare` removed), so the radius (4.5 mm) and every route are unchanged; the ribbon plug blocks keep their size through the new optional `plugWidth` (0.0234) in `cables.json`. Engineer decides: no.

- Kieron, 22 Dec 2026 (stable layout): cables are no longer laid one among those already laid; all are laid together where they belong (`CableLayout`), unplugged ones reserved, only when the parts fitted change (plan amendment, spec R8). Before: up to 40.2 mm of movement over 26 remove/add sequences; after: 0.0 mm. Also fixed: in the real game the cables were first laid while the job was still offered, with the case hidden, so round no parts (33 part hits). Engineer decides: no.
- A replacement part of another model is not read for its boxes (the job's own parts are what is laid round), and a cable stays wired to the connectors of the part it was wired to. Engineer decides: yes.
- Verifier: cables are wired to the parts present when the shop opens, so a different unit with connectors fitted later counts as connected with no cable. The game offers no such spare today: the only stock item is the video card (no connectors), and the parts box holds only parts taken out of this machine. Engineer decides: yes.
- Spec R3 says the Cable tool has a key "like the other tools": no tool has a key in the code (no input map or button shortcut; the only keys read are Esc, F3, the held-part keys and the part bench's), so none was added; the button has the tooltip "Cable". Engineer decides: no.

## Second playtest, 22 Dec 2026

Highlight by the cable's own shape; straight runs; flat ribbon ends; connector tooltips; the machine-check half of M4. Tests: `CableHighlightFramesTest` (frames), `RibbonEndTest`, `ConnectorTooltipTest`, `UnpluggedCableCheckTests`, `MachineCheckToolTests`, `GridRouterTests`, `CablePiecesTests`, `ConnectorDataTests`.

## Flaky tests

None.

## Engine speed, 22 Dec 2026

CI failed `EngineSpeedTests` (22 s against 20) at 24a6a314: a play had become about twice as slow as on main (32 us against 15 us), 9 us of it the LINQ and lists behind `Motherboard.Feeds` at every boot and 6 us the connectors and drive copies at every shop opening. Loops in `Motherboard`, `ConnectorSpec.MakeAll` and `IConnectorOwner`, and no drive list copied when the case has bays; the limit is unchanged. After the fix, run alone under `make coverage`'s instrumentation a run of the test took 12 s (main 10 s, before 15 s). Run beside the routing suites it takes far longer (38 s on the loaded laptop), and `RoutingTimeTests` fails the same way (18 s against 10). Both timing suites are therefore in one xUnit collection with parallel running off (`tests/Core/TimingSuites.cs`): each is timed on its own, with no other suite taking the cores, also in the whole instrumented suite. No limit changed.

## Session log

- 2026-12-21, worker: M1 done (094a16f core, data and models; ef63ef6 tests and docs).
- 2026-12-21, worker: M2 done (65b9340 router and checker, 245a4e0 tests and time limit, adbb7c8 docs).
- 2026-12-21, worker: M3 done except Kieron's manual routing check (69eb2ce, 86a69ae, 8f110b8, b02f746, 5b872af, docs).
