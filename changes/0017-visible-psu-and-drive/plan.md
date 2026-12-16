# Plan: A power supply and a hard disk you can see inside the case

Spec: ./spec.md

**Read first: descopes and risks**

- Two descopes: no migration for the old data shape, and `make models-check` runs on the laptop only.
- One check by hand: Kieron looks at the saved frames.
- Kieron approved all three on 16 Dec 2026 (*Descopes*).
- `make test` is already over ADR 0001's 2-minute mark. Decision: keep going.
- Every shop data fixture (about 50) changes, because the data format gains required keys.

## Context

The fan can be heard but not seen, and the start-up text reports a disk that isn't in the case. The power-on checks are one test that knows about the dead card, so an unscrewed card stops the machine and every new fault would have to be built into the machine. This change adds the visible parts and the first stage of `docs/pc-architecture.md`.

## Approach

**Core: parts answer, the machine orders.** New types in `src/Core`:

- `PostStage`: power, CPU, memory, video, drives, in that order.
- `StageAnswer(Passes, ShowsPicture)`: all that the checks see of a part.
- `PowerOnChecks.Run(ask)`: asks for each stage's answer in order, stops at the first that doesn't pass, and returns a `PostResult`. `ask` is a function from stage to answer, so a test can record the stages or give a stub answer. `Machine.AnswerAt(stage)` is the real one; CPU and memory always pass for now.
- `CardFault`: an abstract class with `Apply(StageAnswer)` and `LooksBurnt`. `DeadCardFault` is the only one in the game. `CardFaults.FromId` turns the data's id into a fault, as `CriterionChecks.FromId` does for checks.
- `PowerSupply(FanId, FanWorks)` and `HardDisk(Megabytes)`. `Machine.FanWorks` goes; `PowerSigns` asks the power supply.

Changes to existing types:

- `Card(Kind, Faults)` gets `Answer()`, which applies its faults to a healthy answer. `IsWorking` stays, worked out from that answer, not stored. `CardView` and `PartsBoxView` use `LooksBurnt` for the scorch.
- `IsaSlot.Answer()` asks its card, seated or screwed in. An empty slot doesn't pass. A new `CardChanged` event is raised when a card is seated or removed, not when the screw moves. `Machine` clears the last result on `CardChanged` only.
- `PostResult` gets `StoppedAt` (null after a full run) and `StartsFrom` (the disk). `Beep` can be null: only a stop at video has a beep code, because no earlier fault exists yet.
- `CriterionCheck.CardSecure` becomes `LeftUndone`. "Not working" still wins when both apply.
- `FaultSet` and the `Fault` enum go: they inspect the card from outside, and only their own tests use them.
- `Machine` takes its power supply, card, drives (at least one) and delay. `Shop` builds them from the data instead of naming `Card.DeadVga`.

**Data.** In `machine`, `fan` moves into the power supply, and the drives and the fitted card are new. All are required:

```json
"powerSupply": { "fan": "psu-fan" },
"drives": [ { "kind": "hard-disk", "megabytes": 40 } ],
"card": { "kind": "vga", "faults": ["dead-card"] }
```

`drives` needs at least one entry; `faults` may be empty. Unknown kinds and faults are errors that name the key. The disk's line in `post.lines` becomes `"Fixed disk {disk} ... {mb} MB"`, filled in from the drive list, so the text shown is the same as now. Exactly one line must hold both placeholders.

**The hard disk LED.** `PostScreen.DiskLedLitAt(seconds)` decides. It flickers from the moment the fixed disk line appears until the prompt appears (0.8 s with the shipped data), then stays dark. `MonitorView` owns the clock and exposes the answer; `PowerLights` paints it each frame. There is no second clock, so Esc pauses both, and no boot means no flicker.

**Models** (`tools/make_models_blend.py`, all in `case_at_desktop.glb`, our own design, no new texture):

| Node | Label | Where |
|---|---|---|
| `power_supply` | Power supply | Metal box at the back right, behind the existing rear grille; 0.172 m wide (was 0.18) so its right side face stands 8 mm clear of the cover's right wall |
| `power_supply_fan` | Power supply fan | Its child: grille, blades and hub on the right side face (the one that looks at the cover's right wall), still (Kieron, 16 Dec 2026; moved from the top face by Kieron, 16 Dec 2026, see build.md Deviations) |
| `cover` (existing) | Cover | Its right wall gets a round opening (radius 0.03 m, centred on the fan) so the fan shows through it with the cover on; with the cover off there is no wall. The cover's hover label and behaviour are unchanged |
| `hard_disk` | Hard disk | Front right behind the bays, a 3.5-inch disk held in a plain 5.25-inch cage as wide as the bays on the front (0.150 m, centred on the bays' x of 0.13 m: two side plates, each with a lip along its top edge and three screw heads on its outer face and on the lip, a rail on each side between plate and disk, and a plate under the disk), so it reads as a mounting frame for a smaller drive; the front 3.5-inch cover stays a blank cover, high enough to show over the bezel |
| `power_cable` | Power cable | Its own model (`power_cable.glb`), a loose look-only prop on the bench's front left (`place.power_cable`, in view at the start view), not a child of the case, so it stays when the case turns: a C13 plug (C14 outline, boxy moulded shell), a flexible run wound into a round coil of two loops with a short straight tail at each end, and a UK BS 1363-shaped three-pin plug, lying on the bench; no brand, no lettering, no wall socket. It lies outside the case's turning circle and inside the bench's front edge, clear of the monitor and the parts box |
| the power supply's C14 inlet (part of `power_supply`) and the back panel's hole | (no label of its own) | The power supply's back face is snug against the back panel; a C14 inlet (a shroud with two chamfered lower corners and three male pins) is on it, and the panel has a hole of the same outline, 3 mm larger all round, so the empty inlet shows from behind |
| `bay_525_upper`, `bay_525_lower` | Blank 5.25-inch cover | Redrawn as flat plates, without the dark slot |
| `bay_35` | Blank 3.5-inch cover | The same |

The fan is on the right side because the cover is the only side wall, and the power supply stands on the right; at the start view that face is edge-on, so the fan is seen from a view turned to the right (the tests turn the case -50 degrees). Both new parts stay right of x = 0.06 m, clear of the card and its bracket (x up to 0.02 m), and under the cover's inner top (0.156 m). They are `ThingKind.Dressing`, so nothing can pick them up, and no new input code is needed.

**Build or adopt:** nothing here replaces a library.

## Steps

Each step is at least one commit and builds green. Run Blender and headless Godot through `heavy`.

1. **Parts and ordered checks in Core.** The new types above; `Card.cs`, `IsaSlot.cs`, `Machine.cs` (with `MachinePart`), `PostResult.cs`, `PowerSigns.cs`, `CriterionCheck.cs`, `HandBackProblem.cs`; delete `FaultSet.cs`. In the same commit, `CardView.cs`, `PartsBoxView.cs` and `PowerSwitch.cs` (no beep when there is none). A shared `TestMachines` helper in `tests/Core` builds machines for the suites that call `new Machine(...)`. New `PowerOnChecksTests.cs` and `CardFaultTests.cs`. Change the tests that expect the old behaviour: `MachineTests`, `HandBackFactsTests`, `JobTests`, and in engine `CardFitTest`, `GuardsTest` and `PowerLightsTest`.
2. **The data.** `ShopData.cs`, `ShopJson.cs` (a list that may be empty), `PostScreen.cs`, `Shop.cs`, `MonitorView`'s setup in `Bench.cs`, `data/first_job.json`, `docs/shop-data.md`. Update every fixture in `tests/Core/Fixtures/shop/` and `tests/Game/Fixtures/` with a throwaway script, so each invalid one still has a single fault. New invalid fixtures: power supply missing, drives missing, empty or not a list, unknown drive kind, megabytes zero, unknown card fault, disk line missing, and data in the old shape (`machine.fan`).
3. **The LED.** `PostScreen.cs`, `MonitorView.cs`, `PowerLights.cs`, `PowerLightsTest.cs`.
4. **The models.** `tools/make_models_blend.py`, `models.blend`, `case_at_desktop.glb`, `docs/model-data.md`. New labels in `ModelsTest`, `DressingParts`, `HoverTest`, `ToolHoverTest` and `Frames/LabelTest`. New `tests/Game/InsidePartsTest.cs` and `tests/Game/Frames/InsidePartsFramesTest.cs`.
5. **Documents.** README (status, hover labels, the first job's steps 2 and 6, *What's there now*) and `docs/pc-architecture.md` (stage 1 is in).

## Verification

- **Definition of done:** Any code, UI, Data or schema

While building, run only the suites named here, with a filter. Run lint before the push and the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1), AC4 (R2) | (AC1 also covers the loose mains cable and the inlet: `InsidePartsTest`: the cable is not the case's child and stays put when the case turns, the disk's cage is as wide as the bay and on its x; `InsidePartsFramesTest`: at the start view the cable covers enough area and differs in colour, lies outside the case's turning circle and clear of the monitor and parts box; turned 180 degrees the inlet shows through the hole in the back panel)  `InsidePartsTest`: cover off, the power supply, its fan and the hard disk are visible meshes of the case; with the cover on, a turned view lets the picker through the cover's hole to the fan, which is named and look-only. `ModelsTest`: the `.glb` has them with their labels | pass |
| AC2 (R1), AC5 (R2) | `InsidePartsTest`: the mouse over each shows "Power supply", "Power supply fan" or "Hard disk". `ShopDataTests`: the disk line follows the drive list (40 MB, and another size in `valid_alt.json`) | pass |
| AC3 (R1), AC6 (R2) | `InsidePartsFramesTest`, 640×480, cover off, start view and one turned view: each part covers a minimum area, differs in colour from what is behind it, and doesn't overlap the card, slot or screw at the start view. `ModelsTest`: the case uses only its four known textures, so neither part carries lettering | pass, and the human check below |
| AC7 (R3) | `InsidePartsTest`: click and drag up on each part with the hand and with the screwdriver. Position, parent and visibility are unchanged, and nothing is carried | pass |
| AC8 (R4) | `ModelsTest`: the three blank covers by name and label. `InsidePartsFramesTest`: the front's three plates show no dark slot | pass, and the human check below |
| AC9 (R5) | `InsidePartsTest`: cover off, the picker finds the card, its slot (card out) and its screw at the pointer. The frame check of AC3 shows them clear | pass |
| AC10 (R6) | `ShopDataTests` and `MachineTests`: the repaired machine's full text equals today's, written out in the test, and the beep is the good boot's `.` | pass |
| AC11 (R6) | `InsidePartsTest`: card swapped through the mouse, then power on. The screen shows exactly today's lines and ends at `C:\>` | pass |
| AC12 (R7) | Core: `PostScreen` is dark before the disk line, both lit and dark during it, and dark from the prompt on. `PowerLightsTest`: the LED is seen lit and dark during a real start-up, then stays dark | pass |
| AC13 (R7) | `PowerLightsTest`: dark throughout with the dead card, with no card and with the power off, including switching off in the middle of the flicker | pass |
| AC14 (R8) | `MachineTests`: a working, unscrewed card boots with a picture. `CardFitTest`: the same in the scene | pass |
| AC15 (R9) | `JobTests`: that machine, closed up with five screws: nothing paid, ticket open, only "Card secure" crossed, result `LeftUndone` | pass |
| AC16 (R9) | `HandBackTest`: the same through the button. The message is one of the data's `leftUndone` replies | pass |
| AC17, AC18 (R10) | `MachineTests`: the screw out and in keeps both results; pulling clears them, and fitting leaves them clear until the next checks | pass |
| AC19 (R10) | `HandBackTest`: card tested, then screwed in with the mouse, case closed, Hand back pressed: paid, with no `notWorking` reply | pass |
| AC20 (R11) | `PowerOnChecksTests`: a recorder round `Machine.AnswerAt` sees the five stages in order | pass |
| AC21 (R11) | The same with the dead card and with no card: stops at video, drives not asked, no picture, the `-..` beep | pass |
| AC22 (R11) | `PowerOnChecksTests`: the first job's machine, repaired, starts from its 40 MB disk | pass |
| AC23 (R11) | `PowerOnChecksTests`: a stub failure at power, CPU and memory in turn. No later stage is asked, and nothing boots | pass |
| AC24 (R12) | `ShopDataTests`: the shipped power supply and exactly one hard disk; each new invalid fixture's error names its key; `docs/shop-data.md` describes each new key | pass |
| AC25 (R13) | `CardFaultTests`: the dead card loaded from the data doesn't pass video. A source check finds no fault class or id in `Machine.cs`, `PowerOnChecks.cs`, `IsaSlot.cs` or `Job.cs` | pass |
| AC26 (R13) | `CardFaultTests`: a fault class defined in the test (it passes but gives no picture) changes the result: it boots without a picture | pass |
| AC27 (R14) | `FanSoundTest`: the level is +2.5 dB with the cover off and -2 dB with it on, written out in the test | pass |
| AC28 (R15) | `InsidePartsTest`: with the dead card, the screen, ticket, every hover label and every reply contain no fault id, "dead", "burnt" or "fault code" | pass |
| AC29 (R16) | `make lint`, `make coverage` | exit 0, Core at 90% lines and 80% branches |
| AC30 (R17) | `make check`; `FullLoopTest` with its 5-minute limit unchanged | exit 0 |
| AC32 (R1) | `InsidePartsTest`: the hard disk's node (its mesh holds the cage) is as wide as the upper bay cover and has the same x centre, within 2 mm (`The_disks_cage_is_as_wide_as_the_bay_and_on_the_same_x`; exists from the last rework) | pass |
| AC33 (R1) | `InsidePartsTest`: the power cable is named "Power cable" on hover with the hand, and a drag up on it with the hand and with the screwdriver leaves its position, parent and visibility unchanged and carries nothing (the same two tests as the other look-only parts, now also run on the cable) | pass |
| AC31 (R17) | A Core test reads the README and `docs/model-data.md` for the power supply, its fan, the hard disk and the blank covers | pass |
| Extra | `make models-check`: the `.glb` files match `models.blend`. `LidOffFramesTest`: no large black areas with the new parts in. `CoverTest`: the cover still slides off and on | pass |

## Risks

- **The parts could hide the card when the case is turned.** They are on the right, so they hide it only from the right, where the player can turn back. Existing suites drive the card, its screw and the cover with the mouse, and will show a blocked view.
- **The disk line comes before "Video ... VGA found" on screen,** although the checks look at video first. R6 asks for the same text as now, so the order stays.
- **The flicker could be missed in a slow test run.** The Core test covers the timing exactly. The in-engine test samples every frame and waits for both states.
- **A first-time player's 5 minutes** is tested with a scripted player, as in 0016. M2's exit criterion still needs a real playtest.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the current architecture; logic variants go in Core tests, and test speed stays its own change. Kieron, 16 Dec 2026. No other trigger is met.

## Descopes

- Descope: no migration, or test of one, for shop data in the old shape because the data file ships inside the game and nobody keeps a copy of their own; old data is refused with an error that names the key, and a fixture tests that. Approved: Kieron Wray, 16 Dec 2026.
- Descope: `make models-check` runs on the laptop before the PR, not in CI, because the CI runners have no Blender; CI still checks the committed `.glb`, its named parts and its frames. Approved: Kieron Wray, 16 Dec 2026.
- Human check: look at the frames that `InsidePartsFramesTest` saves in `reports/frames/` (cover off at the start view and turned, and the front) and say whether the power supply with its fan, the hard disk and the blank covers are recognisable, because a test can check size, colour and overlap but not recognition (AC3, AC6, AC8). Approved: Kieron Wray, 16 Dec 2026.
