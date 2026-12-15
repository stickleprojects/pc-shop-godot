# Plan: Tools and the parts box: clearer tool handling and a box for removed parts

Spec: ./spec.md (checked against fdf4e86, the amendment from #53, no change needed: the plan was written for it). Planning found four points the spec had to settle; the product owner decided them on 15 Dec 2026, and they go through a spec amendment PR that merges before the build starts: (1) every tool works on the power switch, so it lights up with any tool (AC7 drops the switch); (2) the hand still highlights and names the case's other labelled parts ("dressing"); (3) a screwdriver press on the cover is refused with "pick the hand to move the cover"; (4) the guard messages are Core's refusal messages, not the data's. This plan is written for those answers, and its Spec line is confirmed against the amendment once it merges.

## Approach

Kieron's playtest of 0006 (15 Dec 2026) found four frictions; this change fixes them on top of 0006's code, which has: a `ToolState` (`Tool.None`, `Tool.Screwdriver`) set by the tool bar's Hand and Screwdriver buttons; a `PartPicker` that highlights and names any labelled part, whatever the tool; action nodes (`PowerSwitch`, `Screwdriver`, `CardView`, `CoverView`) that each pick the part under a press and each test the tool their own way; a `Hand` of two loose-card places (`place.loose_card`, `place.loose_card.2`); and a bin and a screw tray that are HUD panels at the bottom right.

**One rule for what a tool works on (R2), in Core:**
- `Tool.None` is renamed `Tool.Hand` (its own mechanical commit), so the code says what the spec says.
- `ThingKind`: `Screw`, `ScrewHole`, `Cover`, `Card`, `PowerSwitch`, `Bin`, `PartsBox`, and `Dressing` (a labelled part that is only looked at: the drive bays, vents, buttons, badge, ISA slot, monitor).
- `ToolUse.WorksOn(Tool, ThingKind)` is the one table:

  | | Screw | ScrewHole | Cover | Card | PowerSwitch | Bin | PartsBox | Dressing |
  |---|---|---|---|---|---|---|---|---|
  | Hand | no | no | yes | yes | yes | yes | yes | yes |
  | Screwdriver | yes | yes | no | no | yes | no | no | no |

- `ToolUse.Hovers(Tool, ThingKind?, bool ready)`: what hover outlines and names; `ready` is the thing's own state (an empty hole is ready only when a screw can go back into it: `ScrewdriverState.Classify(...) == Refit`, the same call the screwdriver's press makes). `ToolUse.Acts(Tool, ThingKind)`: what an action asks before its own guards. Both are `WorksOn` and nothing else, so they cannot drift; AC5's test walks every pair and asserts they agree.
- Every action node asks `ToolUse.Acts` instead of comparing the tool itself; `CardGuard.GuardPress` does too. A scope grep (`tools/tests/scope_test.sh`) fails any `Selected ==`/`!=` comparison in `src/Game` outside `Toolbar.cs`, so a later action cannot bypass the rule.
- A press with the screwdriver on a hand thing is refused with a message, never silently: a card keeps "pick the hand to move the card" (`Refusal.ToolInHand`), and the slot card with the cover on keeps "the cover must be off"; the cover gets `Refusal.HandForCover`, "pick the hand to move the cover".

**Hover follows the tool (R3, R4):**
- `src/Game/Things.cs` (wiring): `KindOf(Node part)` maps a picked node to its `ThingKind` by the groups and names the game already uses (the `screws` and `bracket_screws` groups, `screw_holes`, `cover`, a new `cards` group on every card model, `power_switch`, a new `parts_box` group), and any other labelled node to `Dressing`. Hover and every action use this one mapping.
- `PartPicker.Refresh` picks as now (`PartPicking.Choose`, unchanged), then clears the highlight and label unless `ToolUse.Hovers(tool, kind, ready)`. The pinned screw of a hold in progress is unchanged.
- The bin is a HUD panel, so the picker clears over it today. Now, with the pointer over the bin and `Hovers(tool, Bin)`, `BinPanel.Highlighted` draws its border in the hover outline's colour and the hover label shows "Bin" (the bin's "outline" is this border).

**Right-click puts the tool down (R1):**
- Right-drag already zooms (`CameraRig`), so a right-click is a press and release of the right button that moves no more than a click's wobble: `PointerClick.IsClick(pressAt, releaseAt)` in Core, with `PointerClick.WobblePixels`; `CardLift.Threshold` is set from it (one value for "a click's wobble").
- `Toolbar._Input` remembers the right press and on release, when it was a click and the tree is not paused, calls the same `PutToolDown()` as the Hand button (`State.Select(Tool.Hand)` and the pressed look and cursor). It never handles the event, so zoom still sees the press and release; a click with no motion zooms nothing. It handles no key event: Esc stays `PauseMenu`'s, untouched.
- A tool change ends a screwdriver hold in progress (`Screwdriver` listens to `ToolState.Changed`), so a right-click mid-hold does not leave a screw turning with the hand.

**The power switch answers every tool (R5):** `Machine.PressSwitch(Tool)` toggles the power when `ToolUse.Acts(tool, PowerSwitch)` (true for every tool) and returns the result; `PowerSwitch._Input` drops its early return on a tool in hand and calls it.

**The parts box (R6–R9), Core:**
- `IPart`: a marker interface; `Card` implements it. `PartsBox`: an ordered list of `IPart`, `Put(part)` (never refuses: any number), `TakeAt(index)`, `Count`, `Changed`. Parts are held by position, because `Card.WorkingVga` is one shared record and two equal cards must still be told apart.
- `PartsBoxLayout.Place(index, count, Aabb inside, Aabb part)`: where part `index` of `count` lies, in the box's frame. The parts lie flat, each a little higher than the one below and shifted to alternate sides so each shows; the step shrinks with the count so the pile never leaves `inside`, whatever the count.
- `Hand` becomes `RestPlace` (its own rename commit, since "hand" is now a tool) with one place: the bought card arrives there; `Stock.TryTake` refuses with `BenchFull` while it holds a card, as before.
- `CardCarry`: `CardOrigin.Box` (lift part `index` from the box), `CardDropTarget.Box` and `CardPlace.Box`. A drop "elsewhere" sends a card from the slot or the box to the box, and a card from the rest place back to the rest place, so a removed part goes to the box (R9) and the rest place stays free for the bought card. A refused drop of a box card goes back into the box. `CardDrop.Choose(overBin, overBox, metresFromSlot)`: the bin wins, then the box, then the slot, then elsewhere. `CardDrop.NearestSpot` and the spot arguments go. `Shop` gains `Box`.

**The parts box (R6–R9), Game:**
- `BenchProps.PlacePartsBox` instances `parts_box.glb` on the stage at the bench's `place.parts_box`, in the `parts_box` group. `BenchProps.PlaceRestCard` puts one card model at `place.loose_card`.
- `PartsBoxView`: on `PartsBox.Changed` it lays one part model per part (a card model, with its scorch shown for a dead card) at `PartsBoxLayout.Place`. `inside` is read from the model: the floor mesh `parts_box_floor`'s box, up to the walls' height. Models are made on demand under the box node, and the picker reprimes when one is made (`PartPicker.Reprime`, as Accept does).
- `CardView`: a press on a card in the box lifts it (`CardOrigin.Box`, its index from `PartsBoxView.IndexOf`). On release the box is the target when the pointer's ray meets the box's bounds (`RayBox.Hits`, in the box's frame, as the picker does). That is a ray test, so the carried card under the pointer doesn't hide the box.
- The hover label "Parts box" is the model's own `label`. Its outline is the existing shader, one box per own mesh; the cards inside are labelled parts of their own, so `PartPicker.OwnMeshes` already leaves them out of the box's highlight.

**The model (R10):**
- `tools/make_models_blend.py` gains `build_parts_box()`: an open box (no lid), outside 0.17 m wide, 0.27 m long front to back and 0.06 m high, with walls 8 mm and a floor 6 mm thick. It uses the bench's existing colour ramps (`case_dark` sides, `bench` rim), so the palette and its LUT don't change. Its label is "Parts box", and the child mesh `parts_box_floor` is unlabelled.
  - The inside (0.154 × 0.254 × 0.054 m) takes a VGA card lying flat (about 0.094 × 0.22 m, with the bracket flange 0.04 m up) and still leaves room for the pile's sideways offset.
- The bench's `place.loose_card.2` is removed and `place.parts_box` is added at (0.79, −0.06, 0), turned like the rest card (long side front to back).
  - That is to the right of the rest place (0.62, −0.22), so the bought card lies alone at the front and the box stands beside and behind it, towards the screw tray's corner of the frame.
  - Its nearest point is 0.705 m from the turntable's axis, clear of the cover's slide-off sweep (the cover's far corner reaches 0.68 m at any yaw; the old second place was inside it, and a 6 cm wall there would cut the cover).
  - Its far edge is at 0.875 m, inside the bench top's 0.90 m.
  - These numbers are a proposal. The in-engine tests decide: the box must be in frame and in the bottom-right quadrant at the whole-bench view, under no HUD panel, and clear of the cover's place and trip at any yaw. If they fail, the builder moves the box within those limits and records the new place in build.md.
- The script stays the source of truth, as for every model since 0001. The Blender MCP may be used to look at the result, but the shipped `models.blend` comes from the script. `tools/export_gltf.py` is unchanged: `parts_box` is a new root, so it becomes `parts_box.glb`.
- `make models-check` (new, `tools/models_check.sh`): runs Blender headless on `assets/models/models.blend` with `tools/export_gltf.py` into a temp folder, then byte-compares every `.glb` with the committed one (`cmp`). It names each one that differs or is missing on either side, and exits non-zero. 0006 saw unchanged models re-export byte-identical, so a byte compare is enough. `BLENDER` defaults to `blender` on the PATH.

**Build or adopt:**
- 3D drag and drop is built by hand, following `CardView`: Godot's drag and drop (`_GetDragData`/`_DropData`) is for Controls only.
- The click-or-drag rule is a few lines in Core; neither Godot nor a library provides it.
- The box's contents are a BCL `List`.
- The `.glb` comparison is `cmp`. The Khronos glTF Validator checks that a file is valid, not that two exports are the same, so it is not adopted.
- Nothing new is adopted.

## Steps

`/sdlc-build` turns these into 4 milestones, one PR each, as 0006 did. M1 and M2 are independent and can be built in parallel; M3 needs both; M4 needs M3. Commits are small and logical, each builds and passes `make lint`; every milestone builds green on its own and follows 0005's rules (PCS0001–PCS0005, logic in Core, `tests/Game/Support`, `Wait.Until`, `docs/review-rules.md`).

1. **Tools (R1–R5).**
   - Core: rename `Tool.None` to `Tool.Hand`; `ThingKind`, `ToolUse`; `PointerClick` (and `CardLift.Threshold` from it); `Machine.PressSwitch`; `Refusal.HandForCover`; `CardGuard.GuardPress` through `ToolUse`. xUnit: `ToolUseTests`, `PointerClickTests`, `MachineTests` (the switch for every tool, on and off), `CardGuardTests`, `RefusalTests`.
   - Game: `Things.KindOf`; the hover filter in `PartPicker`; the bin's hover (`BinPanel.Highlighted`, the label "Bin"); the right-click in `Toolbar`; the hold ended on a tool change in `Screwdriver`; `PowerSwitch`, `Screwdriver`, `CardView` and `CoverView` through `ToolUse.Acts`; the `cards` group on every card model.
   - Tests: new `RightClickTest` and `ToolHoverTest`; `PowerTest` (the "does nothing" case becomes AC10), `HoverTest` (the case parts are named with the hand and not with the screwdriver; screws with the screwdriver only), `CoverTest` (the screwdriver case becomes the refusal), `ToolbarTest`, `PauseMenuTest` (Esc leaves the tool), `PanelsFramesTest` (the bin's border).
   - `tools/tests/scope_test.sh`: no direct tool comparison in `src/Game` outside `Toolbar.cs`, and no key event in the right-click code; a probe for each in `tools/tests/run.sh`.
   - README: the controls table (right-click; the switch with any tool; the cover with the hand only).
2. **The parts box model (R10).**
   - `tools/make_models_blend.py`: `build_parts_box()` and `place.parts_box`. `place.loose_card.2` stays until M3, so the game still finds it.
   - Run through `heavy`: regenerate `models.blend`, export, commit the new `parts_box.glb` and the changed `bench.glb` (every other `.glb` must come out byte-identical).
   - `tools/models_check.sh`, `make models-check`, `tools/tests/models_check_test.sh` (a passing run, and a run against a copy with one `.glb` changed that must fail), and `docs/model-data.md`.
   - Tests: `AssetsTest` gains the box's file, nodes, label, ramps and `OBparts_box` in `models.blend`. New helper `tests/Game/Support/ModelPoints.cs` (`Find(root, "place.parts_box")` by the Blender name).
3. **The parts box in play (R6–R9).**
   - Core: `IPart`, `PartsBox`, `PartsBoxLayout`; rename `Hand` to `RestPlace`, with one place; `CardCarry` and `CardDrop` for the box; `Shop.Box`; `Stock`. xUnit: `PartsBoxTests`, `PartsBoxLayoutTests`, `RestPlaceTests`, `CardCarryTests`, `StockTests`.
   - Assets: `place.loose_card.2` removed from the script and `bench.glb` re-exported (through `heavy`, `make models-check` after).
   - Game: `BenchProps.PlacePartsBox` and `PlaceRestCard`, `PartsBoxView`, `CardView` (lift from and drop on the box), `Bench` (`RestCards` goes, `PartsBox` is added).
   - Tests: new `PartsBoxTest` and `PartsBoxFramesTest`; `ToolHoverTest` gains the box cases. 0006's suites that used the second place move to the box: `StockTest` ("taking the card works while the dead card is in the box"), `CardRemovalTest` (the per-place test becomes "let go elsewhere, the removed card goes to the box"), `AssetsTest`, `PrimeTest` (the box and a card in it primed), `CardFitTest`, `GuardsTest`, `SceneDressingTest`. `CardHelpers` gains `DragSlotCardToBox`, `DragBoxCardTo` and `BoxPoint`.
   - `scope_test.sh`: no `loose_card.2` or `loose_card_2` anywhere in `src`, `tools` or `tests`.
   - README (the box) and `docs/model-data.md`.
4. **The whole loop and close (R11).**
   - `FullLoopTest` plays the loop with the new handling, mouse events only:
     - the screwdriver put down by a right-click;
     - the switch clicked once with the screwdriver in hand;
     - the dead card dropped in the box, the bought card fitted, the dead card dragged from the box to the bin;
     - the pay checked against a fresh parse of `data/first_job.json`.
   - `GuardsTest` and `StockTest`: every guard and its message after the change.
   - `BeepTest` and `StockTest` run against the data.
   - `heavy make check`, `heavy make models-check`, `heavy make frames`.
   - `make sync-changes CHANGE=0008-tools-and-parts-box STATUS=done FIX=1`; the roadmap row.

## Verification

- **Definition of done:** Any code, UI, Command or CLI
  - **Any code:** every Core rule has xUnit tests that fail without it. Core coverage stays at or above its figures on `origin/main` at each milestone's start, and above `make coverage`'s 90% lines and 80% branches. `make lint` (format and analyzer) exits 0. The new and changed `src/Game` code is tested in engine but has no line coverage (approved descope below).
  - **UI:** every player-facing behaviour is driven by injected mouse events (and the Esc key, for AC4 only). The checks read what is shown: the hovered part, the highlight overlay and outline, the hover label's text and visibility, the tool bar's pressed buttons, the cursor, the card models, the money readout and the message line.
    - The hover label for "Parts box" and "Bin" is the existing label control. `HoverTest` checks its glyph height, and `PanelsFramesTest` its contrast.
    - `PanelsFramesTest` adds the bin's highlighted border: at least 3:1 against the panel's own colour (a non-text contrast) at 640×480.
  - **Command or CLI:** `make models-check` is run as a developer runs it. `tools/tests/models_check_test.sh` checks its exit code and output for a passing run and for a tampered copy, which must fail and name the file. Both need Blender, so they run on the laptop (approved descope below).
  - Not a kind here: **Data or schema** (`data/first_job.json` and the model-data keys are unchanged; the new node names are recorded in `docs/model-data.md`) and **Bug fix** (the change takes the intent path, not the bug path).

In-engine suites run with `heavy make test-game FILTER=<Suite>`, and Core suites with `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~<Suite>`.

| AC | Check | Expected |
|---|---|---|
| AC1 | `RightClickTest`: screwdriver chosen by its button, then a right press and release with no motion over the case. `Toolbar.State.Selected` is `Hand`, `HandButton.ButtonPressed` is true, `ScrewdriverButton.ButtonPressed` is false, `Toolbar.CursorTexture` is null. `ToolStateTests`: `PutToolDown` selects the hand | pass |
| AC2 | `RightClickTest`: with the hand chosen, a snapshot of the tool, camera transform, turntable yaw, cover state and position, slot state, rest place, box contents, money text, message text and hovered part; a right-click; every value is equal afterwards | pass |
| AC3 | `RightClickTest`, for each `Tool` value in turn: a right-click over a part (the cover), over empty bench (`BenchPoints.EmptyBench`) and over the machine (the case body) leaves the hand chosen each time. Extra cases: a right-drag past `PointerClick.WobblePixels` zooms and keeps the screwdriver; a right-click mid-hold ends the hold and leaves the screw where the hold left it; a right-click while the Esc menu is open changes nothing. `PointerClickTests`: at, below and above the wobble | pass |
| AC4 | `PauseMenuTest` and `RightClickTest`: with the screwdriver chosen, Esc opens the menu and pauses; the tool is still the screwdriver; a second Esc closes it and the tool is unchanged. `scope_test.sh`: no `InputEventKey` or `Key.` in `Toolbar.cs` | pass; no match |
| AC5 | `ToolUseTests`: the table above for every (`Tool`, `ThingKind`) pair, and for every pair `ToolUse.Hovers(t, k, ready: true) == ToolUse.Acts(t, k)`; `Hovers` with `ready: false` is false. `scope_test.sh`: no `Selected ==` or `!=` in `src/Game` outside `Toolbar.cs` (its probe in `run.sh` plants one and must fail) | pass; probe fails as it should |
| AC6 | `ToolHoverTest`, screwdriver chosen: over a screw, the screw is `HoveredPart`, its meshes have the overlay, `Outlines.Highlighted` is set, and the label reads "Screw". Over an empty hole with a screw in the tray: the same, with "Screw hole". The negative clause (a hole a screw cannot go into): over an empty hole with the tray emptied, nothing outlines and no label shows. | pass |
| AC7 | `ToolHoverTest`, screwdriver chosen, the pointer over the cover, a card, the bin, the parts box and each case dressing part (drive bays, vents, buttons, badge, ISA slot, monitor) in turn: `HoveredPart` is null, there is no overlay on any mesh, `Outlines.Highlighted` is null, `Hud.LabelVisible` is false, `BinPanel.Highlighted` is false | pass |
| AC7c | `ToolHoverTest`, screwdriver chosen, the pointer over `power_switch`: it is `HoveredPart`, its meshes have the overlay, `Outlines.Highlighted` is set, and the label reads "Power switch" | pass |
| AC8 | `ToolHoverTest`, hand chosen: over the cover, a card (in the slot, on the rest place, in the box), the power switch, the bin and the parts box in turn, each outlines (3D: overlay and `Outlines.Highlighted`; the bin: `Highlighted` and its border colour) and the label shows its name ("Cover", "VGA card", "Power switch", "Bin", "Parts box"). `HoverTest`: each case dressing part (drive bays, vents, buttons, badge, ISA slot, monitor) is named with the hand | pass |
| AC9 | `ToolHoverTest`, hand chosen, over a case screw and over the bracket screw: nothing outlines and no label shows | pass |
| AC10 | `PowerTest`: screwdriver chosen, a click on `power_switch` switches the machine on (and the beep is logged), and a second click switches it off; the tool is still the screwdriver | pass |
| AC11 | `PowerTest`: hand chosen, on and off as before (the existing cases, renamed for `Tool.Hand`) | pass |
| AC12 | `MachineTests`: for every `Tool` value, with the machine off and then on, `PressSwitch(tool)` flips `IsPoweredOn` | pass |
| AC13 | `PartsBoxTest`: `parts_box` is in the scene under the stage, at `place.parts_box`. "Open": a ray from the start view to the middle of the floor reaches `parts_box_floor` before anything else, and the model has no mesh above its walls. "Beside the screw tray": at the whole-bench view (`ShowWholeBench`) its screen rect (`FrameHelpers.ScreenRect`) is wholly in frame and in the bottom-right quadrant, the tray's, and overlaps no HUD control. With the hand, the label reads "Parts box" | pass |
| AC14 | `PartsBoxTest`: cover off, bracket screw out, the slot card dragged (`DragSlotCardToBox`) and let go over the box. `Shop.Box.Count` is 1, `CardView.Carry.Carried` is null, the carried model is hidden, and the card model's box (`BenchHelpers.MeshBox`) is inside the box's box grown by `Tolerances.Computed` | pass |
| AC15 | `PartsBoxTest`: the card in the box dragged to the slot point is seated (`SlotState.Seated`), the box is empty, and the bracket screw done up by a hold fits it | pass |
| AC16 | `PartsBoxTest`: the card in the box dragged to `BinPoint` is gone (box empty, no card model shown) | pass |
| AC17 | `PartsBoxTests`: a card and a test-only part of another kind (an `IPart` in the test) put in; both held, in order; `TakeAt` of either leaves the other; two equal `Card.DeadVga` entries are taken one at a time; out-of-range throws. `PartsBoxLayoutTests`: for counts from 1 to a large count, every place is inside `inside`, and neighbours differ | pass |
| AC18 | `PartsBoxTest`: the dead card into the box, the bought card fitted and pulled again into the box. Both card models lie inside the box's bounds at different places; each is dragged out in turn (one to the bin, one to the slot) | pass |
| AC19 | `AssetsTest` and `PartsBoxTest`: in `bench.glb` and in the running scene, exactly one node whose name begins with `ModelNames.ToGodotName("place.loose_card")` (found by `ModelPoints`), and none for `place.loose_card.2`. `scope_test.sh`: no `loose_card.2` or `loose_card_2` in `src`, `tools` or `tests` | pass; no match |
| AC20 | `PartsBoxTest`: Take puts the working card on the rest card at `place.loose_card`. The dead card is pulled and dropped in the box; the rest place still holds only the bought card; the two card models' positions differ, and only the box one is inside the box. The other order: the dead card let go elsewhere goes to the box (not the rest place), then Take succeeds. `CardCarryTests`/`RestPlaceTests`: elsewhere from the slot or the box goes to the box, and from the rest place goes back | pass |
| AC21 | `AssetsTest`: `parts_box.glb` exists, loads (`PackedScene.Instantiate`), its root's label is "Parts box", and it has `parts_box_floor`; `bench.glb` holds `place.parts_box` (`ModelPoints.Find`); its materials are only ramps the bench and case already use | pass |
| AC21b | `heavy make models-check` on the laptop (export of `models.blend` byte-equal to every committed `.glb`, `parts_box.glb` among them), recorded in the M2 and M3 PRs; `tools/tests/models_check_test.sh` (a tampered copy must fail). In CI: `AssetsTest` finds `OBparts_box` in the uncompressed `models.blend`. CI has no Blender (approved descope below) | exit 0; the tampered run exits non-zero |
| AC22 | `FullLoopTest` (from `GameScene`, mouse events only): accept; the switch by the hand and by the screwdriver; the screwdriver down by a right-click; screws, cover, bracket screw; the dead card to the box; Take; fit; screw; power on; the box card to the bin; hand back. The money gained at hand-back equals `pay` from a fresh `ShopData.Parse` of `res://data/first_job.json`, and the ticket is closed. `scope_test.sh`: no `InputEventKey` in `FullLoopTest.cs` | pass; no match |
| AC23 | `GuardsTest`: power (`PowerMustBeOff`: pull and fit with the power on), cover (`CoverMustBeOff`: a hand drag on the slot card with the cover on, and the screwdriver on its bracket), screws (`BracketScrewIn`), hand back (`DoesNotBoot`), tool held (`ToolInHand`: a screwdriver drag on a card in the slot, on the rest place and in the box), cover with the screwdriver (`HandForCover`). `StockTest`: money (`NotEnoughMoney`, with `poor_shop.json`). Each message equals `Refusal.X.Reason()` (amendment 4: the messages are Core's). `CardCarryTests`: part held (`PutOtherCardDown`) | pass |
| AC23b | `BeepTest`: the first job's video code and tone lengths come from the data. `StockTest`: the price and the deduction come from the data. `scope_test.sh`: the data's values are not literals in `src` | pass; no match |
| AC24 | `heavy make test-game FILTER="StockTest\|CardRemovalTest\|AssetsTest\|PrimeTest\|CardFitTest\|GuardsTest\|SceneDressingTest"`, after they move from the second place to the box (`git grep -n "RestCards\|Hand.Spots\|loose_card.2"` finds nothing) | pass; no match |
| AC25 | `heavy make check` | exit 0 |
| AC7b | `CoverTest`: screwdriver chosen, a press and drag on the cover (on the case and in the background) leaves the cover where it was and the message line reads `Refusal.HandForCover.Reason()` | pass |
| R7 "where it can be seen" (no AC) | `PartsBoxFramesTest` (`heavy make frames`): with a dead card in the box, at the whole-bench view, the card's screen rect shows more than one colour and the PCB ramp's colour | pass |
| Box clear of the cover (no AC) | `PartsBoxTest`: at yaws round the turntable, the cover's slide-off place and every step of its trip to the background stay clear of the box's bounds (as `CoverTest` checks the wall) | pass |
| Coverage | `env -u GODOT -u GODOT_BIN make coverage` | exit 0; Core ≥ 90% lines and 80% branches, and not below `origin/main` |
| All | `make lint`, `make validate`, `make test-tools` | exit 0 |

## Risks

- **Spec amendment (decided by the product owner, 15 Dec 2026):** the four points in the Spec line above go through a spec amendment PR that merges before the build starts; the plan's Spec line is then confirmed against it.
- **The box's place:** the proposed place may be out of frame at the whole-bench view, or the cover's trip may pass through it. The tests catch both. The builder moves the box within the stated limits and records the place in build.md; the bench edge leaves 2.5 cm.
- **Frame suites:** the box on the bench may move frame expectations (`LidOffFramesTest`, `TexturesTest`, `ColourModesTest`). Each is fixed in the milestone that moves it (a `FrameHelpers.HidePartsBox`, as 0006 did for the monitor), with any reference made in CI.
- **Card models made at run time in the box:** the first hover of a new model could hitch while its shader compiles. `PartsBoxView` asks the picker to reprime; `PrimeTest` covers a card in the box.
- **The byte compare:** it holds only with the same Blender version (the generator string, and the exporter's float output). The laptop has one Blender. If two machines differ, the check moves to a semantic compare (node names, extras, accessors within a tolerance) by plan amendment, not by dropping it.
- **Renames:** `Tool.None` to `Tool.Hand` (19 uses) and `Hand` to `RestPlace` are each their own mechanical commit with no behaviour change. 0007-early-export is being built alongside, so each milestone merges `origin/main` first.
- **Test time:** about 25 in-engine cases are added. The pairs are walked within one scene load per suite to keep this down.
- Architecture decision needed: `make test` already takes longer than 2 minutes (0006 M6: 3 min 12 s for the in-engine suites; `.runsettings` raised to 15 min), and this plan adds about a minute (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the architecture for this change (the spec asks for in-engine tests of every UI criterion, and the decisions are in Core); test time is raised with the tech lead as its own change, to update ADR 0001 (sharding the in-engine suites across CI jobs, or one scene load per suite). Kieron, 15 Dec 2026.
- No other ADR trigger is met: there's no web or mobile target, no new Godot type in Core (only `Vector2`, `Vector3` and `Aabb`), the rules are in Core, and no framework, service or datastore is added.

## Descopes

- Descope: AC21b's check, `make models-check` and its self-test `tools/tests/models_check_test.sh`, run on the laptop through `heavy` and are recorded in the M2 and M3 PRs, not in CI, because the CI runners have no Blender; CI checks the committed `.glb` files, their named nodes, and `OBparts_box` in `models.blend`. Approved: Kieron, 2026-12-15.
- Descope: the new and changed `src/Game` code (`Things`, `PartsBoxView`, and the edits to `PartPicker`, `Toolbar`, `BinPanel`, `PowerSwitch`, `Screwdriver`, `CardView`, `CoverView`, `BenchProps` and `Bench`) has no line coverage, as under 0001's descope, because it is wiring and every behaviour is tested in engine. Approved: Kieron, 2026-12-15.
- Descope: the part-held guard (`Refusal.PutOtherCardDown`) is tested in Core only (`CardCarryTests`), not in engine, because one pointer carries one part, so no mouse path reaches it. Approved: Kieron, 2026-12-15.
- Human check: Kieron looks at the parts box in the M2 PR's frames and in the running game, and judges whether it is in the bench's style, because style is a visual judgement (the spec's untestable clause); `AssetsTest` checks only that its materials are the bench's own ramps. Approved: Kieron, 2026-12-15.
- Human check: in a playtest of the whole loop, Kieron confirms that the box and the card lying in it read at a glance and that the bought card on the rest place is easy to tell from the removed one, because "easy to see" is a judgement; the tests check only that it is in frame, uncovered, pickable and drawn. Approved: Kieron, 2026-12-15.
- Human check: in the same playtest, Kieron puts the screwdriver down with right-clicks and zooms with right-drags, and says whether they feel natural together, because feel can't be tested; `RightClickTest` checks the click-or-drag rule. Approved: Kieron, 2026-12-15.
