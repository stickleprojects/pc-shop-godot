# Trial: running the game's clock faster in tests (0021 M2, R6, AC7, AC8)

Machine: laptop Intel i7-8565U (8 threads), 15 GB, Linux 7.0, run through `heavy`, headless Godot 4.7.2 .NET, 17 Dec 2026. Times are the tests' own durations summed by `tools/test_times.py` (seconds). How: `SceneRunners.Load(scene, factor)` calls GdUnit4's `ISceneRunner.SetTimeFactor` (Engine.TimeScale). For the trial a temporary environment variable gave every suite the same factor (not committed); the committed code defaults to 1, and a suite names `TestClock.Fast` explicitly.

## What was built

- `SceneRunners.Load(scene, clockFactor)`: factor defaults to 1; the runner puts it back to 1 on disposal (checked by `ClockTest`).
- `TestClock.Fast` (4, from this trial), `TestClock.Normal`, `TestClock.AssertNormal()`.
- `ClockTest`: a fresh game scene has `Engine.TimeScale == 1` (AC17), and a faster clock is back to 1 after the runner is disposed.
- `tests/Game/kept_at_normal_clock.txt`: the 11 tests that measure a real duration; each calls `TestClock.AssertNormal()` first. `tools/tests/clock_guard_test.sh` (in `make test-tools`) fails when one does not, or names `TestClock.Fast` (AC8).

## Numbers: set A (4 slow suites: HandBack, PowerLights, Cover, InsideParts; 52 tests)

| Factor | Total (s) | Failures |
|---|---|---|
| 1 | 175.1 | 0 |
| 2 | 104.8 | 0 |
| 4 | 76.8 | 1 (`CoverTest.While_a_screw_is_in_a_drag_on_the_cover_shakes_it_and_clicks_but_does_not_move_it`) |
| 8 | 63.4 | 2 (that one, and `CoverTest.A_drag_on_the_cover_with_one_screw_still_in_is_just_as_locked`) |

Per suite (1x, 2x, 4x, 8x): HandBackTest 75.8, 39.9, 25.7, 19.7; CoverTest 41.3, 23.0, 16.2, 12.2; InsidePartsTest 25.2, 14.0, 9.2, 7.0; PowerLightsTest 32.9, 27.9, 25.7, 24.6 (it barely moves: see below).

## Numbers: set B (11 more suites: CardFit, PartsBox, Guards, HandView, ToolHover, CardRemoval, PauseMenu, Beep, FanSound, DataFixture, Stock; 120 tests)

| Factor | Total (s) | Failures |
|---|---|---|
| 1 | 222.5 | 0 |
| 4 | 88.5 | 0 |

Per suite (1x, 4x): HandViewTest 57.7, 22.4; PartsBoxTest 30.5, 11.2; GuardsTest 29.8, 11.5; ToolHoverTest 25.4, 11.4; CardFitTest 21.1, 8.1; CardRemovalTest 18.3, 6.6; BeepTest 11.5, 6.3.

## Reading

- Suites A and B are 398 s of the 436.5 s baseline. At 4x they take 165 s; the remaining 39 s of other suites would take about 15 s. Clock speed alone brings the laptop run to about 180 s, plus a fixed cost per test (scene load, frames), so CI would be near 190 s. **2 min is not reached by the clock alone**; M3 (start states, fixed test job) and M4 (merging, fewer drag playthroughs) must cut about 40% more. No check has to be dropped for that on this evidence, so the work goes on.
- 4x is the factor chosen: 2x leaves 28 s more in set A, 8x saves only 13 s more and breaks a second real-duration test. At 4x the only failure is a test that measures the cover's shake and click timing, which is on the kept list.
- Tests that wait with a real `Stopwatch` for the game's duration (`Wait.Until(... clock.Elapsed >= seconds ...)`, in `BenchHelpers` hold waits, `PowerLightsTest` disk LED watchers, `PauseMenuTest`, `BeepTest`) do not get faster at 4x: they wait the game's seconds in real time. `PowerLightsTest` stays at 25 s for that reason. M4 should scale those waits by `Engine.TimeScale` (or wait for the event) where the test is not on the kept list.

## Kept at normal speed (measure a real duration)

BeepTest: the dead card's tone lengths. CoverTest: the shake and click while a screw is in (2 tests). PauseMenuTest: the camera ignores the mouse while the menu is open (a real-time count). PowerLightsTest: the 3 hard disk LED tests that watch the whole start-up. PowerTest: the 3 tests that check the real delay. ScrewsTest: the half hold keeps its progress. Full names: `tests/Game/kept_at_normal_clock.txt`.

The duration tests pass at normal speed (39 tests run with `ClockTest`, all passed, 17 Dec 2026).

## Not done here

CI figures and the AC15 run URLs are filled in at M5.
