# Plan: cables (0038, M3)

Spec: ./spec.md

## Context

Today a fitted part counts as connected (`docs/pc-architecture.md`, *connection state*), the Drives stage never fails, and the board has no rails of its own. The code has no connector model, no routing and no threads. The spike (`spike/0038-cables`, local, never merged: `CableRouter`, `CableCheck`, `SpikeCables`, pictures and hit rates under `changes/0038-cables/spike/`) showed the router, the checker and the look work. This plan builds them properly: named numbers, tests, the seams below, and the data.

## Approach

**Connectors are data, the plugged-in fact is the part's, the cable list is the machine's.**

- **Connectors (R1, R2).** Each part's `part.json` gets a `connectors` key (id, kind, and a point named in its `.glb`: a named empty added in its `build.py`, read by `GlbBounds.Point`). Kinds: `p8`, `p9`, `drive-power` (the supply's outlets), `drive-power-molex` (hard disk) and `drive-power-berg` (floppy drive), split on Kieron's decision of 21 Dec 2026 ("split them into separate kinds"), `floppy-ribbon`, `disk-ribbon`. `docs/model-data.md` gets the key. A connector holds a plug or not; the owning part answers it (`IsPluggedIn`), as the power supply already answers its mains plug. No second record of what is fitted where: the cable only says which connectors it joins.
- **Cables (R1).** `data/cables.json` gives each cable type: id, name, plug kinds in order (two or three), radius or width. A machine has the cables its fitted parts' connectors call for; a job lists `machine.unplugged` (cable ids that arrive loose; none for the first job). One lead or ribbon serves two drives through its middle plug.
- **Connected (R2, R5, R6, R13).** `Connection` = fitted and every connector the part needs is plugged. `PowerRule` and the Drives stage read it: a drive with its lead or ribbon off is not found (its own start-up line, machine still starts); the board's rails come from P8/P9 and pass to its slots (`Motherboard`), so the card starves while a drive on its own lead still spins. Faults stay in the part (`FittedPart.Problems`), rails stay per rail, stage order unchanged.
- **Plugging (R3, R4).** A `CablePlug` controller (`src/Controller`) holds the click-one-end-then-a-connector state, with refusals through `SlotFit`-style matching on kind (new `Refusal` values: wrong kind, connector taken, not a connector, empty space; text in `Refusals.Reason`). No cable enters `HandHold` or the bin (core test on call paths).
- **Routing (R7, R8).** Two seams, so the curved look is a switch (Kieron: "in case the curved one is too expensive"):
  - `ICableRouter` (`src/Domain/Cables`): `CableRequest` in, centre line out. Plain data, Godot value types only, so it runs on a worker thread. `GridRouter` (the spike's incremental 3D A*, 5 mm cells, bend cost, bundling, widening search; each cable routed round the parts and cables already laid, which never move) is the straight pair. `SmoothedRouter` wraps it with a larger minimum bend radius, checks the rounded line against the same clearance and falls back to the sharp corner where it fails.
  - `ICableShape` (`src/Game/Cables`): centre line in, mesh out. `BoxRunShape` (spike: about 12 boxes a cable, invisible fatter pick shape on thin leads, within the outline's 16-box cap) and `TubeShape` (a ring swept along the line; a ribbon is a flat strip).
  - Config `routing`: `straight` (GridRouter + BoxRunShape) or `curved` (SmoothedRouter + TubeShape). The default is whichever passes the fps gate in milestone 5.
  - `CableCheck` (`src/Core/Cables`) judges any router's output: overlaps, part hits, out of bounds, smallest gap, lengths. It serves the tests, the machine check and a log line when a cable is laid.
  - **Corner limit (AC7):** the line is sampled about every 6 mm and no two consecutive segments turn more than 30°. `GridRouter` already rounds its 90° corners (the spike's quadratic, six steps) to meet it; `SmoothedRouter` adds a bend radius of at least 3 cable radii (15 mm for a power lead), set at the curved review in milestone 5.
  - **Off the main thread (R8):** `CableLayer` (`src/Controller`) queues requests one at a time (each depends on the cables before it) onto a worker (`Task.Run`), shows the cable when the line comes back, and applies it on the main thread. Routing code holds no node. The worst case is a time limit from the spike's numbers (10 to 67 ms on the main thread for the stress cables); the limit is set from the CI measurement, at least 1.5 times it, in `tests/time_limits.json`.
- **Hint level (R9).** `data/cable_settings.json`: `hintThreshold` (cables when the level is below it; 5), and `routing` (the level is the career's `hintLevel` in `career_settings.json` since 0036 landed, 21 Dec 2026). Read by a typed record in `src/Core/Config` with `System.Text.Json` (a bad key or a level out of range is refused naming the key). The level moved to 0036's `CareerSettings` when 0036 landed; `cable_settings.json` keeps threshold and routing.
- **First job (R11).** Arrives wired; `make test-job` runs at level 10 (no cables) and at a cable level.
- **Machine check and bench (R10).** A new `CableRule : IMachineRule` in `MachineConditions.Standard` reports an unplugged cable as an error at a cable level; `PartReport` gets a `CableFact` list and `PartReportText` a section.
- **Picking and the look (R7).** A cable is a plain `Node3D` of `MeshInstance3D` pieces: no body, area or joint. Hover and click reach it the way they reach every part, through `PartPicker`'s ray test against mesh faces, so the invisible fatter pick shape on a thin lead is one more mesh (no collision shape). "Readable at 640×480" has a number as well as the eye: a frame test counts the pixels each cable covers in the machine view, and each must reach a minimum set from the spike's pictures (about 1 to 2 pixels wide for a power lead, so the count is a floor on run length drawn, not a width).
- **Build or adopt (tech lead verdict, subagent `opus` following `docs/tech-lead.md`, 21 Dec 2026): write the A*, adopt the rest.** Godot's `AStar3D` is an engine object, barred from `src/Domain` and `src/Core` by PCS0005 and ADR 0001 and not runnable under xUnit; it prices edges only, so it cannot charge per bend (the bend cost needs the entry direction in the search state, as the spike's seven-direction state does). A NuGet grid pathfinder (Roy-T.AStar) has no bend cost and, by the tech lead's belief, no release in over two years, so it fails ADR 0006's package check (to be confirmed against NuGet before the build quotes it). The A* (about 200 lines) is written on the BCL's `PriorityQueue` (ADR 0006, step 5). `SmoothedRouter` is not a new router: it is the spike's corner rounding with a radius parameter. `TubeShape` uses Godot's `CSGPolygon3D` in path mode on a `Curve3D`, baked once to a mesh, unless milestone 5 names a measured reason against it. Config through `System.Text.Json`.

## Amendment, 21 Dec 2026: connect or remove, never hold

Kieron: "we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them".
- **The Cable tool (Kieron, 21 Dec 2026: "tool only works with cables, IF there were cables outside the case it would still work, yes you can't disconnect or reconnect with power on").** A new `Tool.Cable` (toolbar button, key, hover label, `cursor_plug.png` cursor), accepted by `ThingKind.Cable` only; the hand and the screwdriver do nothing to a cable, the Cable tool does nothing to a part, a screw or the cover. It does not need the case open: it works on any cable wherever it is. Removing and connecting are both refused with the power on. No hint-level behaviour is added.
- **Controller.** `CablePlug` loses its held state, its drop targets and the put-down logic. It becomes `CableConnect`: `ClickCable(cable)` removes every plug of the cable at once (refused with the power on, with the existing reason); `ClickConnector(connector)` plugs in, at every end, the cable the connector belongs to (the cable of the connector's kind that has no plug in it; none: no change and a message). The machine rule: power off (the cover does not matter: the tool works on any cable).
- **Game.** `CableView` draws a cable only while it is plugged (a removed cable is not drawn); an empty connector shows a mark the player can click; `CablePlace.LooseLift`, `CableView.PutDown`, `ShowHeld`, the held-plug cursor and the loose placement go. `PartPicker` keeps the depth-limited connector pick.
- **Rules.** The board runs only with both P8 and P9 in (the dead-board path); Berg and Molex kinds; the either-hit tooltip rule for P8 and P9 stays.
- **Assumptions** (decided without Kieron; listed in the PR): a click on any part of a cable removes it, a power lead's supply end goes and comes with it; an empty connector shows a small dim mark so it can be clicked; a click on an empty connector no cable belongs to says "no cable goes here"; with the power on a click is refused with "the power must be off" as before; the tool works on a cable wherever it is, so the cover is not part of the rule.
- **`machine.unplugged` is kept** (Kieron, 21 Dec 2026: "keep the job"): a job can start with a cable missing (not drawn, its connectors empty), and the player puts it back with the Cable tool; its core handling and tests stay.
- **M4 and M5 are unchanged:** M4 the machine check and part bench (an unplugged cable is an error), M5 the curved pair and the gate, with the finish; the machine check and bench rows describe a removed cable instead of a loose plug.

## Amendment, 22 Dec 2026: one stable layout

Kieron, 22 Dec 2026: relayout may move all cables if needed, but adding one must not keep changing the layout, and removing and adding it must give the same layout. `CableLayout` (Core) gives the jobs of every cable that belongs on a fitted part, plugged in or not, in the machine's order; `CableView` lays them together from nothing (no cable is "already laid") only when the parts fitted change, and draws the plugged ones. `CableSpace` reads the connectors, part boxes and case bounds once, from the transforms below the turntable, so neither its turn nor a hidden case (job not yet accepted) changes the input. This replaces the laying of one cable among those laid described above.

## Amendment, 22 Dec 2026: the second playtest

Kieron's words are in spec.md under the same date. A hovered cable is highlighted by a material on its own meshes (`CableHighlight`), not by the outline pass's boxes. `GridRouter` straightens the grid path after the search and cuts a plug's exit short of a part; a ribbon asks for a longer exit and `CablePieces` keeps its first and last stretch flat. Connector labels are data (`label`, `spareLabel` in `part.json`). The machine check takes `--hint-level` (`UnpluggedCables`). Step 10's part bench half and M5's curves are deferred.

## Steps

One PR per milestone; each leaves the first job playing at the default level. Plain file moves into 0031's layout come first, in their own commits, for any file a milestone edits.

### Milestone 1: connectors and the plugged-in fact (MVP, no drawing yet)

1. `connectors` key in `part.json` for the power supply, board, hard disk, floppy drive and drive controller card; named connector points added to their `build.py` and the `.glb`s regenerated (`make models-check` through `~/.local/bin/heavy`); `PartCatalogue` reads them; `docs/model-data.md`. (R1)
2. `cables.json`, `CableType`, the machine's cable list from its parts, `machine.unplugged` in the job; `first_job.json` stays fully wired. (R1, R11)
3. Plugged-in fact on the owning part; `Connection` = fitted and plugged; `Chassis`/`Machine` plug and unplug with refusals. (R2, R3 core)
4. Board rails from P8/P9 passed to its slots; `PowerRule` and the Drives stage read the connection: drive not found with its own start-up line, machine still starts. (R5, R6, R13)
5. `cable_settings.json` and its record; at or above the threshold nothing is unplugged-able and a fitted part counts as connected. (R9)

### Milestone 2: the router and the checker

6. `ICableRouter`, `CableRequest`, `LaidCable` (Domain); `GridRouter` and `CableCheck` ported from the spike with named numbers (Core). (R8)
7. Core tests for the router, the checker and the first job's machine plus a second hard disk and a graphics card with two power leads; the corner limit; the worker-thread equivalence; the worst-case time. (R7, R8)

### Milestone 3: the cables in the machine, straight pair

8. `CableLayer`, `CablePlug` (Controller); `BoxRunShape`, the cable nodes with hover labels, pick shapes and the P8/P9 either-hit rule; click plug-then-connector with the refusal shown on screen. (R3, R4, R7) **Amended 21 Dec 2026 (Kieron, after the first playtest failed):** the plug-then-connector click is replaced by click-to-remove and click-to-add (below); the cables are drawn by `CablePieces`/`BoxRunShape` (a piece for each straight stretch, ribbons bending only across their thickness).
9. `src/Game`: the cables of the first job drawn at a cable level, none at level 10; no pick stealing; `make test-job` at both levels. (R9, R11)

### Milestone 4: the machine check and the part bench

10. `CableRule` in the machine check, an error for an unplugged cable at a cable level; `PartReport` lists a part's cables and state. (R10)

### Milestone 5: the curved pair, with its gate

11. `SmoothedRouter` and `TubeShape`, the bend radius set from a review of pictures of the routes; `routing` config. (R7, R8)
12. **Gate:** `make fps` with every cable in place for both pairs, run on the laptop by a session (Kieron's OK for the window first). `curved` becomes the default only at 60 or better; otherwise the default stays `straight` and the curved pair stays behind the switch. (R12)

Each milestone ends with updates to README, `docs/pc-architecture.md` (connection state), `docs/model-data.md` and `docs/shop-data.md` for what it adds.

## Verification

- **Definition of done:** Any code, UI, Data or schema

Local runs are small filtered suites approved by a `po` agent, through `~/.local/bin/heavy`; CI runs the full check. `core` = `dotnet test tests/Core --filter ...`; `engine` = `make test-game FILTER=...` (in-engine tests start at their state with `StartAt.*` and run at `TestClock.Fast`, and repeat no core rule).

| Criteria | Milestone | Test, and what it shows |
|---|---|---|
| AC1 | 1 | core: shipped parts data has the connectors for the board, drives, card and supply; first job's machine lists P8, P9, one drive lead with a middle plug, both ribbons, two or three plugs each |
| AC2 | 1 | core: fitted with lead unplugged, plugged at both ends, plugged at one end only, for leads and both ribbons; plugged-in answered by the owning part; no second fitted-where record (diff review) |
| AC3 | 1, 3 | core: wrong kind (P8 on P9), connector taken, non-connector, empty space each refused with a reason; engine: mouse plugs and unplugs, reason shown on screen |
| AC4 | 1, 3 | core: no call path from a cable into the hand or bin; engine: a click on a cable never opens the hand view |
| AC5 | 1 | core: board with P8/P9 off starves its slots while a drive on its own lead spins; with them on the rails reach the slots; shipped data holds the board's rails |
| AC6 | 1 | core: each drive's lead, then its ribbon, off in turn: machine starts, that drive not found with its own line, others unchanged |
| AC7 | 2, 3, 5 | core: widths (power lead at most 4 mm, ribbon at most 18 mm wide and 1 mm thick), no turn over 30° between samples, for both routers; engine: node between its plugs' connectors with no body or joint, hover label names the cable, a click within a few pixels of a thin lead acts, P8/P9 either hit counts when the label names the one picked; frame test at 640×480 |
| AC8 | 2, 3 | core: route round a wall, second cable beside the first, laid cables unchanged, boxed-in plug gives no route and a reason, same route on a worker thread; checker finds each fault it is built to find and a clean layout clean; first job and the stress machine check clean; worst-case time within its limit; frame test: no frame over 50 ms while a cable is laid |
| AC9 | 1, 3 | core: levels 1 to 10 against the threshold, bad key or level refused naming the key; engine: cables drawn at a cable level, none at the default |
| AC10 | 4 | core: machine check error for an unplugged cable, clean when wired; `make check-machines` exits 0; bench report lists a part's cables and state |
| AC11 | 1, 3 | core: first job's machine all plugged in; `make test-job` ends in payment within `tests/time_limits.json` at level 10 and at a cable level |
| AC12 | 5 | `make fps`, 60 or better in the machine view with every cable in place, for both pairs |
| AC13 | 1 | core: cable faults answered only through the owning part, stages in order, per rail; diff review that no outside code reads a part's fault |

New tests go in `tests/Core/Cables` and `tests/InEngine/Cables`; any new time limit gets an entry and its measurement in `tests/time_limits.json`.

## Risks

- Large: five PRs. The part models change (named connector points, regenerated `.glb`s): 0039 also redraws parts, so milestone 1 reads 0039's state first and keeps the connector empties in each `build.py` apart from its drawing code.
- Cables take pick area from the parts (the spike: the motherboard kept 77% to 91% of its area). Milestone 3 tests that a part's pick area is not lowered below a set share and that cables take no click from a part's own connector.
- Tubes cost frame rate; the curved pair is a switch and ships by default only after the milestone 5 gate. The straight pair is the fallback and the test reference.
- A worker thread is new to this repo. The router holds no node and `CableLayer` applies results on the main thread; the equivalence test (same route on a worker as on the main thread) guards it.
- Hint level: `cable_settings.json` holds the level until 0036 M4 builds `CareerSettings`; two places must not both hold it, so the move is part of whichever lands second.
- Architecture decision needed: the first worker thread (no ADR). Tech lead verdict: no ADR now, rules recorded here. The worker stays inside `CableLayer` (`src/Controller`): request and result are immutable value records; one request at a time; results are applied on the main thread only; no Godot node or engine object is touched off the main thread; a pending result is dropped when the machine changes. A second area needing a thread gets an ADR first. ADR 0001: no trigger met (no Godot type added), provided the routing tests keep `make test` inside its limit. ADR 0004's trigger "a second device on one kind of connection" is met in part, since a lead or ribbon serves two drives through its middle plug: the plan follows ADR 0004 rules 1 and 3 (no branching on a part's kind; plugs match by connector kind) and adds no `IIdeDevice` until the migration change.

## Descopes

- **Amended 21 Dec 2026 (Kieron):** holding, dropping, floating plug ends, the "Holding" line, the drop messages and the wrong-way symptoms are dropped from this change (see build.md, Descope: needs approval).

- Human check: look at the frame test's picture of the cables at 640×480 (attached to the code PR) and judge whether they are readable, for both pairs, because "readable" is a judgement of the look that no test can make. Approved: Kieron, 21 Dec 2026 (spec: "chose 'numbers plus your eye' for the cable look").
