# Spec: Make the in-engine tests fast again

Intent: ./intent.md

## Summary

The in-engine tests (`tests/Game`, run by `make test`) take about 7 min 38 s in CI. This change brings them to 2 minutes or less in CI without losing any check: tests start close to what they check instead of playing their way there, rules the core tests already prove are not repeated in engine, and a test of the game's clock speed is tried first. The player's whole path is still played once at normal speed, and each action is still tested through the mouse. `make test` then fails when the in-engine tests go over a set time and lists the slowest tests, and the times before and after are recorded the same way. The game itself does not change.

## Requirements

- R1. `make test` completes in 2 minutes or less in CI, measured as the in-engine test run.
- R2. No check is lost: everything the in-engine tests prove before the change is still proved after it, in the engine or in the core. Each test that is removed or moved names the test that covers it now.
- R3. At least one in-engine test plays the first job from start to finish with the mouse at the game's normal speed.
- R4. Each player action (a screw, the cover, the card, the power switch) is still tested through the mouse.
- R5. Tests that do not check the way to a state start at that state (for example with the cover already off or the card already swapped) instead of playing their way there.
- R6. A short trial of running the game's clock faster in tests is done and its result recorded. Tests that measure real durations stay at normal speed.
- R7. In-engine tests do not repeat rules that the core tests already prove (issue #86), and this rule is written in `CLAUDE.md` and `docs/review-rules.md`.
- R8. `make test` fails when the in-engine tests take longer than a set time, and it lists the slowest tests. The limit leaves room for a slow CI machine.
- R9. The in-engine test time before and after the change is recorded, measured the same way.
- R10. The game does not change: it looks, sounds and plays as before, at the same speed.
- R11. The faster tests are not flaky: they pass in repeated runs, on the laptop and in CI.
- R12. No GitHub workflow file is changed.

## Acceptance criteria

- AC1 (R1): The in-engine test run in CI (`make test`) takes 120 s or less, read from the CI log of the change's PR.
- AC2 (R2): A table in the change folder lists every in-engine test that was removed, merged or moved, and for each names the test (in the engine or the core) that now covers it; `make test` passes after the change, and every named test exists.
- AC3 (R2): The core tests (`make coverage`) still pass at 90% lines and 80% branches, including any test added where a rule moved to the core.
- AC4 (R3): An in-engine test, using real mouse input at the game's normal clock speed, plays the first job from start to finish (open the machine, find and fix the fault, close it up, power on) and passes.
- AC5 (R4): For each of the screw, the cover, the card and the power switch, an in-engine test performs the action through the mouse and checks the result; the four tests pass.
- AC6 (R5): Each in-engine test that does not check how a state is reached starts at that state through a shared helper in `tests/Game/Support/`; a list in the change folder shows each such test and its helper, and the suites still pass.
- AC7 (R6): A trial note in the change folder gives the time saved by running the game's clock faster in tests and the tests that were kept at normal speed because they measure real durations.
- AC8 (R6): Every test that measures a real duration (for example a screw's hold time) runs at the game's normal clock speed, and passes.
- AC9 (R7): No in-engine test asserts a rule that a core test also asserts; a list in the change folder shows each repeat that issue #86 names and what was done with it, and issue #86 is closed by the PR.
- AC10 (R7): `CLAUDE.md` and `docs/review-rules.md` each state that in-engine tests do not repeat core rules.
- AC11 (R8): With the in-engine tests made slower than the set limit (a test that sleeps past it), `make test` exits non-zero, and its output lists the slowest tests.
- AC12 (R8): With the in-engine tests inside the limit, `make test` exits 0, and the limit is at least 1.5 times the measured CI time after the change.
- AC13 (R9): The README's testing section (or the change folder) records the in-engine test time before and after, with the command and the machine used for both, and the two numbers match the CI logs.
- AC14 (R10): The frame suites (`make frames`) pass unchanged against the existing reference images, and no file under `assets/` or `src/Game` changes behaviour for the player; the diff of `src/Game` is limited to what testing needs.
- AC15 (R11): The in-engine suites run 5 times in a row on the laptop and 3 times in CI with no failure.
- AC16 (R12): The diff of the change touches no file under `.github/workflows/`.

## Policy concerns

None. I checked the security policy skill: this change adds no user data, credentials, network access, authentication or external dependencies.

One tension to note for the product owner, not a policy conflict: AC1 and AC12 depend on CI speed, which the change does not control. The limit in R8 is meant to absorb this.

## Out of scope

- The frame tests (`make frames`), the tooling tests and the audio test. `make check` runs them, but `make test` does not.
- Splitting the tests across several CI machines, and any GitHub workflow change.
- Any change to what the player sees, hears or does.
- The part folders of change 0019, which is built after this one.
- If the trial shows that 2 minutes cannot be reached without losing checks, the work stops and Kieron decides; no check is dropped to meet R1.
