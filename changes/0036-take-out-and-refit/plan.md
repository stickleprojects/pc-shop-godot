# Plan: take parts out and refit them (0036, M3)

Spec: ./spec.md

## Context

The player can lift only the graphics card. Spec 0036 asks for every major part to come out and go back by hand, from a parts bin shown as a list, through one general mechanism, with hints at a 1 to 10 level. 0032 is done: the chassis owns the cover, screws, switch, power supply and drives; the motherboard owns the ISA connectors and POST. This change builds on those owners and adds no second record (R14).

## Approach

**One general mechanism, proved first on the drive controller card (the spec's first playable step), then widened.** Today `CardCarry`, `Machine.TryPull/TryFit` and `CardDrop.Choose` are specific to one ISA card and one slot. They become a part-agnostic carry and a place-based take-out/fit.

- **Identity (R1, R2, AC16).** `IPart` (Domain, an empty marker today) gets a hidden `UnitId`. Each unit class (`Card`, `DriveControllerCard`, `HardDisk`, `FloppyDrive`, `PowerSupply`, `Motherboard`, new `DriveCage`, `Chassis`) takes one at construction from a `UnitIds` allocator (counter, injectable, so tests are deterministic). The id sits on the object, so faults go with it. A `PartName` presenter (Presentation) gives the player's text by place and kind ("the card in slot 1"), never the id. `PartsBox` and the carry hold the `IPart` and find it by id, not by index.
- **Places and kinds (R3).** `Chassis` and `Motherboard` already know their slots. A `Place` (kind of slot + its connector or slot point) is read from them, and a drop calls `SlotFit` with the target's kind. Parts' data gives each part `Fits`; the refusal text comes from `SlotFit.Refusal`. No new fit rule is written.
- **What holds a part (R5, R6, R9, R14).** The chassis already owns `ScrewState` (bracket screws keyed by connector). Power supply, cage, each drive and the motherboard register their screws through the same `AddBracketScrew`-style call, keyed by place; screw counts come from the parts' data (`docs/model-data.md` and `docs/shop-data.md` get the new key). "Held by another part" is a rule on the chassis: a place lists the places that must be empty first, listed in data. For now the motherboard is blocked by every other part still fitted (cards, cage, drives, supply), which is simple and safe: really it is held by its cables and by physical access (cards, heat pump in the way, perhaps not the cage), and 0038 (cables) refines it (Kieron, 21 Dec 2026: "we can leave it as simple blocked by all for now"). A drive cage is never blocked by its disk: a disk fitted in the cage travels with it (R9), and the disk can also come out first once its own screws are out. A card is blocked by nothing but its screw. `Chassis.TakeOut(place)` and `Chassis.Fit(place, part)` are the only way in or out, and refuse with a `Refusal` (cover on, power on, held, wrong kind, part in the way). `Machine.TryPull/TryFit` forward to them.
- **The bin (R10, R16 to R18).** `PartsBox` becomes the bin: many parts, any size, each with a "was in" label. A `BinList` presenter (Presentation) builds the rows (one row per part, one counted row for loose screws). `PartsBoxView` and `BinPanel` already show a box and a panel; the panel gets the rows. The empty desk is a `Place` of kind `case`.
- **Missing parts (R12, R13).** `Motherboard`/`PowerOnChecks` already answer for missing drives and board; the chassis with no supply is already "no power" (0032 amendment). Hand back adds a "part fitted and held" fact per part, answered with the existing "left undone" replies (`HandBackFacts`).
- **Hints (R19, R20).** `CareerSettings` is a typed record in `src/Core/Config` read by `System.Text.Json` from `data/career_settings.json` (ADR 0006: nothing hand-parsed). A `Hints` presenter gives each hint with its lowest level.
- **Build or adopt.** Only game rules are written. JSON through `System.Text.Json`, the fit rule through the existing `SlotFit`, the screws through the existing `ScrewState`; no library is hand-built.

## Steps

One PR per milestone; each leaves the first job playing.

Plain file moves into 0031's layout come first, in their own commits, for files a milestone edits (`CardCarry`, `PartsBox` stay in `Core/Parts`, `HandView`/`PartPicker` in `Game/Workbench`).

### Milestone 1: the drive controller card out and back, through the general mechanism (MVP)

1. `UnitId`, `UnitIds`; `IPart` carries it; `Card`/`DriveControllerCard` get ids; `PartName` text. (R1, R2)
2. `Place` and the chassis take-out/fit, generalising `Machine.TryPull/TryFit`; the drop asks the target's kind through `SlotFit`. (R3)
3. `PartCarry` replaces `CardCarry` (same guards, any `IPart`); the bin holds many parts. (R10)
4. The drive controller card's bracket screw registered in `Shop` (as the graphics card's is); `HandBackFacts` knows the card is missing or loose; a missing controller card drops its start-up line, the others unchanged. (R4 card, R5, R7, R12, R13 for the card)
4a. The graphics card moves onto the same place-based mechanism (it is today's special case), so R4 holds for it too.
5. `src/Game`: the picker lifts the controller card; the bin panel lists it. In-engine: mouse takes the card out (screw first), refuses with power on, puts it back.

### Milestone 2: drives and the cage

6. Screws for the cage and each drive (data and chassis). Cage out with its disk in it, or disk first, then cage. (R6, R9)
7. A missing drive drops its start-up line; hand back refuses a missing or loose drive. (R12, R13)
8. `src/Game`: pick and refit hard disk, floppy and cage; turn the held part on X, Y and Z (R8, the existing `HandView` turn, kept on drop).

### Milestone 3: power supply, motherboard, case, and rebuilding from the bin

9. Screws and "in the way" for supply and board. Dead machine with either missing. CPU, memory, fan refused with a reason. (R6, R11, R12)
10. The empty desk is a slot for a case; nothing fits before the case. Whole machine rebuilt from the bin; a job file can start taken apart. (R17 to R19 fit part, R21)
11. `src/Game`: pick the supply, board and case; bin list panel with row labels ("hard disk (was in drive bay 1)").

### Milestone 4: hints and the career setting

12. `CareerSettings` and its file; `Hints` by level 1 to 10; refusal reasons at every level. (R19, R20)
13. `src/Game`: highlight the held part's slots, sort and grey the bin list, filter it on hover of an empty slot, at the level.

Each milestone ends with README and `docs/pc-architecture.md`, `docs/shop-data.md`, `docs/model-data.md` updates for what it adds.

## Verification

- **Definition of done:** Any code, UI, Data or schema

Local runs are small filtered suites approved by a `po` agent, through `~/.local/bin/heavy`; CI runs the full check. `core` = `dotnet test tests/Core --filter ...`; `engine` = `make test-game FILTER=...` (in-engine tests start at their state with `StartAt.*` and run at `TestClock.Fast`, repeat no core rule).

| Criteria | Milestone | Test, and what it shows |
|---|---|---|
| AC1, AC2, AC16 | 1 | core `UnitIdTests`, `PartNameTests`, round-trip of a part's saved shape: ids differ, faults follow the id, text has place and kind and no id |
| AC3 | 1 | core `SlotFit` by kind matrix; engine: card dropped on a drive bay shows the reason |
| AC12 (card) | 1 | core: controller card out, its start-up line missing and the others unchanged |
| AC5, AC7 (card) | 1 | core: card refused while its screw is in, taken out once undone; refused with the power on, fitting with the power on refused too, allowed off, each with a reason |
| AC4, AC5, AC7, AC10 (cards) | 1 | engine: mouse takes the controller card and the graphics card out with the screwdriver, refusal shown with the power on, appears in the bin, goes back |
| AC13 (card), AC14 | 1 | core hand back with the card missing, then loose; core test that the places are read from chassis and board only; diff review |
| AC6, AC9, AC12 (drives), AC13 (drives) | 2 | core: screws from shipped data, cage with or without disk first, start-up line missing, hand back |
| AC5, AC7 (drives, cage) | 2 | core: each refused while its screws are in or the part in the way (a loose-screwed disk in the cage; the cage itself is never blocked by its disk) is there, and with the power on; allowed once off, each with a reason; fitting with the power on refused; doing the screws up holds the part again (AC6) |
| AC4, AC8, AC10 (drives, cage) | 2 | engine: mouse out and back, turn kept on drop |
| AC6, AC11, AC12, AC13 (all) | 3 | core: held until screws out, dead with no supply or board, CPU/memory/fan refused, each part missing or loose refused |
| AC5, AC7 (supply, board, case) | 3 | core: each refused while screws in or a part in the way, and with the power on, with a reason; allowed once clear; fitting with the power on refused; doing the screws up holds the part again |
| AC4, AC10 (supply, board, case) | 3 | engine: mouse takes each out and back with the screwdriver; each appears in the bin, all at once with the rest |
| AC18, AC19, AC22 | 3 | core: empty desk, case first, rebuilt machine passes the machine check and boots, taken-apart job loads; core: no call path fits a part without the player's drop; engine: mouse takes a part from the bin, turns it, drops it on a right slot (fitted), a wrong-kind slot and a blocked slot (reason shown, part stays in hand); rebuild starts from the taken-apart job |
| AC17 | 3 | core bin rows incl. counted loose screws; engine panel shows them |
| AC20, AC21 | 4 | core: each hint at levels 1 to 10, default 10, bad level refused naming the key, record round-trip; engine: highlight, sort, greyed rows for parts that fit nowhere yet, filter at level 10; refusal reason still shown at level 1 (core and engine) |
| AC15 | each | `make test-job` ends in payment within `tests/time_limits.json`; `make fps` run on the laptop by a session (Kieron's OK for the window first), 60 or better |

New tests go in `tests/Core` and `tests/InEngine/<area>`; any new time limit gets an entry and its measurement in `tests/time_limits.json`.

## Risks

- Large: four PRs. If M3 grows, split the case and rebuild (items 10 to 11) into its own change; nothing earlier depends on it.
- `PartPicker` (648 lines) and `HandView` (517) are the game-side bottleneck for picking new models; the models from 0026 must be pickable. 0039 redraws some parts, so the picker reads whatever model is shipped.
- Frame rate (R15): the bin list is a panel built from rows only when the bin changes, parts are found by id in a dictionary, and highlights reuse the existing outline pass; `make fps` is measured at every milestone.
- Overlap: 0038 (cables) makes cables hold parts, so this change adds no cables; 0039 redraws only. Fixing clips and screw states stay out (M4).
- Screw counts and "in the way" lists are new part data: M1 reads `docs/model-data.md` and the part loader first, to put the key where the schema expects it.
- Architecture decision needed: none; the plan builds only game rules and uses `System.Text.Json`, `SlotFit` and `ScrewState` as they are (no ADR trigger met; ADR 0004 and 0006 followed).

## Descopes

None.
