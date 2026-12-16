# Build: Pick up a part and look at it closely

- **Change:** `changes/0018-hand-view/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0018-hand-view`
- **Built against:** `origin/main` at `172be28` (16 Dec 2026)
- **Coverage:** `make coverage`, run once by `make check` before the PR (see Deviations); Core (`tests/Core`): 90% lines, 80% branches; analyzer (`tests/Analyzers`): the same. `src/Game` has no line coverage (0001 descope, approved).
- **First demo:** after M1: a saved frame of the card over the blurred bench. The player can pick up the card in the game itself from M5, when its model is marked.
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **May the card model step come later than the plan has it?** The plan puts it third, but it has to wait for 0017, whose own model step isn't built yet.
   - **Recommended: move it to M5.** M3 and M4 build picking up, turning and zooming with tests that mark the card as viewable themselves. Only M5 and M6 then wait for 0017. Until M5, a click on the card does nothing in the game itself.
   - **Alternative: keep the plan's order.** The build stops after M2 until 0017 merges.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

Commits are small, one logical step each, each building green. Heavy runs (Blender, headless Godot, frames) go through `~/.local/bin/heavy`, after checking `cpu-quiet`. Core suites run with `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter ...`, in-engine suites with `heavy make test-game FILTER=...`, and frame suites under `xvfb-run` with `.runsettings.frames` and a filter.

### M1. Prove the picture

- **Status:** todo
- **Goal:** the card is drawn over a softly blurred view of the running bench, with its outlines, at 640×480 and in the game's palette.
- **Plan steps:** 1
- **Acceptance criteria:** AC17 (partial: the picture, opened by the test and not by a click)
- **Demo:** a saved frame in `reports/frames/`: the card, large, over the blurred bench
- **Done when:**
  - `make lint`
  - frames: `HandViewFramesTest`, `OutlinesTest`
- **Notes:** if the transparent viewport or its outlines don't work in this renderer, stop and report. The plan names a fallback, and using it means amending the plan.

### M2. The rules in Core

- **Status:** todo
- **Goal:** Core decides when a part can be picked up, how it turns and how near it comes, gives back where it came from, and reads the two new model keys.
- **Plan steps:** 2
- **Acceptance criteria:** AC1, AC4, AC9, AC13, AC15, AC6 (partial: the burnt patch's size is read from the card model in M5)
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`
  - Core: `PickUpTests`, `HandHoldTests`, `PointerClickTests`, `RefusalTests`, `ModelDataTests`
- **Notes:**

### M3. Picking up and putting down

- **Status:** todo
- **Goal:** a click with the hand picks up a loose viewable part; a click on the background, or Esc, puts it back unchanged. The bench waits meanwhile, and the machine runs on.
- **Plan steps:** 4
- **Acceptance criteria:** AC2, AC3, AC10, AC11, AC12, AC14, AC16 (partial: that only the card's model is marked comes in M5)
- **Demo:** nothing in the game itself until M5; the tests pick up the card with real clicks
- **Done when:**
  - `make lint`
  - in engine: `HandViewTest`, `CardFitTest`, `CardRemovalTest`, `PartsBoxTest`, `PauseMenuTest`, `ToolbarTest`
- **Notes:** the tests put `hand.view` on the card's node themselves until M5.

### M4. Turning and nearness

- **Status:** todo
- **Goal:** drags, `Q` and `E` turn the held part to show every side; the wheel, `+`/`-` and right-drag bring it nearer or further.
- **Plan steps:** 5 (turning and nearness)
- **Acceptance criteria:** AC5, AC7 (partial: the burnt patch frame comes in M5), AC17
- **Demo:** saved frames of the card's chip side, contact edge, bracket and back
- **Done when:**
  - `make lint`
  - in engine: `HandViewTest`, `CameraTest`
  - frames: `HandViewFramesTest`, `OutlinesTest`
- **Notes:**

### M5. The card model and its names

- **Status:** todo
- **Goal:** the card's model is marked viewable and names its chips, contacts, bracket, connector and sticker, so the game's own card can be picked up and its details named.
- **Plan steps:** 3, 5 (names)
- **Acceptance criteria:** AC6, AC7, AC8, AC16, AC18
- **Demo:** in the game: click a loose card, turn it, bring it near, and read the names of its details
- **Done when:**
  - `make lint`, `heavy make models-check` (laptop only: approved descope)
  - Core: `HandHoldTests`, `ModelDataTests`
  - in engine: `HandViewTest`, `AssetsTest`, `ModelsTest`, `HoverTest`, `CardHoverTest`, `CardFitTest`, `PartsBoxTest`
  - frames: `HandViewFramesTest`, `LabelTest`
- **Notes:** starts only when 0017 is on main; merge `origin/main` in first. Remove the tests' own `hand.view` marks on the card.

### M6. Frame rate, documents, verify and PR

- **Status:** todo
- **Goal:** `make fps` also measures a held card and meets 60 fps; the README describes the hand view; the change is marked done and the whole check is green.
- **Plan steps:** 6, 7
- **Acceptance criteria:** AC19, AC20, AC21
- **Demo:** the frame-rate figures with a card held
- **Done when:**
  - Core: `FpsScriptTests`; in engine: `FpsBenchTest`, `FullLoopTest`
  - `make fps`, after asking Kieron (it opens a game window)
  - `heavy make check`, once, after asking Kieron
  - the `sdlc-verifier` subagent on `changes/0018-hand-view`, then the PR
- **Notes:** the PR's **To check by hand** lists Kieron's human check.

## Deviations from the plan

- Milestones run `make lint` and the suites named above, not `make local-check` (here the whole `make check`), which runs once in M6. Why: Kieron's rule of 15 Dec 2026 (run tests deliberately, big runs once per feature), as in 0017. A break elsewhere, or coverage under its floor, shows only in M6. Engineer decides: no.

## Flaky tests

None.

## Session log

- 16 Dec 2026: build plan drafted.
