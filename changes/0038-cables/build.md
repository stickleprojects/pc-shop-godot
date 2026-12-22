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

- **Status:** done, 22 Dec 2026 (played twice in a real window that day, by a session and by Kieron; their findings fixed). Reopened before that (Kieron's playtest of 21 Dec 2026 failed, twelve findings; he then set a new scope: "we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them"). **New scope:** a new Cable tool on the toolbar (Kieron: "tool only works with cables, IF there were cables outside the case it would still work, yes you can't disconnect or reconnect with power on") connects or removes cables, and a cable is connected or removed, never held: click a plugged cable and it vanishes whole; click an empty connector and its cable appears, plugged in at every end. Kept: the cables, the both-rails rule (P8 and P9 both needed, else the machine is dead), the Berg/Molex kinds, off-white ribbons, the plugged-in routing, no cable through a part or the case, the fixed supply ends, the power-on refusal. Order of work: 1 the paperwork, 2 remove the held-plug machinery, 3 the click rules and the both-rails rule (core, failing tests first), 4 the findings that still apply (ribbon shapes, the lead through the hard disk and the case, colours), 5 scenario mouse tests from `playtest-plan.md`, then the player's real-window play with a screenshot per row.
- **Descope: needs approval** (Kieron to approve each; these were in the spec and are no longer delivered):
  - R3 / AC3: plug-then-connector holding, dropping on a connector, a part or space, and the refusals of those drops (wrong kind on a drop, connector taken, not a connector, nothing to plug it in to).
  - The "Holding <cable>" message line, the held plug's yellow colour and cursor, and the put-down messages.
  - A plug left loose or floating (`CablePlace.LooseLift`). (The job key `machine.unplugged` is KEPT, Kieron, 21 Dec 2026: "keep the job": a job can start with a cable missing and the player puts it back with the Cable tool.)
  - A click on a cable with the hand: the hand no longer acts on cables; the Cable tool does.
  - The wrong-way-round mistakes were already future work (spec, Out of scope).
  - R7, curved routes (M5's curved pair): deferred. Kieron, 22 Dec 2026: "straighten the steps for now, curves later".
  - R10 / AC10, the part bench listing a part's cables and state: deferred. Kieron, 22 Dec 2026: "m4 needs to report missing cable as an error, part bench can come later".
- **Goal:** the cables are drawn and plugged by mouse at a cable level; none at level 10.
- **Plan steps:** 8–9
- **Acceptance criteria:** AC3, AC4, AC7 (engine, frame test), AC8 (frame test, no frame over 50 ms), AC9 (engine), AC11
- **Demo:** `make play` at a cable level shows the cables; click one end, then a connector; refusals show their reason
- **Done when:**
  - `make lint`
  - `make test-game FILTER=Cables` (through `~/.local/bin/heavy`)
  - the frame tests for the cables (`make frames`, through `~/.local/bin/heavy`)
  - `make test-job` at level 10 and at a cable level
  - **the cable-level mouse test** (Kieron, 21 Dec 2026; in `make test-game FILTER=Cables`): on the first job at a cable level, through the real input at `TestClock.Fast` from `StartAt.*`, every cable (P8, P9, the drive lead, both ribbons) unplugged by a click on a plug and plugged back by a click on its connector, P8 and P9 in both orders, with `CableCheck` clean and every cable laid after each step; each connector picked on its own (its hover label names it); the wrong-kind and power-on refusals show their reason; the hand-back checklist fully ticked at the end
  - **manual check of the routing (Kieron plays it himself):** a live playthrough of `make play` at a cable level, on the first job and on the stress machine (second hard disk, graphics card with two leads). He zooms in and orbits to check that each cable reaches both its endpoints, and that none passes through another cable or through a component or out of the case. Pictures are not enough for this. The session tells him when it is ready and which command to run; he says whether it is correct (his OK for the window first, and the CPU quiet marker while he plays)
- **Notes:** the frame test's picture is for Kieron's by-eye check of the look (plan, Descopes); attach it to the PR. The routing check is the playthrough above, not the picture.
- **Commits:** 69eb2ce (core plug rules, layer, laying), 86a69ae (plug blocks, order retries, binding), 8f110b8 (board plug points face sideways), b02f746 (CableView, CableMouse, bench wiring), 5b872af (in-engine and frame tests, first job at a cable level), plus the docs commit.
- **Tests run:** `make lint` clean; core `--filter Cables` 49 passed; `make test-game FILTER=Cables` 11 passed, 1 frame test skipped headless (it runs under `make frames`); the two cable frame tests under xvfb 2 passed (`reports/frames/cables_start.png`, `cables_above.png`, `cables_side.png`: for Kieron's by-eye look at 640 by 480); `make test-job` 2 passed (level 10 and a cable level, 25 s each, total 50.6 s inside the 90 s limit). Not run: full `make test` or `make check` (build.md: once at the end).
- **Notes:**
  - Design: a changed cable gets a straight placeholder at once and its route when the worker returns (`CableLayer`: one `Task.Run` worker, one request at a time, build and apply on the main thread). Routing is in the turntable-local frame, so turning the case changes nothing. Loose plugs hang `LooseLift` out of `Plug.Home`.
  - Real machine: the supply's four outlets stand 6 to 12 mm apart, closer than the room two cables need beside each other, so with the M2 router only the first lead was laid. Fixes: (1) ends within `GridRouter.PlugBlockReach` (16 mm, was 2 mm `SameEndTolerance`) share clearance near the start (router and `CableCheck` use the one constant); (2) `CableLaying` tries up to 12 orders (each failed cable first) and keeps the best; (3) the board's P8 and P9 points moved to the inner side of their blocks, facing the board's middle (the second block lies wholly under the supply, so a plug facing up had no way out). All five cables of the first job lay clean (min gap 7.1 mm; `CableCheck` clean).
  - The pick-area share is measured on a grid in three views: every part keeps at least half of its samples (the ISA socket row, which a ribbon crosses, 61 per cent at worst; the board 77 to 91 in the spike).
  - AC8 on the frame test: the software renderer of CI and of these runs takes about 50 ms for an ordinary frame by itself (155 ms with the cover off and no cables), so a whole-frame limit says nothing about cables there. The test asserts the cables' own main-thread time (`CableView.LongestMainThread`: placeholders, request, apply; measured at most about 10 ms, 50 ms limit) and reports the slowest whole frame in its message; the real frame rate is for Kieron's playthrough (fps is on screen).
  - The stress machine in the in-engine test uses the real first-job parts plus phantom parts: a second hard disk (the first disk's boxes one bay down) with its lead from a spare outlet and its ribbon from the controller header, and a graphics card (the controller card's boxes one slot over) with two leads from the supply. The shipped graphics card has no connectors yet, so its two leads are phantom.
  - Cables are drawn only with the cover off (`CableView.Root.Visible`); a held plug is let go when the cover goes on.
  - **Kieron's playthrough, 21 Dec 2026** (hint level 1). Why the tests missed it: the in-engine plug-back searched eight views and an 8-pixel ring for a pixel where the old drop happened to work, instead of clicking where the player aims; and the routing tests laid only the plugged layout (and `CableCheck` judges only the cables that were laid, so an unrouted cable drawn as a straight line passed). What was wrong, and the tests:
    - "Can't plug in P9" ("that is not a connector"): the drop judged connectors by their distance from the first surface the ray met, within 12 mm; the P9 point is in the middle of the inner side of a 40 mm block, so a click on the face the player sees (about 21 mm away), or on the P8 lead or plug in front of it, missed it. Fix: `ConnectorPick.FromRay` (the distance from the click's ray) and `Reach` 22 mm (half the block, plus 2 mm); `CableMouse` asks for a connector before deciding the drop hit a part. Tests: `ConnectorPickTests` (the block's face, the ray distance); `CableMouseTest` now clicks the connector where it is drawn (`CableHelpers.PointAtConnector`).
    - A ribbon or lead through the parts after it was pulled (the floppy ribbon through the controller card; "goes from the PSU": it was the straight line from its controller end hanging inside the supply), and no route after a replug: a loose plug hung 3 cm straight out of its connector, inside the supply or the drive cage, so no route was found even laying every cable again and the view drew a straight line (Kieron's `godot.log`: "no route ... drawn as a straight line" for the drive lead and both ribbons). Fix: `CableRoom`: a loose plug hangs straight out only where it and its lead's start are clear of the parts and of the other connectors' runs, else along the axis nearest its cable's other ends; the router refuses a plug whose run out crosses a laid lead, so the laying tries another order. Test: `FirstJobLayoutTests` on the real first-job layout (`first_job_layout.json`, written from the shipped `.glb` files by `tools/cable_layout/src/first_job_layout.py`; run it again when a first-job model changes): each cable runs between the right parts, and every plug of every cable pulled and put back lays every cable clean.
    - The checklist ticking nothing: no cable fault in core; at a cable level the hand back ticks as at level 10 (`HandBackAtCableLevelTests`). "Card secure" is the graphics card's bracket screw. Most likely P9 could not be plugged back, so the machine could not boot (picture and boot unticked); the marks change only at a Hand back press.
    - Where a pulled plug goes (Kieron, 21 Dec 2026: "when a wire is connected from either end - reroute the whole thing so we dont care where its currently hanging, route it from the connected end to where we let the user drop it, if they unplug a connector then yes let it drop somewhere safe, if they unplug both ends we could hide the wire if thats easier and put it in the parts bin? up to you"). A plug let go of on a part is put down there (`CableView.PutDown`), or at the nearest spot with room (`CableRoom.NearestClear`, within 10 cm), said on the message line, and its cable is laid again from its plugged end to it; let go of over nothing (outside the machine) it rests beside its own connector (`CablePlace`, the room rules above). With both ends out the cable stays shown, resting beside its connectors, and is plugged back from there: not hidden and not put in the bin (R4: a cable never goes to the hand view or the bin; a bin would need a spec change). Kieron's decision and the engineer's ("up to you"). Engineer decides: no. Core tests: `FirstJobLayoutTests` (put down in the open, put down inside the supply, every plug out). The layout file's boxes are one per mesh, as Godot's `GetAabb` gives them (checked against a dump from the game: same connectors and bounds, boxes within a millimetre).
    - P8 pulled at its supply end found no route in the game ("the goal is inside a laid cable's clearance"), though the layout file's state laid clean. Cause, in core: the laying did not keep a plug's run out clear for a cable not yet laid, so P9 was laid across the run out of P8's board plug, and laid first P8 closed the supply's other exits; whether a lead brushed a run out depended on where the grid cells fell, and Godot's boxes differ from the file's by a fraction of a millimetre. Not the view's flow: the view fed the router the same jobs as the core test, and a direct lay of the game's state failed the same way. Fix: `CableLaying` lays each cable among the runs out of the plugs of the cables still to lay, as if laid. Test: `FirstJobLayoutTests.P8_pulled_at_the_supply_in_the_game_s_own_state_is_laid_clean` (the game's state, `tests/Core/Cables/p8_pulled_in_game.txt`; fails before the fix).
    - The interactions the cable-level mouse test plays with the mouse in the game's own scene (interaction -> test):
      - each plug of each of the five cables clicked with the hand, let go of over the empty bench, then clicked and put back on its own connector, every cable laid and checking clean after each step -> `CableLevelMouseTest.Every_plug_of_every_cable_pulled_out_and_put_back_by_the_mouse_leaves_every_cable_laid_clean`
      - a plug clicked with the power on: not pulled, the message line says why -> `CableLevelMouseTest.With_the_power_on_a_plug_is_not_pulled_and_the_message_line_says_why`
      - the job fixed with P9 and P8 pulled and put back by the mouse, the cover closed and handed back: every item ticked -> `CableLevelMouseTest.The_job_fixed_with_the_cables_pulled_and_put_back_and_closed_is_handed_back_with_every_item_ticked`
    - Follow-up changes, out of 0038 (Kieron agreed, 21 Dec 2026: "agree with the 2 out of scope items"): a bracket screw for the drive controller card, which has none by design since 0026 (its `build.py`: "the card has no screw point: it cannot be taken out"); and the floppy drive's light, a fixed bright-green box in its model since 0026 with nothing driving it, which should be off without power.
- **Playthrough checklist for Kieron** (needs your OK for the window and the CPU quiet marker while you play):
  1. Set `"hintLevel": 1` in `src/Game/data/cable_settings.json` (shipped 10; below the threshold 5 means cables) and run `make play JOB=src/Game/data/first_job.json`. Put the file back afterwards.
  2. Take the cover off. Five cables should show (P8, P9, drive power, floppy ribbon, disk ribbon). Zoom in and orbit: each reaches a plug at both ends and none passes through another cable, a part or the case.
  3. P8 and P9 both orders: click the board end of P8 (it is picked up, yellow), click empty bench (it hangs by its connector), then the same for P9; plug back P8 then P9; then pull both out again and plug back P9 then P8. Each time both end on their blocks and nothing crosses.
  4. Refusals: drop a held plug on a connector of another kind, or with the power on: the message line says why. Right click lets go of a held plug.
  5. A click on a cable never opens the close view; parts around the cables are still clickable and hover names them.
  6. The stress machine (second hard disk, graphics card with two leads) has no job file of its own yet; the in-engine test covers it with phantom parts. Say if you want a job file for it.

### M4. The machine check and the part bench

- **Amended 21 Dec 2026:** holds what it held (an unplugged, that is removed, cable is a machine-check error; the part bench lists a part's cables and state). Not started.

- **Status:** the machine-check half done (22 Dec 2026: `UnpluggedCables`, `MachineCheck --hint-level`, `make check-machines` at level 1); the part bench half deferred (see the descope list)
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

- **Amended 21 Dec 2026:** holds what it held (the curved pair, the gate, `make fps`, the one full `make check`, the verifier, the PR text with its `## Assumptions`). The curved pair and its gate are deferred (see the descope list). `make fps` with every cable in (AC12) is still to run, on the laptop with Kieron's OK for the window.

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

## Second playtest, 22 Dec 2026

Highlight by the cable's own shape; straight runs; flat ribbon ends; connector tooltips; the machine-check half of M4. Tests: `CableHighlightFramesTest` (frames), `RibbonEndTest`, `ConnectorTooltipTest`, `UnpluggedCableCheckTests`, `MachineCheckToolTests`, `GridRouterTests`, `CablePiecesTests`, `ConnectorDataTests`.

## Flaky tests

None.

## Session log

- 2026-12-21, worker: M1 done (094a16f core, data and models; ef63ef6 tests and docs).
- 2026-12-21, worker: M2 done (65b9340 router and checker, 245a4e0 tests and time limit, adbb7c8 docs).
- 2026-12-21, worker: M3 done except Kieron's manual routing check (69eb2ce, 86a69ae, 8f110b8, b02f746, 5b872af, docs).
