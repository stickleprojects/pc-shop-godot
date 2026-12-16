# Intent: Make the in-engine tests fast again

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0017-test-speed

## Problem

`make test` is slow, and every change makes it slower. ADR 0001 says to review the decision when it takes more than 2 minutes. It passed that in change 0006, and plans have put it off ever since.

| When | In-engine tests |
|---|---|
| 0006 | 3 min 12 s |
| 0015 | 4 min 23 s |
| 0017, on the laptop | 6 min 57 s (290 tests) |
| CI on main, 16 Dec 2026 | 7 min 38 s (334 tests) |

In that CI run, the 879 core tests took under a second, and all of `make test` about 8 minutes.

- **A few tests take most of the time.** In the 0017 run, 43 of the 290 tests took 68% of it. Half of the tests took under 0.2 s.
- **Those tests play the game in real time.** They hold the screwdriver on each screw for a second, wait for screws to fall and the cover to travel, and swap the card. Many do it only to reach the moment they check.
- **Some repeat rules that the core tests already prove** (issue #86).
- **Nothing stops the time growing.** The only guard is a 15-minute limit on the whole run.

Kieron and the Claude sessions wait for these tests on a shared laptop and in CI, on every change.

## Proposed outcome

1. **`make test` takes 2 minutes or less in CI.**
2. **No check is lost.** Whatever the tests prove today is still proved, in the engine or in the core. A test that is removed or moved names the one that covers it now.
3. **The player's whole path is still tested.** At least one test plays the first job from start to finish with the mouse, at the game's normal speed, and each action (a screw, the cover, the card, the power switch) is still tested through the mouse.
4. **Tests start close to what they check,** for example with the cover already off or the card already swapped, instead of playing their way there.
5. **Godot tests don't repeat core rules.** Issue #86 is done, and the rule is in `CLAUDE.md` and `docs/review-rules.md`.
6. **It can't creep back.** `make test` fails when the in-engine tests go over a set time, and lists the slowest tests. The limit leaves room for a slow CI machine.
7. **The time before and after is recorded,** measured the same way.
8. **The game doesn't change.** It looks, sounds and plays as before, at the same speed.

## Affected users and systems

- **Players:** no change.
- **Kieron and Claude sessions:** shorter waits on the laptop and in CI, and a failed run when tests get too slow.
- **Tests:** the suites in `tests/Game` and their helpers in `tests/Game/Support`; core tests where a rule moves there.
- **Tools:** `make test`, `.runsettings`, and a check of the test times.
- **Documents:** ADR 0001 if its wording needs it, `CLAUDE.md`, `docs/review-rules.md` and the README's testing section.

## Constraints

- **Built before 0019 (a folder for each part),** whose build waits for this one because it changes many of the same tests.
- **A short trial comes first:** running the game's clock faster in tests could save a lot, but nobody has tried it. Tests that measure real durations must stay at normal speed.
- **If the trial shows that 2 minutes can't be reached without losing checks, the work stops** and Kieron decides.
- **No new flaky tests.** Faster tests pass reliably in repeated runs, on the laptop and in CI.
- **No GitHub workflow changes.** Splitting the tests across several CI machines is not part of this, because it wouldn't help on the laptop.

**Left out:** the frame tests (`make frames`, 2 min 32 s in the same CI run), the tooling tests and the audio test. `make check` runs them too, but they are not part of `make test`.

## Open questions

None. Kieron settled these on 17 Dec 2026:

- **Target:** 2 minutes for `make test` in CI, as ADR 0001 says.
- **Keeping it there:** going over the limit fails the run, not only warns.
- **When:** before 0019 is built.
