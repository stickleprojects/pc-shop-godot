# Build: Tools and the parts box: clearer tool handling and a box for removed parts

<!-- Stage 3 (Build), written by the /sdlc-build skill once plan.md is merged. It splits the plan into
milestones, one per session. The person reviews this file as a draft and approves it before any code
is written. After that, each session checks the previous one (committed, pushed, Done-when passing)
before starting its own milestone. -->

- **Change:** `changes/0008-tools-and-parts-box/` ([spec](spec.md), [plan](plan.md))
- **Branch:** each milestone merges as its own PR (plan.md, Steps: "4 milestones, one PR each"). M1, M2 and M3 come from `build/0008-tools-and-parts-box-m<n>`, cut from `build/0008-tools-and-parts-box` (for this file) merged with `origin/main` once the milestones they depend on have merged. M4, whose PR marks the change done, comes from `build/0008-tools-and-parts-box`: CI's plan-first check requires a PR from that branch to set `change.toml` to done. Every milestone merges `origin/main` in before its PR (merge commits, never rebase). M1 and M2 are built in parallel, each in its own worktree; each milestone branch edits only its own section of this file and adds its own session-log line.
- **Built against:** `origin/main` at `677b58d` (15 Dec 2026)
- **Coverage:** `make coverage`, run by `make test` (and so by `make local-check` and `make check`); Core (`tests/Core`): 90% lines, 80% branches as the floor, and no lower than its figures on `origin/main` when each milestone starts; analyzer (`tests/Analyzers`): 90% lines, 80% branches, unchanged. `src/Game` has no line coverage (plan.md Descopes, approved).
- **First demo:** after M1: with the screwdriver chosen, the hover names only what it can act on (screws, holes, the power switch), a right-click puts the screwdriver down, and the power switch works with either tool. After M3 the removed card goes into a parts box on the bench.
- **Locked tests:** none
- **Status:** PR open (#67)
- **Approved:** Kieron, 15 Dec 2026 ("agree with the plan and recommendations on delivery")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

### M1. Tools (R1 to R5)

- **Status:** done (0dc6e11, 15 Dec 2026, Core 557 + analyzer 77 xUnit, 199 in-engine, 33 frames; make coverage passes, Core above its floor); AC7 and AC8 were only partly tested until M4 (see M4 notes)
- **Goal:** one rule for what a tool works on (`ToolUse`), the hover that follows the tool, right-click to put the tool down, and the power switch answering every tool.
- **Plan steps:** 1
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC7b, AC7c, AC8, AC9, AC10, AC11, AC12, AC23 (partial: `ToolInHand`, `HandForCover`, `CoverMustBeOff`), AC25 (this milestone's `make check`)
- **Demo:** choose the screwdriver: only screws, empty holes and the power switch outline and get a label; the cover refuses it with "pick the hand to move the cover"; a right-click anywhere puts it down; the switch toggles the power with either tool; with the hand, the bin, the cover, cards and the dressing parts are named.
- **Done when:**
  - `make local-check`
  - `heavy make test-game FILTER="RightClickTest|ToolHoverTest|PowerTest|HoverTest|CoverTest|ToolbarTest|PauseMenuTest|CaptureGuardTest"`, and `heavy make frames` for `PanelsFramesTest` (a frame suite: it draws, so it cannot run headless; run headless it waited for the 15-minute session timeout until `CaptureGuardTest`'s guard made it fail at once)
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~ToolUseTests|FullyQualifiedName~PointerClickTests|FullyQualifiedName~MachineTests|FullyQualifiedName~CardGuardTests|FullyQualifiedName~RefusalTests|FullyQualifiedName~ToolStateTests"`
  - `make test-tools` (the `scope_test.sh` probes: no direct tool comparison, no key event in the right-click code)
  - `env -u GODOT -u GODOT_BIN make coverage`
- **Notes:** first commit is the mechanical rename `Tool.None` to `Tool.Hand`, with no behaviour change. README controls table updated here.

### M2. The parts box model (R10)

- **Status:** done (4080928, 15 Dec 2026, AssetsTest 14 passed, no Core change so coverage unchanged)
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
- **Build notes (M2):**
  - `build_parts_box()` in `tools/make_models_blend.py`: outside 0.17 x 0.27 x 0.06 m, walls 8 mm, floor 6 mm, `case_dark` walls with a 4 mm `bench` rim; `parts_box_floor` is an unlabelled child covering the inside (0.154 x 0.254 m). `place.parts_box` at (0.79, -0.06, 0) on the bench, no rotation (the box is already long front to back). `place.loose_card.2` stays.
  - `models.blend` regenerated from the script; export changed only `bench.glb` and added `parts_box.glb` (the other six `.glb` byte-identical).
  - `tools/models_check.sh`, `make models-check`, `tools/tests/models_check_test.sh` (not in `make test-tools`: it needs Blender, which CI lacks), `docs/model-data.md`, `AssetsTest` (3 new cases), `tests/Game/Support/ModelPoints.cs`.
  - **Recorded runs (the PR quotes these; CI has no Blender):** `heavy make models-check` printed `models-check: every .glb matches models.blend` (exit 0). `heavy tools/tests/models_check_test.sh` printed `PASS passes_on_the_committed_models`, `PASS fails_on_a_changed_glb` (a byte appended to `parts_box.glb`: exit 1, names `parts_box.glb differs`), `PASS fails_on_a_missing_glb`.
  - `make local-check` run: lint, `make test`, `make frames` (32 passed) all green; its last step `make audio` failed with "D-Bus name org.PulseAudio1 already taken" in `reports/audio/pulseaudio.log`, because the parallel M1 worker's private PulseAudio was running. It is environmental, unrelated to this change (no audio touched); to re-run once M1's audio run is over.
  - The box's place (0.79, -0.06, 0) is the plan's proposal; the in-frame and clearance tests are M3's.

### M3. The parts box in play (R6 to R9)

- **Status:** done (55ae8e9, 15 Dec 2026, Core 574 + analyzer 77 xUnit, M3 filter 74 in-engine, 34 frames; Core 99.75% lines / 97.72% branches)
- **Goal:** the box in the game: a removed card goes into it, a card in it can be lifted back to the slot or the bin, and the rest place holds only the bought card.
- **Plan steps:** 3
- **Acceptance criteria:** AC13, AC14, AC15, AC16, AC17, AC18, AC19, AC20, AC21b (the M3 `models-check` run), AC24, R7 "where it can be seen" (`PartsBoxFramesTest`), "box clear of the cover" (`PartsBoxTest`)
- **Demo:** pull the dead card with the hand and let go anywhere: it lies in the open box beside the bench; take the working card, fit it; drag either card out of the box to the slot or the bin.
- **Done when:**
  - `make lint`, `make coverage`, `make test-tools`, `make validate` (replacing `make local-check`; see Deviations)
  - `heavy make test-game FILTER="PartsBoxTest|ToolHoverTest|StockTest|CardRemovalTest|AssetsTest|PrimeTest|CardFitTest|GuardsTest|SceneDressingTest"`
  - `heavy make frames`
  - `heavy make models-check`
  - `git grep -n "RestCards\|Hand.Spots\|loose_card.2\|loose_card_2" -- src tools tests` prints nothing
  - Core: `PartsBoxTests`, `PartsBoxLayoutTests`, `RestPlaceTests`, `CardCarryTests`, `StockTests`
- **Notes:** needs M1 and M2 merged. Renames `Hand` to `RestPlace` in its own commit. If the box's proposed place fails the in-frame, no-HUD or cover-clearance tests, move it within the plan's limits and record the new place here and under Deviations.

### M4. The whole loop and close (R11)

- **Status:** done (15 Dec 2026, FullLoop|Guards|Stock|Beep 22 in-engine, Core 574 + analyzer 77 xUnit, Core 99.75% lines / 97.72% branches; test-tools, lint, validate pass; PR and CI `check` to follow)
- **Goal:** the full loop played with mouse events only, every guard's message checked, and the change closed.
- **Plan steps:** 4
- **Acceptance criteria:** AC22, AC23, AC23b, AC25, the Coverage row, the All row
- **Demo:** nothing new; the loop plays end to end.
- **Done when:** (the laptop list Kieron agreed on 15 Dec 2026, once each; see Deviations)
  - `heavy make test-game FILTER="FullLoopTest|GuardsTest|StockTest|BeepTest"`
  - `make coverage`, `make lint`, `make test-tools`, `make validate`
  - `make sync-changes CHANGE=0008-tools-and-parts-box STATUS=done FIX=1`, and the roadmap row marked done
  - the `sdlc-verifier` subagent on `changes/0008-tools-and-parts-box`, then the PR
  - CI's required `check` on the PR (AC25): the full in-engine run, the frame suites and the audio check
- **Notes:** needs M3 merged. This milestone's PR comes from `build/0008-tools-and-parts-box` and sets `change.toml` to done.
- **Gap found by the verifier, closed in M4 (15 Dec 2026):** M1 left AC7 (screwdriver) and AC8 (hand) only partly tested: the screwdriver was never hovered over `reset_button`, `turbo_button`, `badge_386`, `isa_slot`, `monitor`, `bay_525_lower`, `leds`, `key_lock`, `psu_fan_grille`, `psu_vents`, `slot_covers` or `card_connectors`, and the hand never over `badge_386`, `isa_slot` or `monitor`; HoverTest's screwdriver case filters its list with the rule under test. Closed in `ToolHoverTest` from `tests/Game/Support/DressingParts.cs`, an explicit list of every dressing part: the hand outlines and names each; the screwdriver, at the same point where the hand has just been shown to name the part, hovers nothing; a completeness test fails if a labelled dressing node in the scene is not listed (it found `screen`, which nobody had listed). Counts: ToolHoverTest 15 passed (12 before), plus HoverTest in the final run.

## Deviations from the plan

- One PR per milestone, as plan.md's Steps say, rather than the skill's one PR for the whole build: the plan is the approved record of this, and Kieron approved it on 15 Dec 2026. Engineer decides: no.
- M1, 15 Dec 2026: **which tools work on a part is declared by the part, not by a central table.** Kieron, approving the build plan: "please do ensure 'what tool is needed for this part' supports multiple tools and is linked to the part and not a massive if statement somewhere central". So plan.md's `ToolUse.WorksOn(Tool, ThingKind)` table is not one central `switch` or `if` chain. Each kind of thing declares the set of tools that work on it, beside its own definition in Core (for example a `Thing` descriptor per kind with an `AcceptedTools` set, a set so that several tools can work on one part, as every tool does on the power switch). `ToolUse.Acts(tool, thing)` and `ToolUse.Hovers(tool, thing, ready)` only look the tool up in that set; they never branch on the kind or the tool. Adding a tool or a part touches only that part's declaration. The behaviour, the table's values and every Verification row are unchanged: `ToolUseTests` still checks every (tool, kind) pair against the plan's table. A guard keeps it that way where one can (a `scope_test.sh` probe or an analyzer rule against a `switch`/`if` over `ThingKind` or `Tool` in `ToolUse`). Engineer decides: no (Kieron asked for it).

- M3, 15 Dec 2026: `make local-check` is not run on the laptop. The targeted runs in M3's Done when replace it; the full in-engine run and `make audio` run in CI's required `check`. Decided by Kieron in session ("approved"), under the rule to run tests deliberately. Engineer decides: no.
- M3, 15 Dec 2026: **the parts box moved** from (0.79, -0.06) to (0.775, 0.15) in `tools/make_models_blend.py` (bench y; `place.parts_box`). At the proposed place the box's right edge was at x = 674 px at the whole-bench view, 34 px out of the 640 px frame, and nearer the axis was not possible (its nearest point was already at the cover's sweep). Moving it back (towards the wall) lets it come in: now x 526 to 626 px, nearest point 0.69 m from the axis (sweep 0.68 m), far edge 0.86 m (bench top 0.90 m). The cover-clearance test (cover triangles against the box's bounds at every yaw step and every step of the trip) passes. Because further back is higher on screen, the box's rect now starts above the middle of the frame, so the "bottom-right quadrant" test checks the rect's centre, not its whole rect (centre y about 244 of 480). Decided by Kieron in session, 15 Dec 2026, from the frame `parts_box_dead_card.png` (chose "Accept the new place"); the PR lists it for approval on GitHub.
- M4, 15 Dec 2026: `make local-check`, `heavy make check`, `heavy make frames` and `heavy make models-check` are not run on the laptop. The targeted runs in M4's Done when replace them, CI's required `check` does the full run (AC25), and M4 touches no model, so M3's `models-check` run stands. If M4 turns out to change game code or models, the list goes back to Kieron first. Decided by Kieron in session ("m4 tests agreed"), under the rule to run tests deliberately.

## Flaky tests

- None from this change. `make audio` is flaky on `origin/main` too (15 Dec 2026, M1: 8 of 14 runs failed on this branch and 3 of 10 on `a8aa60c`, "heard 3 sound(s), wanted the beep's 3 tone(s) and then the click"). Change 0010-flaky-tone-check (#59) owns the fix; this change touches no audio.

## Session log

- 15 Dec 2026: drafted the build plan (4 milestones).
- 15 Dec 2026: Kieron approved the build plan, with the per-part tool rule (Deviations).
- 15 Dec 2026: M1 built (`build/0008-tools-and-parts-box-m1`): `ThingKind` declares each part's tool set, `ToolUse` only looks it up, guarded by scope_test.sh probes (with planted faults in run.sh).
- 15 Dec 2026: M2 built (parts box model, models-check); see its notes.
- 15 Dec 2026: M3 built (`build/0008-tools-and-parts-box-m3`): the box in play, one rest place, `Hand` renamed `RestPlace`; see its notes.
- 15 Dec 2026: M4 built (`build/0008-tools-and-parts-box`): `FullLoopTest` through the parts box, a tool-in-hand guard test for a boxed card, scope_test.sh checks the beep timings; change set to done.
