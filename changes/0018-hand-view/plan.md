# Plan: Pick up a part and look at it closely

Spec: ./spec.md

**Read first: descopes, risks and choices**

- Two descopes: the frame rate with a card held is measured on the laptop, and so is `make models-check`. One check by hand: Kieron tries the hand view before the merge. Kieron approved all three on 16 Dec 2026 (*Descopes*).
- **0017 also changes `models.blend`,** a binary file that can't be merged. The model step here waits until 0017 is on main.
- The renderer question is settled for now: 0018 stays on Compatibility, and the renderer ADR comes before the next M3 change (*Risks*).
- Three choices the spec leaves open:
  - **The panels hide while a part is held** (tool bar, ticket, money, stock, bin, tray). Everything round the part is then background, and a click there puts it down. Captions, messages, the hover label and the frame rate stay.
  - **No yellow tint on the held part.** What is under the pointer is named and its edges turn yellow, as on the bench, but the tint would hide the burnt patch.
  - **The card comes up with its chip side facing the player,** not lying flat as it does on the bench. No lifting animation.
- **Pulling a card out of its slot into the parts box opens the hand view at once** (Kieron, 16 Dec 2026, amended during the build). Other drags never open it.

## Context

The graphics card can be dragged about but never turned over or brought near, so its chips, contacts and burnt patch are only seen from bench distance. The rest of M3 (fixings, connectors, chips underneath) needs a way to turn a part to face the player. This change adds it, for any part a model marks as viewable.

## Approach

**A second, small 3D scene on top of the bench.** The held part is a copy of the part's node in a `SubViewport` with its own world, 640×480, with a transparent background. From back to front, the picture is:

1. the bench, still running;
2. a full-screen blur of it (`shaders/blur.gdshader`, on a canvas layer below the HUD's);
3. the held part's picture;
4. the HUD;
5. the palette pass (`RetroLook`), which already covers everything.

The blur reads only what is behind it, so it can't touch the part. The part's outlines come from the existing outline shader, which reads the second viewport's own depth.

**Core decides** (`src/Core`, xUnit):

- `PickUp.Check(viewable, place)`: `Holds`, `NotViewable` (the click does nothing) or `StillFitted`. The last shows a new `Refusal.MustComeOutFirst`, "it has to come out first". `PartPlace` is `Fitted`, `Bench` or `Box`.
- `HandHold`: the part being held. It records the place and transform it came from, and gives them back on `PutDown`.
  - **Turning** is about the screen's own axes, so a drag left always turns the part left. `Q` and `E` roll it at a steady speed while held down. A right-drag to the side rolls it too, and `Z` brings back the turn and distance it came up with (Kieron, 17 Dec 2026). Nothing limits any axis.
  - **Nearness** has limits worked out from the part's size, so any part fits. It starts where the whole part fits the picture at any turn, whatever the part's size (Kieron, 16 Dec 2026); the furthest is a set multiple (1.5) beyond that, so the player can zoom out from the start, and is still larger than the card in the bench's start view; and the nearest stops just short of the part reaching the eye. Wheel, `+`/`-` and right-drag reuse `OrbitView.ZoomPerStep` and `ZoomPerPixel`.
- `PointerClick` gains the "has it wandered" question, so a press that moves away and comes back is a drag, not a click.

**Game wires** (`src/Game`):

- **`HandView`** is a new node, last in `main.tscn`, so it gets input first. It knows nothing about cards.
  - Not holding: it notes a left press, and on a click with the hand asks `PickUp` about the nearest viewable part at or above the one under the pointer. Dragging stays `CardView`'s. When a card carried from the slot has landed in the parts box, `CardView` says so, and `HandView` is asked to pick up that part by the same `PickUp` rule; `HandView` still knows nothing about cards. A refused drop, or one over the bin or the slot, opens nothing.
  - Holding: it takes every mouse event and the keys it uses, so the case, the cover, the switch and the panels see nothing. The machine, sounds and monitor run on `_Process`, so they carry on. Esc puts the part down and is marked handled, so the menu stays shut.
- **Where a part is** comes from the scene: under the case is fitted, under the parts box is in the box, anything else is on the bench.
- **The original stays where it is,** taken out of the camera's and lights' layers while held. Its `Visible` flag isn't used: `CardView` sets that again whenever the machine changes, which would bring the card back mid-look.
- **`PartPicker`** can look at either scene: the bench, or the held part with its own camera, outlines and names. `HandView` passes it the pointer. **`Outlines`** takes any camera, with a function that says when it is being dragged.
- **`Hud`** gets one parent node for the panels that hide. Each panel keeps its own shown or hidden state.
- The lights and surroundings are copied from the main scene, so they have one source. The hand view draws once during the load frames, as the highlight does, so the first pick-up doesn't hitch.

**Data: two new extras on the models** (`docs/model-data.md`), parsed by `ModelData`:

| Key | Value | Meaning |
|---|---|---|
| `hand.view` | three numbers (degrees) | Its presence marks the part viewable; its value is how the part is turned when it comes up. Only on `vga_card` |
| `label.close` | non-empty text | A name shown only in the hand view, so hovering on the bench still says "VGA card" for the whole card |

**The card model:** `label.close` goes on the graphics chip, memory chips, gold contacts, bracket, video connector and maker's sticker. The memory chips and the connector become meshes of their own. `scorch` becomes a child of `gpu_chip`, so the burnt patch is named "Graphics chip". The shapes don't change, except the burnt patch (Kieron, 16 Dec 2026, "yes, build the one with cracks and soot"): `scorch` is a ragged, off-centre ring with a darker ring and a black crater and dark cracks across the chip, and its child `scorch_soot` is soot in three flat steps on the board round the chip; the soot has no name of its own, so it too is named by the graphics chip.

**Build or adopt:** Godot's camera blur (depth of field) isn't available in the Compatibility renderer, so the blur is a small shader of ours. Turning the part uses Godot's `Basis`.

**Reused:** `PointerClick`, `Refusal` and `MessageLine`, `LabelPlacement`, `RayBox`, `PartPicking`, `CaseBounds.Cluster`, `FpsScript`, and in the tests `CardHelpers`, `FrameHelpers` and `Wait.Until`.

## Steps

Each step is one or more small commits that build green. Headless Godot, frames and Blender run through `heavy`.

1. **Prove the picture.** `HandView.cs`, `shaders/blur.gdshader`, `main.tscn`: the card over the blurred bench with its outlines, in one frame test. It comes first because it is the least certain part.
2. **Core rules.** `PickUp.cs`, `PartPlace.cs`, `HandHold.cs`, `PointerClick.cs`, `Refusal.cs`, and the two keys in `ModelData.cs`, each with its tests.
3. **The card model,** once 0017 has merged. `tools/make_models_blend.py`, `models.blend`, `vga_card.glb`, `docs/model-data.md`, `AssetsTest.cs`.
4. **Picking up and putting down.** `HandView.cs`, `Bench.cs`, `Hud.cs`, `hud.tscn`, `HandViewTest.cs`.
5. **Turning, nearness and names.** `HandView.cs`, `PartPicker.cs`, `Outlines.cs`, the rest of `HandViewTest.cs`, and `Frames/HandViewFramesTest.cs`.
6. **The frame rate.** `FpsBench.cs`: a second run at each window size with a card held, turned and zoomed.
7. **Documents.** README: *Hands-on 3D*, *Controls on the bench*, *What's there now*.

## Verification

- **Definition of done:** Any code, UI, Data or schema

Rules and their variants are tested in Core. Each in-engine test proves one path from the mouse or keys to the screen. While building, run only the suites named here, with a filter. Run lint before the push and the full `make check` once before the PR, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1, AC13, AC15 (R1, R8, R9) | `PickUpTests`: a viewable test part that isn't a card is held from the bench and the box, refused while fitted with "it has to come out first", and ignored when not marked. `PointerClickTests`: at the threshold, past it, and away and back | pass |
| AC2, AC3 (R1) | `HandViewTest`: a real click on the card on the bench, and on one in the parts box. It is held, centred, and covers more of the picture than it did in the bench's start view, also at the furthest the wheel takes it. `HandViewFramesTest`: the background is blurred | pass |
| AC4 (R2) | `HandHoldTests`: each drag direction and `Q`/`E` turn it by the set amount the matching way, also after it has been turned over; more than a full turn works on every axis | pass |
| AC5 (R2) | `HandViewTest`: from mouse and key input alone, the chip side, contact edge, bracket and back each come to face the camera | pass |
| AC6 (R3) | `HandHoldTests`: it starts at the fit distance; each input moves it the right way, also out from the start, and stops at both limits, for a large and a small part. At the nearest, the burnt patch's size, read from the card's `.glb`, is at least 60 pixels wide | pass |
| AC7 (R3) | `HandViewTest`: wheel, `+`, `-` and right-drag each change the distance. `HandViewFramesTest`: at the nearest, the dead card shows the burnt patch's colours over a set area, and the working card doesn't | pass, and the human check |
| AC8 (R4) | `HandViewTest`: hovering the graphics chip, a memory chip and the contacts shows each name in the HUD's own hover label. The burnt patch says "Graphics chip", and the bench still says "VGA card" | pass |
| AC9 (R5) | `HandHoldTests`: after turning and zooming, `PutDown` gives back the same place and transform; the shop's card, box and machine state are equal before and after | pass |
| AC10 (R5) | `HandViewTest`: a click on the background, and Esc, each put it back, visible, with the same transform. The menu is shut after that Esc, and the next Esc opens it. A drag that starts on the background turns the part and doesn't put it down | pass |
| AC11 (R6) | `HandViewTest`, with a longer start-up delay in the test's data: switch on, pick up the card, left-drag. The case's turn is unchanged. Clicks where the power switch, the cover and a hidden panel are change nothing on the bench. The fan plays on, the checks run and the beep is logged, all while held, and the original card stays hidden | pass |
| AC12 (R7) | `HandViewTest`: a drag from the slot that lands in the box, let go over the box or elsewhere, opens the hand view at once, and putting the card down leaves it in the box. A drag from the bench to the slot, the slot to the bin, the slot back to the slot, the box to the slot, the box to the bin and the box back to the box never opens it. The existing `CardFitTest`, `CardRemovalTest` and `PartsBoxTest` | pass |
| AC14 (R8) | `HandViewTest`: a click on the card in its slot holds nothing and shows the message. With the screwdriver chosen, a click on a loose card shows today's message | pass |
| AC16 (R9) | `HandViewTest`: a plain box with `hand.view`, made by the test, is held and turned through the same view. `AssetsTest`: of all the models, only `vga_card` has `hand.view` | pass |
| AC17 (R10) | `HandViewFramesTest`, blur on against blur off: pixels inside the part are identical, and the background has less fine detail. The part's viewport is 640×480, every colour is in the palette, and the part has a dark edge | pass |
| AC18 (R10) | `HandViewTest`: with the dead card held and each named part hovered, no label on screen, and no `label` or `label.close` on the card, contains "burnt" or "dead" | pass |
| AC19 (R11) | `make fps`, after asking Kieron: both window sizes with a card held, at 60 fps or better on average | "meets", figures in the PR |
| AC20 (R11) | `FullLoopTest`: the first job inside its 5-minute limit; new: the hand view opens once, when the card is pulled out, is closed at once, and never opens otherwise | pass |
| AC21 (all) | `make check` | exit 0, Core at 90% lines and 80% branches |
| AC22 (R1, R7) | `HandViewTest`: on every frame from the first with the card up, the card and the eye are where they stay, after a click on the bench, a click in the parts box and a pull out of the slot | pass |
| AC23 (R2, R3) | `HandHoldTests`: a right-drag rolls each way by the set amount without zooming, and up and down zooms without rolling; `Reset` brings back the first turn and distance. `HandViewTest`: the same from the mouse and `Z` | pass |
| AC24 (R7, R10) | `HandViewTest`: at every step of a drag from the slot to the box the dragged card is the part highlighted; a card held after a real click on the bench, in the box and after a pull has no tint. `PrimeTest`: a card put in the box tints nothing | pass |
| Data | `ModelDataTests`: both keys valid, missing, the wrong type, the wrong count and not finite; each error names its key. A model without them still loads, and its part is simply not viewable | pass |
| Extra | `make models-check`: the `.glb` files match `models.blend`. `CardHoverTest`: the bench highlight is unchanged | pass |

## Risks

- **The transparent second viewport with outlines is untested in this renderer.** Step 1 proves it before anything is built on it. If the edges or the transparency fail, the held part gets a plain background colour that the blur layer cuts out, and the plan is amended.
- **0017 and 0018 touch the same files** (`models.blend`, `make_models_blend.py`, `CardView.cs`, README). The model step waits for 0017, and this branch takes main in before it starts.
- **The blur could cost too much on the laptop's GPU.** It works at 640×480 whatever the window size. If `make fps` falls short, use fewer samples, then blur a half-size copy.
- **Blurred colours snap to the 256-colour palette, so the background may show bands.** Kieron judges that in the human check.
- Architecture decision needed: should the game move from the Compatibility renderer to a Vulkan one? (no ADR covers the renderer; put off to M3 planning on 14 Dec 2026). Decision: keep Compatibility for 0018. Write the renderer ADR, and settle the frame recorder that was put off with it, before the next M3 change, the real inside of the machine. Kieron, 16 Dec 2026.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision, as for 0017: keep the current architecture; variants go in Core tests, and test speed stays its own change. Kieron, 16 Dec 2026.

## Descopes

- Descope: the frame rate with a card held is measured with `make fps` on the laptop before the PR, not in CI, because GitHub's runners have no GPU. Approved: Kieron Wray, 16 Dec 2026.
- Descope: `make models-check` runs on the laptop before the PR, not in CI, because the CI runners have no Blender; CI still checks the committed `.glb`, its named parts and its frames. Approved: Kieron Wray, 16 Dec 2026.
- Human check: before the PR merges, pick up the dead card, turn it, roll it and bring it near, and say whether turning feels right, the blur looks soft and the burnt patch is clear, because tests cover directions, limits, sizes and which pixels are blurred but not how it feels or looks (R1, R2, R3). Approved: Kieron Wray, 16 Dec 2026.
