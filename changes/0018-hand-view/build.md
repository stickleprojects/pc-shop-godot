# Build: Pick up a part and look at it closely

- **Change:** `changes/0018-hand-view/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0018-hand-view`
- **Built against:** `origin/main` at `172be28` (16 Dec 2026)
- **Coverage:** `make coverage`, run once by `make check` before the PR (see Deviations); Core (`tests/Core`): 90% lines, 80% branches; analyzer (`tests/Analyzers`): the same. `src/Game` has no line coverage (0001 descope, approved).
- **First demo:** after M1: a saved frame of the card over the blurred bench. The player can pick up the card in the game itself from M5, when its model is marked.
- **Locked tests:** none
- **Status:** PR open (#101)
- **Approved:** Kieron, 16 Dec 2026

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

Commits are small, one logical step each, each building green. Heavy runs (Blender, headless Godot, frames) go through `~/.local/bin/heavy`, after checking `cpu-quiet`. Core suites run with `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter ...`, in-engine suites with `heavy make test-game FILTER=...`, and frame suites under `xvfb-run` with `.runsettings.frames` and a filter.

### M1. Prove the picture

- **Status:** done (5322e18, 16 Dec 2026, frame suites: 5 tests passed (3 new in `HandViewFramesTest`, 2 in `OutlinesTest`); `make lint` clean; coverage: not run, as the Done when says)
- **Goal:** the card is drawn over a softly blurred view of the running bench, with its outlines, at 640×480 and in the game's palette.
- **Plan steps:** 1
- **Acceptance criteria:** AC17 (partial: the picture, opened by the test and not by a click)
- **Demo:** a saved frame in `reports/frames/`: the card, large, over the blurred bench
- **Done when:**
  - `make lint`
  - frames: `HandViewFramesTest`, `OutlinesTest`
- **Notes:** if the transparent viewport or its outlines don't work in this renderer, stop and report. The plan names a fallback, and using it means amending the plan. Both work in Compatibility on Mesa software GL: the part's own `SubViewport` is transparent and the outline shader reads its own depth. Built: `HandView.Open(part)`/`Close()`/`Blurred`, `shaders/blur.gdshader`, `Outlines.Watch(camera, dragging)`. For M2 to move into Core: the camera's start distance (`PlaceCamera`, the ball round the part) belongs to `HandHold`'s nearness. The card's start turn (`CardTurn`, a quarter turn about the upright axis) is read from the model's own axes, and is replaced by the model's `hand.view` in M5. Frame saved: `reports/frames/hand_view.png`.

### M2. The rules in Core

- **Status:** done (80759e5, 16 Dec 2026, Core: PickUpTests, HandHoldTests, PointerClickTests, RefusalTests, ModelDataTests = 101 tests passed; `make lint` clean; frames: `HandViewFramesTest` and `OutlinesTest` 5 passed after HandView changed; coverage: not run, as the Done when says)
- **Goal:** Core decides when a part can be picked up, how it turns and how near it comes, gives back where it came from, and reads the two new model keys.
- **Plan steps:** 2
- **Acceptance criteria:** AC1, AC4, AC9, AC13, AC15, AC6 (partial: the burnt patch's size is read from the card model in M5)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`
  - Core: `PickUpTests`, `HandHoldTests`, `PointerClickTests`, `RefusalTests`, `ModelDataTests`
- **Notes:** Built in `src/Core`: `PartPlace` (Fitted, Bench, Box), `PickUp.Check(viewable, place)` giving `PickUpOutcome` (Holds, NotViewable, StillFitted) and `PickUp.RefusalFor` (null, or `Refusal.MustComeOutFirst`, "it has to come out first"); `HandHold` (turn about the screen's axes with `Turn(drag)`, `RollCounterclockwise`/`RollClockwise` for `Q`/`E`, `Zoom`, `ZoomStep`, `ZoomDrag` using `OrbitView`'s constants, `PutDown()` giving `HandBack(place, origin)`, and `HandHold.LimitsFor(size, fov)`); `PointerClick.HasWandered(hadWandered, pressAt, now)` and `IsClick(wandered, pressAt, releaseAt)`; `ModelData.ParseHandView` (a `Vector3` of degrees) and `ParseLabelClose`; both keys also in `docs/model-data.md`. For M3 and later: the Game side builds `HandHold(place, origin, size, fov, startTurnDegrees)` when `PickUp.Check` says Holds; a card pulled from the slot into the box goes through the same `PickUp.Check` with `PartPlace.Box`. `HandHold.Distance` starts at `Limits.Furthest` (the whole part fits at any turn) and `HandView.PlaceCamera` already takes that value from `HandHold.LimitsFor`, so M1's picture is the same (frames re-run: pass). `HandView` still uses its own fixed `CardTurn` for the start turn (M5 replaces it with `hand.view`), and nothing in `HandView` yet drives a `HandHold` (turning, zoom and the camera follow it in M4). `Limits.Nearest` is 1.15 times the ball round the part; AC6's "burnt patch at least 60 pixels" is checked in M5 against the card's model, and the factor may be tuned there. Spec R3 says the furthest should still show the part larger than the bench's nearest zoom: HandHold sets the furthest as the fit distance, and that comparison is for M3's `HandViewTest` (AC2).

### M3. Picking up and putting down

- **Status:** done (395696b, 16 Dec 2026, in engine: HandViewTest, CardFitTest, CardRemovalTest, PartsBoxTest, PauseMenuTest, ToolbarTest = 50 tests passed (14 new in HandViewTest); Core: CardCarryTests, PickUpTests, HandHoldTests, PointerClickTests, RefusalTests, ModelDataTests = 131 passed; frames: HandViewFramesTest and OutlinesTest 5 passed; `make lint` clean; coverage: not run, as the Done when says)
- **Goal:** a click with the hand picks up a loose viewable part; a click on the background, or Esc, puts it back unchanged. Pulling the card out of its slot into the parts box picks it up at once. The bench waits meanwhile, and the machine runs on.
- **Plan steps:** 4
- **Acceptance criteria:** AC2, AC3, AC10, AC11, AC12, AC14, AC16 (partial: that only the card's model is marked comes in M5)
- **Demo:** nothing in the game itself until M5; the tests pick up the card with real clicks
- **Done when:**
  - `make lint`
  - in engine: `HandViewTest`, `CardFitTest`, `CardRemovalTest`, `PartsBoxTest`, `PauseMenuTest`, `ToolbarTest`
- **Notes:** the tests put `hand.view` on the card's node themselves until M5. Pick-up on pulling out: see the plan amendment in Deviations. Built: `CardDrop.OpensLook(origin, result)` in Core (tested in `CardCarryTests`: only a card pulled from the slot that landed in the box with nothing refused); `CardView.PulledOut` (raised with the box's model of that card); `HandView.Setup(bench, picker, hud, cards)`, `HandView.TakeUp(part, place)` (the copy is opened, the original's meshes go to `Layers = 0` and come back on `Close()`, `Visible` is never touched, the panels hide, the picker is `Suspended`), `Close()` now returns the `HandBack`, `HeldFrom`, `Original`; `HandView._Input` is first in the order (last node of `main.tscn`): free, it takes nothing and notes a left press, wandering and release, and a click with the hand tool asks `PickUp.Check` about the nearest viewable part at or above the one under the pointer (a screw is left to the screwdriver), the place coming from the scene (under the case Fitted, under the parts box Box, else Bench); held, it takes every mouse event and the bench camera's keys (`+`, `-`, `Q`, `E`), a click on the background or Esc puts the part down, a press that wandered or began on the part does not; the plan's `Hud` parent node is `Panels` in `hud.tscn` (tool bar, tray, ticket, money, stock, bin; `Hud.PanelsShown`); `PartPicker.RayMeets` (static, faces read on the spot) finds whether the pointer is on the held part; `ModelExtras.MetaKey` is public so tests can mark a part. For M4: turning, zoom and roll (keys already taken), and the picker looking at the held part for names (M5 for the card's). A viewable part is the nearest node at or above the picked one with `hand.view`, or, for a model handed over whole by `CardView`, the first below it.

### M4. Turning and nearness

- **Status:** done (e27fd29, 16 Dec 2026, in engine: HandViewTest and CameraTest = 33 tests passed (10 new in HandViewTest); Core: HandHoldTests 30 passed; frames: HandViewFramesTest and OutlinesTest 6 passed; `make lint` clean; coverage: not run, as the Done when says)
- **Goal:** drags, `Q` and `E` turn the held part to show every side; the wheel, `+`/`-` and right-drag bring it nearer or further.
- **Plan steps:** 5 (turning and nearness)
- **Acceptance criteria:** AC5, AC7 (partial: the burnt patch frame comes in M5), AC17
- **Demo:** saved frames of the card's chip side, contact edge, bracket and back
- **Done when:**
  - `make lint`
  - in engine: `HandViewTest`, `CameraTest`
  - frames: `HandViewFramesTest`, `OutlinesTest`
- **Notes:** Built: `HandView` passes input to `HandHold` and shows the result (`Apply`: the pivot's basis and the camera's distance): left-drag turns (from the part or the background; a press that wandered never puts it down), `Q`/`E` roll while held down (tracked from key events, rolled in `_Process`), wheel and `+`/`-` step the zoom, right-drag zooms. `HandHold` now has `Limits.Start` (the fit distance, where the part comes up, the one place to change it) and `Limits.Furthest` (1.5 times beyond it): see the settled AC2 deviation. Tests: GdUnit's `SimulateKeyPressed` presses and lets go at once, so the roll test pushes held key events into the viewport itself (`HoldKey`). Frames saved in `reports/frames/`: `hand_view_chip_side.png`, `hand_view_contact_edge.png`, `hand_view_bracket.png`, `hand_view_back.png`, `hand_view_nearest.png`. At the nearest the card is cut by the frame's edges (not by the camera's near plane), as it is larger than the picture. For M5: names on the held part, the card's own `hand.view` and the burnt patch frame.

### M5. The card model and its names

- **Status:** done (fd7cfc4, 16 Dec 2026; Core HandHoldTests and ModelDataTests 79 passed; in engine 100 passed in the first run, then the two failures fixed and re-run, 85 passed; frames HandViewFramesTest and LabelTest 10 passed; `make lint` clean; `heavy make models-check` passes; coverage: not run, as the Done when says)
- **Goal:** the card's model is marked viewable and names its chips, contacts, bracket, connector and sticker, so the game's own card can be picked up and its details named.
- **Plan steps:** 3, 5 (names)
- **Acceptance criteria:** AC6, AC7, AC8, AC16, AC18
- **Demo:** in the game: click a loose card, turn it, bring it near, and read the names of its details
- **Done when:**
  - `make lint`, `heavy make models-check` (laptop only: approved descope)
  - Core: `HandHoldTests`, `ModelDataTests`
  - in engine: `HandViewTest`, `AssetsTest`, `ModelsTest`, `HoverTest`, `CardHoverTest`, `CardFitTest`, `PartsBoxTest`, `FullLoopTest`
  - frames: `HandViewFramesTest`, `LabelTest`
- **Notes:** in two parts, because 0017 (PR #96) also changes the binary `models.blend`. Part 1 was built first (see Deviations); part 2 starts when 0017 is on main: merge `origin/main` in first. From part 2 on, the game's own card opens the hand view when pulled out, so tests that pull it out and carry on must put it down first (`FullLoopTest`).
  - **Part 1, done (16 Dec 2026):** `tools/make_models_blend.py`, in `build_vga_card` and its constants only: each memory chip is its own mesh (`memory_chip_1` to `memory_chip_6`), the video connector is `video_connector`, `scorch` is a child of `gpu_chip`; `label.close` on `gpu_chip` "Graphics chip", the six memory chips "Memory chip", `edge_fingers` "Gold contacts", `card_bracket` "Bracket", `video_connector` "Video connector", `maker_sticker` "Maker's sticker"; `hand.view` `[0, -90, 0]` on `vga_card`. Shapes and look unchanged; no label says "burnt" or "dead". Checked by generating a `.blend` and exporting to the scratchpad only: the glTF nodes, parents and extras are as listed. Names in the game: `PartPicker.Held` (a `HeldLook`: part, camera, outlines) and `HeldPointer`; while the picker is `Suspended` and `Held` is set it names the nearest mesh under the pointer by its own or the nearest parent's `label.close` (up to the part), shows it in the HUD's own hover label and outlines it in yellow on the held part's own outlines, with no tint. `HandView` sets `Held` in `TakeUp`, clears it in `Close` and passes the pointer from the mouse events it takes. It knows nothing of cards. Bench hovering is unchanged ("VGA card"). `scorch` is found by `FindChild` (recursive), so `CardView.ScorchOf` and `PartsBoxView` work with the old model and the new. Tests: `HandViewTest` (two new: the held chip and contacts are named and outlined, nothing tinted; the bench still says "VGA card"), with `label.close` put on `gpu_chip` and `edge_fingers` by the test itself. Run: `make lint`; `HandViewTest`, `HoverTest`, `CardHoverTest` 47 passed.
  - **Part 2, done (16 Dec 2026):** `origin/main` (0017) merged in (49c37ed, no conflicts); `models.blend` and `vga_card.glb` regenerated from the merged script (77749ff): no other `.glb` changed, `models-check` passes. The card has 14 meshes, so `Outlines.MaxBoxes` and the shader's arrays went from 8 to 16 (see Deviations); `CardHoverTest` then passes, with a new guard that the shader's arrays match `MaxBoxes`. `HandView`'s fixed turn is gone: a part comes up with its own `hand.view` (found on the part or the viewable node below it), or as it is. The tests' own marks are gone. New: `AssetsTest` (only `vga_card.glb` has `hand.view`; the card's eleven close names; none says burnt or dead), `HandViewTest` (memory chips named, the burnt patch names "Graphics chip", AC18 over every label read on screen for the dead and the working card), `HandHoldTests` (AC6: the patch is at least 60 pixels wide at the nearest, from the `.glb` and the scene's field of view: about 74 pixels, so `HandHold`'s nearest limit is unchanged), `HandViewFramesTest` (AC6 and AC7 in a real frame: the patch is at least 60 pixels wide on screen at the nearest and its pixels differ from the working card's). `FullLoopTest` puts the card down as soon as it is pulled out and asserts `HandView.TakeUps` is 1 at the end (AC20). `PartsBoxTest` puts the card down after each pull-out (`CardHelpers.DragSlotCardToBoxAndPutDown`, `PutDownHeldPart`). Frames for Kieron: `reports/frames/hand_view_dead_start.png`, `hand_view_dead_start_chip_name.png`, `hand_view_dead_nearest.png`, `hand_view_working_nearest.png`.
  - **Part 2, as it was planned (kept for the record):** merge `origin/main`; merge `make_models_blend.py` by hand if 0017 changed it (part 1 touched only `build_vga_card`, the constants above it and the card's lines in `main`: none); regenerate `models.blend` and export `vga_card.glb` (`heavy make models-check`; commit `models.blend` and the `.glb` files); check `CardHoverTest` with the new model (the card now has 14 meshes against the outline's 8 boxes, which `CaseBounds.Cluster` merges: the highlight must still not claim the air beside the board); add `AssetsTest`'s check of which models have `hand.view` (only `vga_card`) and that the card's nodes carry the `label.close` names and none says "burnt" or "dead" (AC16, AC18); drop `HandView`'s fixed `DefaultTurnDegrees` if the committed model needs it no more (keep a default only if another part needs one); remove the tests' own `hand.view` and `label.close` marks (`HandViewTest.MakeCardViewable`, `NameClose`, in `HoldBoughtCard`, `BoughtCardPoint` and `MakeBoxViewable`); in `HandViewTest` add the memory chip and burnt-patch names (the dead card, "Graphics chip" on the patch) and an AC18 test over every label on screen; size and frame the burnt patch (AC6: at least 60 pixels at the nearest, read from the `.glb`; AC7: `HandViewFramesTest` shows the patch's colours on the dead card at the nearest and not on the working one; the nearest factor in `HandHold.LimitsFor` may be tuned); `docs/model-data.md` if it needs the final names; `FullLoopTest` (put the card down once pulled out). Then run the Done when list above.

### M6. Frame rate, documents, verify and PR

- **Status:** done (5719de3, 17 Dec 2026, `make check` exit 0: 876 Core, 77 analyzer, 329 in-engine and 62 frame tests; coverage: Core 99.78% lines and 97.96% branches, analyzer 98.92% and 93.02%)
- **Goal:** `make fps` also measures a held card and meets 60 fps; the README describes the hand view; the change is marked done and the whole check is green.
- **Plan steps:** 6, 7
- **Acceptance criteria:** AC19, AC20, AC21
- **Demo:** the frame-rate figures with a card held
- **Notes (verification):** `make check` first failed on three rule breaks and one light count; they were fixed in aec3277 and 1092442. The verifier's first round then found gaps, filled in tests: AC3 for a card from the parts box (centred, larger than in the start view, original out of view, panels hidden: one shared check with the bench test); AC9/R5 (the shop's money, cards, box, slot and machine equal before and after a hold, in Core `HandHoldTests` and in engine); AC11/R6 (clicks where a hidden panel's Take button is, and a drag where the cover is, change nothing while a card is held, and do act when nothing is held); AC12/R7 (six drags that must not open the hand view, one parameterised test). Its second round passed every criterion. The test for the hidden Take button then turned out to click beside the button, whose place it read before the panels were laid out; it is corrected (5719de3), and the check above ran after that.
- **Done when:**
  - Core: `FpsScriptTests`; in engine: `FpsBenchTest`, `FullLoopTest`
  - `make fps`, after asking Kieron (it opens a game window)
  - `heavy make check`, once, after asking Kieron
  - the `sdlc-verifier` subagent on `changes/0018-hand-view`, then the PR
- **Frame rate (`make fps`, 16 Dec 2026, Intel UHD Graphics 620, silent, window manager gives 1920x1024 for 1920x1440):** with a card held, turned and zoomed, the average was at least 60 fps in all three valid runs: 64.8, 64.3 and 116.7 fps at 1280x960, and 66.8, 66.5 and 82.0 fps at 1920x1024. The last run meets the whole bar at every size. In the first two, single frames went over the benchmark's 25 ms limit (30.2 and 29.9 ms at 1280x960, 63.2 ms once at 1920x1024), at a different frame each time. An earlier run didn't count: the benchmark's own drag ended as a click and put the card down, which is fixed and tested in `FpsScriptTests`. Those runs held the working card. Kieron asked for the burnt one ("please retrun benchmark with the burn"), and the benchmark holds it from now on: 67.3 and 65.9 fps at 1280x960, 68.2 and 68.3 fps at 1920x1024 over two runs, slowest frame 22.5 ms, median about 15 ms, so it meets the whole bar each time, with little to spare against a 60 Hz screen's 16.7 ms.
- **Notes:** the PR's **To check by hand** lists Kieron's human check.
  - **Code and documents built (16 Dec 2026), the runs still to do:** `FpsBench` plays each window size twice, the bench as it is and then with the working card held (`FpsBench.HoldCard()`: bought if need be, picked up with `HandView.TakeUp`), turned and zoomed by the same `FpsScript`; the held line says whether the close view was open and the card turned and zoomed, and "meets" needs all three. `StockTest`, `GuardsTest` and `CardRemovalTest` put the card down after pulling it into the box. README (*Hands-on 3D*, *Controls on the bench*, the first-job steps, *Frame rate*, *What's there now*) updated; the change is marked done in `change.toml` and `docs/roadmap.md`.

## Deviations from the plan

- **Plan and spec amendment (R1, R7, R11, AC12, AC20): how a part is picked up.** A card pulled out of its slot that lands in the parts box opens the hand view at once; putting it down leaves it there. A click on a loose card opens it at once, with no animation, as planned. Other drags never open it. Before, no drag opened it. Decided by Kieron, 16 Dec 2026: "Need to agree how to pick up, suggest this is instant after pulling it out of the case or picking it up from the test or the desk, other than that looks good"; then, on "test": "it was meant to be tray", and, shown the rules above: "That's the parts box I meant". The PR's first review found that no criterion tested "at once" and "no lifting animation", so AC22 and its plan row were added on 17 Dec 2026 to test what Kieron had asked for; the behaviour did not change. List it under `## Plan changes` in the PR body.
- The card model step (plan step 3) is built in M5, after steps 4 and part of 5, so that only M5 and M6 wait for 0017. Approved with this build plan, Kieron, 16 Dec 2026. Engineer decides: no.
- **The held part starts where it fits the picture, and the furthest lies beyond it (AC2, plan table; settled).** `HandHold` starts the part at the distance where its whole ball fits the picture at any turn, for a part of any size; the card then covers about 430 by 180 pixels. A part that fits the picture at any turn cannot be larger than the bench's nearest zoom (at which the card's box already covers about 118,000 square pixels, wider than the 640 pixel picture, against 78,000 held), so `HandViewTest` and the plan's table row for AC2 compare the held card with the card in the bench's start view (spec AC2: "scaled up beyond its bench size"). Decided by Kieron, 16 Dec 2026: "yeah id keep the 'fit to screen' for any size copmonent when you pick it up, you can zoom in / out from there". Built in M4: `HandLimits` has a `Start` (the fit distance) and a `Furthest` 1.5 times beyond it (`FurthestMultiple` in `HandHold`), so the wheel, `-` and right-drag can also zoom out; `HandViewTest` shows the card at the furthest is still larger than in the bench's start view. The plan's nearness text and its AC2 and AC6 table rows are amended to match. List it under `## Plan changes` in the PR body. Engineer decides: no.
- **M5 is built in two parts (decided by Kieron, 16 Dec 2026: "yes please, start that part of M5 now").** The script and the names on the held part are built before 0017 is on main; the model files (`models.blend`, the `.glb` files) and everything that needs the new model wait for it. This changes the build plan's rule that M5 starts only when 0017 is on main (M5's note is corrected). Engineer decides: no.
- **The outline takes 16 boxes (M5, part 2).** The card's 14 meshes did not fit the outline's 8 boxes: `CaseBounds.Cluster` merged the last into one box that claimed the air beside the board (`CardHoverTest`). `Outlines.MaxBoxes` and the shader's `highlight_min`/`highlight_max` arrays are now 16; no behaviour changes for parts with up to 8 meshes. Engineer decides: no.
- **Plan amendment (R3, AC6, AC7; the card model): the dead card's burnt patch looks like a real burn (M6, 16 Dec 2026).** Kieron, shown the neat brown square on the pictures: "agree the \"burn\" is not obvious would rather it was adjusted before we merged in this pr"; shown three mock-ups: "yes, build the one with cracks and soot". What changes: `scorch` (still a child of `gpu_chip`, and the one node `CardView` shows and hides) is now a ragged, off-centre brown ring with a darker ring inside and a black crater, and dark cracks from the crater to the chip's edge; its new child `scorch_soot` is soot on the board round the chip, three flat steps, darkest nearest the chip. Both are flat one-sided layers a few hundredths of a millimetre apart, which the outline pass draws no line between (steps of 0.2 mm each drew a black line round every step). The card has 15 meshes, within the outline's 16 boxes. The soot is named by the graphics chip it lies under (no label of its own), so no name says "burnt", "dead" or "soot". AC6 and AC7 measure the `scorch` mesh's own box, which is the burn on the chip and not the soot (`HandHoldTests` and `HandViewFramesTest` now check this). The mock-up's small orange centre is left out. Engineer decides: no. For `## Plan changes` in the PR body.
- **`HandView.TakeUps` (M5, part 2)** counts the times a part has been picked up, so that `FullLoopTest` can show the close view opens exactly once (AC20). Engineer decides: no.
- Milestones run `make lint` and the suites named above, not `make local-check` (here the whole `make check`), which runs once in M6. Why: Kieron's rule of 15 Dec 2026 (run tests deliberately, big runs once per feature), as in 0017. A break elsewhere, or coverage under its floor, shows only in M6. Engineer decides: no.

## Flaky tests

None.

## Session log

- 16 Dec 2026: build plan drafted.
- 16 Dec 2026: build plan approved by Kieron, with the pick-up rule amended in the spec and plan.
- 16 Dec 2026: M1 done (a79a17a, c973142, 5322e18): the card over the blurred bench, with outlines, in the palette.
- 16 Dec 2026: M2 done (4c14000, 1000028, 943fb39, f561964, 80759e5): the pick-up rule, `HandHold`, the wandered-press question, `Refusal.MustComeOutFirst` and the two model keys, in Core.
- 16 Dec 2026: M3 built (picking up and putting down); see its Notes and Deviations.
- 16 Dec 2026: M4 done: turning, rolling and nearness; the AC2 deviation settled by Kieron.
- 16 Dec 2026: M5 part 1 built: the card in `make_models_blend.py` and the names on the held part; part 2 waits for 0017.
- 16 Dec 2026: M5 part 2 done (77749ff to fd7cfc4): 0017 merged, the card's model regenerated, names, AC6, AC7 and AC18 tested, the loop test puts the card down once.
- 17 Dec 2026: M6 done (5719de3): the verifier passed every criterion, the full check is green, and the PR is opened.
