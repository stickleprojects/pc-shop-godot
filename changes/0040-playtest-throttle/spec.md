# Spec: Watch the playtest suite at a speed you choose

Intent: ./intent.md

## Summary

The feature playtest suite (`tests/InEngine/Playtest`) can be watched in a real window through a new `make playtest-watch` target. The run's pace is set where it starts by `PLAYTEST_SPEED` (the game clock as a multiple of real time) and `PLAYTEST_PAUSE_MS` (a pause after each step), with waits stretched at slow speeds. A small panel in the window, present only in this mode, changes the speed live (0.25x, 0.5x, 1x, 2x, fast), pauses and resumes, and single-steps, with the same actions on keys, and labels the current test and step. The pace, pause and step logic is plain code tested headless. `make playtest-suite`, `make test`, `make frames` and CI are unchanged. The README documents the command and controls. This is test-only: no game code changes.

The intent names parked commit `bfe246d` (local tag `local/0036-playtest-speed`) as the first step. It is not in this checkout, so the plan must recover or re-create it; the requirements below describe its behaviour, not its text.

## Requirements

- R1. `make playtest-watch` runs the playtest suite in a real window, holding the CPU lock and the quiet marker for the run.
- R2. `PLAYTEST_SPEED` sets the game clock as a multiple of real time at the start of a run, and `PLAYTEST_PAUSE_MS` sets a pause after each step. Waits are stretched so that a slow speed does not make a wait time out that passes at normal speed.
- R3. In the `make playtest-watch` window a panel shows buttons for the speeds 0.25x, 0.5x, 1x, 2x and fast, and changing one changes the speed of the run while it is playing.
- R4. The panel has pause and resume buttons: pausing holds the run at its next step, and resuming continues it.
- R5. The panel has a single-step button: while the run is held, one step runs and then the run holds again.
- R6. The same actions are on keys: space pauses and resumes, right arrow steps, up arrow raises the speed and down arrow lowers it, one notch of the speed set each.
- R7. The panel shows a label with the current test and the current step.
- R8. The panel's mouse use is not mistaken for the suite's fake mouse: the panel reacts to the real device only, and the suite's synthetic mouse events never press a panel button.
- R9. The panel exists only in the `make playtest-watch` window: it is absent in the game, in headless runs, in `make playtest-suite`, `make test`, `make frames` and CI.
- R10. `make playtest-suite`, `make test`, `make frames` and CI behave as before, with the same results and within the limits in `tests/time_limits.json`; no game code changes.
- R11. The pace logic (the speed set and its notches, what the pace does to a wait, what pause and a step release) is plain code tested headless, with no window.
- R12. The README documents, beside `make playtest-suite`, the command, the environment variables, the controls, and that it is a window, exclusive and never in CI.

## Acceptance criteria

- AC1 (R1): `make -n playtest-watch` shows the suite run in a window (no headless flag, no xvfb) through `tools/playtest_watch.sh`, which takes the CPU lock and the quiet marker, and releases them when the run ends.
- AC2 (R2): a headless test shows `PLAYTEST_SPEED=0.5` gives a pace of 0.5 and `PLAYTEST_PAUSE_MS=200` a pause of 200 ms after each step; with neither set the pace is 1 and the pause 0.
- AC3 (R2): a headless test shows a wait's timeout at speed 0.25 is stretched to at least four times its timeout at speed 1, and is unchanged at speed 1 and above.
- AC4 (R3): in the `make playtest-watch` window (checked by Kieron, steps listed in the plan), clicking each of the five speed buttons while a test plays changes how fast the run moves, and the label of the active speed follows.
- AC5 (R3): a headless test shows that setting each of the five speeds on the pace logic yields the speeds 0.25, 0.5, 1, 2 and the fast speed, and that the new speed applies to the waits that follow, not only at the start.
- AC6 (R4): a headless test shows that after pause, a step wait does not return until resume, and that after resume it returns.
- AC7 (R5): a headless test shows that while paused, one step releases exactly one waiting step, and a second waiting step stays held until a further step or a resume.
- AC8 (R4, R5): in the window (checked by Kieron), the pause, resume and step buttons hold, continue and advance the run as AC6 and AC7 describe.
- AC9 (R6): a headless test shows the key actions map space to pause and resume, right arrow to step, up to the next faster speed and down to the next slower, and that up at the fastest and down at the slowest speed stay where they are.
- AC10 (R6): in the window (checked by Kieron), pressing each of those keys does the same as its button.
- AC11 (R7): a headless test shows the label text is built from the current test name and step, for example "graphics card: undoing the bracket screw", and changes when the step changes.
- AC12 (R7): in the window (checked by Kieron), the label names the running test and step and follows the run.
- AC13 (R8): in the window (checked by Kieron), the suite's fake mouse moving and clicking across the panel's area presses no panel button, while the real mouse does.
- AC14 (R9): a headless test shows the panel is added only when the watch mode is set by `tools/playtest_watch.sh`; with it unset (as in `make playtest-suite`, `make test`, `make frames` and CI) no panel node is created and the pace is the unthrottled test clock.
- AC15 (R10): `make playtest-suite` exits 0 with the same tests passing as before this change, and `make test` exits 0 within the limit in `tests/time_limits.json`.
- AC16 (R10): `git diff main -- src/ .github/` lists no file under `src/` and no workflow file.
- AC17 (R11): the headless pace tests (AC2, AC3, AC5, AC6, AC7, AC9) run in `make test` or `make test-core` with no window and pass.
- AC18 (R12): the README has a section beside `make playtest-suite` that names `make playtest-watch`, `PLAYTEST_SPEED`, `PLAYTEST_PAUSE_MS`, each panel button and key, and states that it is a window, exclusive, and never in CI; `make check-docs` exits 0.

## Policy concerns

None. The security policy skill concerns user data, credentials, network access and dependencies; this change touches none, and uses Godot's own controls and the existing test clock (`docs/review-rules.md` rule 12, ADR 0006). The change is in `tests/InEngine`, `tools/`, `Makefile` and the README; `tools/` and `Makefile` are tooling paths, but the test code makes it a full-path change, as the intent says. A workflow file is not touched, so Kieron's workflow rule is not engaged.

## Out of scope

- Any change to game code or to what the player sees.
- Running the panel headless, in CI, in `make test` or in `make frames`.
- Stopping and restarting one test from the panel (see open questions).

## Open questions

For the product owner; the spec does not decide them. Where an answer is needed, the requirements above assume the first option.

- Speed steps: is 0.25x, 0.5x, 1x, 2x and fast the right set, or should the panel have a slider? (Assumed: the five steps.)
- Should single-step mean "one player action" (a drag, a screw, a click) or "one frame"? (Assumed: one step of the suite, that is one player action, as R5 and AC7 say.)
- Should the run be able to stop and restart one test from the panel, or is pause and step enough? (Assumed: pause and step are enough.)
- Parked commit `bfe246d` is not in this checkout, so the plan must recover it from Kieron's laptop or re-create it from R1 and R2.
