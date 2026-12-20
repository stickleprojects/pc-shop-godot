# Plan: the case owns what is inside it

Spec: ./spec.md

## Approach

The machine stays the facade the game calls (`Machine`, `Shop`), and the state moves to the owner the
spec names. Each owner has an interface in `src/Domain` and one class in `src/Core` (ADR 0004):

| Interface (Domain) | Class (Core) | Area | Holds, from step |
|---|---|---|---|
| `IChassis` | `Chassis` (the case) | `Chassis` | cover, cover and bracket screw states (1), on-switch (2), power supply, drives, motherboard (2, 3) |
| `IPowerSupply` | `PowerSupply` | `Boot` | mains inlet, plugged in or not (2) |
| `IMotherboard` | `Motherboard` | `Parts` | CPU and memory sockets, ISA connectors, POST and its start-up delay (3) |
| `IIsaCard` | `Card`, `DriveControllerCard` | `Parts` | a card's POST answer and whether it looks burnt (3) |

The class is `Chassis` because `Case` is a C# keyword (CA1716). The `Chassis` class is the chassis itself, `CaseModel` is the existing data about it, and the cover is a
separate thing the chassis holds; nothing existing is renamed (R17).

- **A screw is recorded once:** the `ScrewState` itself, held by the case. `ScrewView` wraps the case's
  object, so the view and the rule cannot differ. `SlotState`, `Machine.TryScrew`/`TryUnscrew` and
  `CaseClosure` go.
- **Bracket screws are keyed by connector point.** Step 1 registers the graphics card's one. 0036
  registers the drive controller's with the same call.
- **Cover screw points, cover travel and the hold time** still come from the models and the project
  setting. The game passes them to `Shop.Open`; nothing is copied into data.
- **No bypass:** the slot's seat and remove are not public. `Machine.TryPull(connector, ...)` and
  `TryFit(connector, ...)` are the only way, with the cover, power and screw guards.
- **A facade only forwards.** `Machine` keeps no state of its own that an owner holds.
- **Build or adopt:** only game rules are written. The job's `machine` block gets a typed
  `MachineConfig` read by `System.Text.Json` (ADR 0006; 0035's `impact.md` names this change for it).
  Nothing is written that a library does.

Paths below use the layout after 0031 PR 2 (`src/Game`, `tests/InEngine`, area `Chassis`).

## Checked against the architecture of 20 Dec

`docs/pc-architecture.md` (*Power and start-up*) and `docs/project-structure.md` (PR #205) are newer than
this plan. Step 1 stands as written, except that it waits for #206 (the tray moves to `Workbench`).
Steps 2 and 3 are amended below, each change with its reason. Step 2's "unplugging while on switches
off" stands, and the latching switch of a real machine is tech debt (issue #207). Kieron, 20 Dec 2026:
"suggest (b), we arent modelling a wall switch and the power cable is automatic for now, list as a
techdebt to address later". So plugging back in does not start the machine until the switch is pressed.

Out of this change (M4): rail limits, the trip latch, the board passing rails to slots, the speaker as a
part, `IPowerSource` and `IPowerLoad`. Nothing here stores that a part is powered: `HasPower` is worked out
when asked.

## Steps

The build starts after 0031 PR 2 merges. One PR per step; each leaves the first job playing. In each,
plain moves of the old files it edits come first, in commits of their own (`Machine`, the slot and the
screws at least, R19). A file 0031 has already moved stays where it is.

### Step 1: the case owns the cover and its screws

1. `IChassis`, `Chassis`: cover (`CoverState.Drag` becomes `internal`, the case's `DragCover` passes the
   lock), cover screws, bracket screws; `CoverLocked`, `Reach()`, `AllScrewsIn`, and `Secure(connector)`,
   which answers `Refusal.NotScrewedIn` ("that's not screwed in").
2. `Machine` takes the chassis. `coverOff` goes from `Machine`, `CardCarry` and `CardGuard`; `Slot`
   becomes private with a read-only `CardIn(connector)`. `IsaSlot` loses `SlotState`. `CardCarry` puts a
   refused card back through `TryFit`; if that refuses too it goes to the box.
3. `HandBackFacts` reads cover, screws and card security from the machine.
4. `src/Game`: `Bench`, `CoverView`, `ScrewView`, `CardView`, `TicketPanel`, `Hud` show what the case
   answers; the scene's screw count and `CaseClosureNow` go.
5. Core and in-engine tests follow; `StartAt` works on the case. README and `docs/pc-architecture.md`:
   the ownership table, the three steps, the three step 1 rules.

### Step 2: the power supply supplies power, switched from the case

1. `MachineConfig` in `src/Core/Config`, with the check-and-map step, replacing the key-by-key reading
   of `machine` in `ShopData` (its own commit, same behaviour, errors still name the key). Then the
   required key `machine.mainsPluggedIn`; `data/`, test fixtures and `docs/shop-data.md` updated.
2. `IPowerSupply`, `PowerSupply`: `PlugIn`, `Unplug`, `HasPower`. The case holds the supply and the
   switch: switching on without mains changes nothing, unplugging while on switches off. In a job that
   starts plugged in, the last screw going in plugs a pulled cable back. AC15's tests also show that
   unplugging while on leaves the switch off, and that plugging back runs no POST until it is pressed.
3. `src/Game`, grouped by physical part (the project structure's *Still to move*; plain moves first):
   - `PowerSwitch` moves to `Game.Chassis` and only flips the case switch.
   - A small node in `Game.Boot` passes time to the machine (`Machine.Advance`), not the switch.
   - A small node in `Game.Bios` plays POST's beep; there is no speaker part yet.
   - `MonitorView` and the monitor light move to a new `Game.Peripherals` (with its rows and folders),
     and the monitor follows the machine itself. The disk LED's clock comes out of `MonitorView`.
4. `src/Game`: a click with the hand on the coiled cable plugs it in; a click on the plug at the back
   unplugs it. `assets/props/power-cable/build.py` also exports `plugged.glb`; the power supply's
   `build.py` gets the point it sits on. The monitor blanks when power goes by any route.
5. Core and in-engine tests; README and docs: mains in data, no power without mains.

### Step 3: the motherboard owns the ISA connectors and POST

1. `StageAnswer` and `PostStage` move to `Domain.Bios` (plain moves; `IPart` is in Domain already). `IIsaCard`;
   `DriveControllerCard` answers no stage, made where cards are made. `CardCarry` and `RestPlace` hold
   `IIsaCard`, so there is no switch on a kind (ADR 0004).
2. `IMotherboard`, `Motherboard`: built from the job's board: sockets and every `isa` connector of its
   part data, with the card in each. POST, the start-up delay and its results move here;
   `PowerOnChecks` asks the board. `Machine` forwards the results and the `Checked` event only.
3. Drives (hard disks and floppy drives) move to the case.
4. `src/Game` passes the graphics card's connector point to the card operations. Tests follow; docs give
   POST to the motherboard.

## Plan amendment (21 Dec 2026): the model asks nothing of the chassis

Reason: Kieron's ruling, "a chassis can have zero mobo and zero anything", and later "loader needs to be adjusted to match these rules too". No constraint such as "exactly one hard disk" may be built into the game; a job file or the shipped job may be required to have parts, the model may not. What changes from the plan above:

- `Chassis` takes a null or empty power supply, motherboard, hard disks and floppy drives (`IChassis.PowerSupply` and `.Motherboard` are nullable). No supply: no power. No board: no connectors, no POST, no picture; `Machine` answers false or null and refuses a card with the new `Refusal.NoMotherboard`. No disk: POST starts from nothing (as before). The ownership table and AC17 to AC20 stand.
- The loader (`ShopData`) loads a job with any of these parts left out: its "has none" and "no drive" errors, the no-memory error and the disk line's "exactly one" are gone (the disk line is optional without a disk). At most one power supply, motherboard and graphics card is still the rule, as a loader error naming the part (the game builds one of each); a power supply with no fan has a fan that never turns, and a machine with no fan is silent (`FanModel.None`).
- `src/Game`: the bench scene is drawn around one card, so `MachineAssembly.Place` refuses a job with no graphics card, naming the case. Drawing a bare machine is a later change.
- Tests: the six invalid fixtures that asserted the old refusals are now loading fixtures (`tests/Core/Fixtures/shop/bare`); `BareChassisTests` builds chassis with none and with some of the parts.
- The machine check (0027) is unchanged: it asks no part to be present, and the shipped job stays complete.

## Verification

- **Definition of done:** Any code, UI, Data or schema

Local runs are the small filtered suites, approved by a `po` agent, through `~/.local/bin/heavy`; CI
runs the full check on each PR. `core` = `dotnet test tests/Core`, `engine` = `make test-game FILTER=...`;
both exit 0.

| Criteria | Step | Test or command, and what it shows |
|---|---|---|
| AC1, AC2 (R1) | 1 | core `ChassisTests`: locked with one and several screws, free with none; screws listed; bracket screw does not lock |
| AC3 (R2) | 1 | core: reach refused with the cover on; a reflection test finds no `coverOff` parameter in Core |
| AC4 (R3) | 1 | core: seat, screw, "that's not screwed in" when out, with the words; the slot has no screwed member |
| AC5 (R3) | 1 | engine: screw the bracket screw out and in with the mouse; the view's state is the case's object |
| AC6 (R4) | 1, 3 | core: reflection fails on a public `Machine.Slot` or public seat/remove; `CardCarry` refused with the cover on |
| AC7 (R5) | 1 | core: seated, unscrewed, powered card boots |
| AC8 (R6) | 1 | engine: the cover's lock follows the screws through the views; `make test-job` |
| AC9 (R7) | 2 | core `PowerSupplyTests`: no power unless plugged in |
| AC10 (R8) | 2 | core: value read into `MachineConfig`; `first_job.json` true; false starts without mains; missing or wrong type refused naming the key |
| AC11 (R9) | 2 | core: switch does nothing without mains; no power, fan, picture or POST |
| AC12 (R9) | 2 | engine: unplugged, click the switch: no lamps, whirr or screen |
| AC13 (R10) | 2 | core: all but one screw in: still out; the last (bracket too): plugged. Not in a starts-unplugged job |
| AC14 (R8, R11) | 2 | engine: starts coiled; click plugs it in; power on reaches POST |
| AC15 (R12) | 2 | core: unplug after plug; switched off with cable in, the card can be pulled. engine: click unplugs, screen blanks |
| AC16 (R13) | 2 | core: same hand-back result plugged or not |
| AC17 (R14) | 3 | core `MotherboardTests`: connectors, CPU and memory sockets, POST only with power; reflection: `Machine` has no connector or POST order |
| AC18 (R15) | 3 | core: the case holds the drives; `Machine` has none of its own |
| AC19 (R16) | 3 | `make test-job`; `make check-docs` |
| AC20 (R17) | 3 | core test reads README and `docs/pc-architecture.md` for the table, steps, setting and four rules; `make check-docs` |
| AC21, AC22 (R17, R18) | each | review of the diff (product owner decision) |
| AC23 | 3 | `make check` in CI, coverage 90% lines and 80% branches |
| AC24 (R19) | each | review of the diff against the table above; `NamespaceTests` and `ReferenceDirectionTests` pass |

## Risks

- **Architecture decision needed:** a second card goes on the ISA connectors; is that the parts
  migration of ADR 0004? (ADR 0004, trigger: a second kind of card / device on one connection.)
  Decision: keep the ADR's direction and add only what step 3 uses, `IIsaCard` with two classes. No
  `IsaCard` base class (nothing to share yet) and no other interface for cards. The rest of the
  migration stays its own change. To be confirmed by the product owner on this PR.
- **R10's trigger is the last screw going in,** as AC13 says. A cable pulled with every screw already
  in stays out until a screw comes out and goes back, or the player clicks it in.
- **The drive controller's bracket screw is not added here** (R18); it is 0036's, on the same call.
- **Frame images:** a plugged-in start takes the coil off the bench, so frame references that show it
  change. They are regenerated from CI, never a local GPU.
- **New error wording** from `System.Text.Json` for `machine`: the fixtures assert the key is named. If
  a message gets clearly worse, record it in ADR 0006 (0035 asks for this).
- **Art:** the plugged cable is checked by rendering it and comparing with the game before the PR.
- **0031 PR 4** moves the same root files; whichever merges second resolves moves only.

## Descopes

None.
