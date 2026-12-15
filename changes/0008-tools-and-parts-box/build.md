# Build: Tools and the parts box: clearer tool handling and a box for removed parts

<!-- Stage 3 (Build), written by the /sdlc-build skill once plan.md is merged. It splits the plan into
milestones, one per session. The person reviews this file as a draft and approves it before any code
is written. After that, each session checks the previous one (committed, pushed, Done-when passing)
before starting its own milestone. -->

- **Change:** `changes/0008-tools-and-parts-box/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0008-tools-and-parts-box` (see Question 1 for one PR per milestone)
- **Built against:** `origin/main` at `677b58d` (15 Dec 2026)
- **Coverage:** `make coverage`, run by `make test` (and so by `make local-check` and `make check`); Core (`tests/Core`): 90% lines, 80% branches as the floor, and no lower than its figures on `origin/main` when each milestone starts; analyzer (`tests/Analyzers`): 90% lines, 80% branches, unchanged. `src/Game` has no line coverage (plan.md Descopes, approved).
- **First demo:** after M1: with the screwdriver chosen, the hover names only what it can act on (screws, holes, the power switch), a right-click puts the screwdriver down, and the power switch works with either tool. After M3 the removed card goes into a parts box on the bench.
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **One PR per milestone, or one PR for the build?** plan.md's Steps say "4 milestones, one PR each, as 0006 did", but this skill ends every build in exactly one PR. Options: (a) **one PR per milestone, as plan.md says and 0006 did (recommended):** M1 and M2 can be built and merged in parallel, each PR stays small to review, and the in-engine tests (about a minute more each) run per PR; only the last milestone's PR (M4, from `build/0008-tools-and-parts-box`) marks the change done, because CI's plan-first check wants that from the change's own branch; M1 to M3 come from `build/0008-tools-and-parts-box-m<n>`; (b) one PR at the end from `build/0008-tools-and-parts-box`: one big review, and M1 and M2 cannot run in parallel on separate branches without merging into the build branch.
2. **Merge `origin/main` before each milestone's PR?** Plan Risks say 0007-early-export is being built alongside. Recommended: yes, each milestone merges `origin/main` first (merge commits, never rebase), as the plan says. No decision needed unless you object.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

### M1. Tools (R1 to R5)

- **Status:** todo
- **Goal:** one rule for what a tool works on (`ToolUse`), the hover that follows the tool, right-click to put the tool down, and the power switch answering every tool.
- **Plan steps:** 1
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC7b, AC7c, AC8, AC9, AC10, AC11, AC12, AC23 (partial: `ToolInHand`, `HandForCover`, `CoverMustBeOff`), AC25 (this milestone's `make check`)
- **Demo:** choose the screwdriver: only screws, empty holes and the power switch outline and get a label; the cover refuses it with "pick the hand to move the cover"; a right-click anywhere puts it down; the switch toggles the power with either tool; with the hand, the bin, the cover, cards and the dressing parts are named.
- **Done when:**
  - `make local-check`
  - `heavy make test-game FILTER="RightClickTest|ToolHoverTest|PowerTest|HoverTest|CoverTest|ToolbarTest|PauseMenuTest|PanelsFramesTest"`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~ToolUseTests|FullyQualifiedName~PointerClickTests|FullyQualifiedName~MachineTests|FullyQualifiedName~CardGuardTests|FullyQualifiedName~RefusalTests|FullyQualifiedName~ToolStateTests"`
  - `make test-tools` (the `scope_test.sh` probes: no direct tool comparison, no key event in the right-click code)
  - `env -u GODOT -u GODOT_BIN make coverage`
- **Notes:** first commit is the mechanical rename `Tool.None` to `Tool.Hand`, with no behaviour change. README controls table updated here.

### M2. The parts box model (R10)

- **Status:** todo
- **Goal:** `parts_box.glb` made by `tools/make_models_blend.py`, `place.parts_box` on the bench, and `make models-check` to prove the committed `.glb` files match `models.blend`.
- **Plan steps:** 2
- **Acceptance criteria:** AC21, AC21b (partial: the laptop run is recorded in the PR; the CI part is `AssetsTest`)
- **Demo:** `parts_box.glb` opens in Godot, an open box labelled "Parts box"; `bench.glb` carries `place.parts_box` (the game does not use it yet).
- **Done when:**
  - `make local-check`
  - `heavy make test-game FILTER=AssetsTest`
  - `heavy make models-check`
  - `tools/tests/models_check_test.sh` (a passing run, and a tampered copy that must fail)
- **Notes:** Blender runs through `heavy`; every other `.glb` must re-export byte-identical. `place.loose_card.2` stays until M3. The box's human check (style) is for Kieron on this PR's frames. Independent of M1: can be built in parallel.

### M3. The parts box in play (R6 to R9)

- **Status:** todo
- **Goal:** the box in the game: a removed card goes into it, a card in it can be lifted back to the slot or the bin, and the rest place holds only the bought card.
- **Plan steps:** 3
- **Acceptance criteria:** AC13, AC14, AC15, AC16, AC17, AC18, AC19, AC20, AC21b (the M3 `models-check` run), AC24, R7 "where it can be seen" (`PartsBoxFramesTest`), "box clear of the cover" (`PartsBoxTest`)
- **Demo:** pull the dead card with the hand and let go anywhere: it lies in the open box beside the bench; take the working card, fit it; drag either card out of the box to the slot or the bin.
- **Done when:**
  - `make local-check`
  - `heavy make test-game FILTER="PartsBoxTest|ToolHoverTest|StockTest|CardRemovalTest|AssetsTest|PrimeTest|CardFitTest|GuardsTest|SceneDressingTest"`
  - `heavy make frames`
  - `heavy make models-check`
  - `git grep -n "RestCards\|Hand.Spots\|loose_card.2\|loose_card_2" -- src tools tests` prints nothing
  - Core: `PartsBoxTests`, `PartsBoxLayoutTests`, `RestPlaceTests`, `CardCarryTests`, `StockTests`
- **Notes:** needs M1 and M2 merged. Renames `Hand` to `RestPlace` in its own commit. If the box's proposed place fails the in-frame, no-HUD or cover-clearance tests, move it within the plan's limits and record the new place here and under Deviations.

### M4. The whole loop and close (R11)

- **Status:** todo
- **Goal:** the full loop played with mouse events only, every guard's message checked, and the change closed.
- **Plan steps:** 4
- **Acceptance criteria:** AC22, AC23, AC23b, AC25, the Coverage row, the All row
- **Demo:** nothing new; the loop plays end to end.
- **Done when:**
  - `make local-check`
  - `heavy make check`
  - `heavy make models-check`
  - `heavy make frames`
  - `make test-tools`, `make validate`
  - `make sync-changes CHANGE=0008-tools-and-parts-box STATUS=done FIX=1`, and the roadmap row marked done
  - the `sdlc-verifier` subagent on `changes/0008-tools-and-parts-box`, then the PR
- **Notes:** needs M3 merged. This milestone's PR comes from `build/0008-tools-and-parts-box` and sets `change.toml` to done.

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 15 Dec 2026: drafted the build plan (4 milestones).
