# Intent: Watch the playtest suite at a speed you choose

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0033-playtest-throttle

## Problem

Change 0036 added a feature playtest suite (`tests/InEngine/Playtest`, run by `make playtest-suite`) that plays the take-out-and-refit feature through the real mouse, camera and screwdriver, the way Kieron plays it. It found four defects the regression tests had missed. A person can only judge it by watching it, and today it can't be watched: in a window it runs on the test clock and flickers through 13 tests in about two minutes, and the speed is fixed before it starts.

A first answer already exists but was kept out of 0036's PR (Kieron, 21 Dec 2026: "dont include throttle in 235 lets draft its own intent after"): commit `bfe246d`, parked under the local tag `local/0036-playtest-speed`. It adds `PLAYTEST_SPEED` (the game clock as a multiple of real time), `PLAYTEST_PAUSE_MS` (a pause after each step), a `make playtest-watch` target that runs the suite in a real window while holding the CPU lock and the quiet marker, and a longer wait timeout at slow speeds (`Wait.StretchedFor`). Kieron ran it at half speed and said it worked. What it lacks is a control while it plays: the speed is chosen before the run, and nothing can pause it or step it.

## Proposed outcome

1. **A throttle on screen, in the `make playtest-watch` window only.** A small panel in a corner of the window with buttons for speed (0.25x, 0.5x, 1x, 2x and fast), pause and resume, and single-step (do one step, then hold), and the same actions on keys (space pauses, right arrow steps, up and down change the speed). It works with the mouse or the keyboard, and changes the speed of a run while it is playing.
2. **A label of what is happening:** the current test and the current step (for example "graphics card: undoing the bracket screw"), so a viewer can follow the run.
3. **The parked commit `bfe246d` is the first step:** `PLAYTEST_SPEED`, `PLAYTEST_PAUSE_MS`, `make playtest-watch` and the stretched waits. The panel then changes the same pace live, so the environment variables only set where a run starts.
4. **Nothing else changes.** `make playtest-suite`, `make test`, `make frames` and CI behave exactly as today, in the same times. The panel exists only in the `make playtest-watch` window, never in the game, never headless, never in CI.
5. **Checked headless where it can be:** the speed, pause and step logic (what the pace does to a wait, what a step releases) is tested without a window. How the panel looks and feels is checked by Kieron in the window, and the plan says which steps.
6. **Documented** in the README beside `make playtest-suite`: the command, the controls, that it is a window, exclusive and never in CI.

## Affected users and systems

- Kieron and the developers and PO who watch playtests: the suite becomes something a person can follow and judge.
- `tests/InEngine/Playtest` and `tests/InEngine/Support` (`PlaytestPace`, `Wait`, `PlayerHands`), `tools/playtest_watch.sh`, the `Makefile` and the README. No game code, no change to what the player sees.
- The shared laptop: `make playtest-watch` is a window, so it is exclusive like `make play` and `make fps`.

## Constraints

- Test-only: no game feature changes. The code is in `tests/InEngine`, which is outside the repo's `Tooling paths:`, so this takes the full path (intent, spec, plan, build), not the tooling path.
- Not in CI or in `make test`: the panel needs a window, so it can't be tested there.
- The suite drives a fake mouse in the same window: the panel's mouse use must not be confused with the suite's (the plan decides how, for example by reading the real device only).
- Follow `docs/review-rules.md` rule 12 and ADR 0006: use Godot's own controls and `Engine.TimeScale` or the existing test clock before writing anything.
- Kieron: no new development ran ahead of 0036 and 0038 catching up on the retrofitted gameplay tests; 0036 has merged.

## Open questions

- Speed steps: is 0.25x, 0.5x, 1x, 2x and fast the right set, or should the panel have a slider?
- Should single-step mean "one player action" (a drag, a screw, a click) or "one frame"?
- Should the run be able to stop and restart one test from the panel, or is pause and step enough?
