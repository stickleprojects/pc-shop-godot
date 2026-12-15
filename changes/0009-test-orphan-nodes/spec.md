# Spec: The in-engine tests leave their scenes behind as orphan nodes (bug)

<!-- Stage 2 (Design) for a bug. A short spec generated from bug.md: what must be true once
it's fixed, and one acceptance test per symptom. The plan's first step is the failing test. -->

Bug: ./bug.md

The cause, found on main at `a128a27` from each test's own result (the TRX file `dotnet test` writes): 67 of the 179 in-engine tests report orphan nodes. 64 report 161, the nodes of one bench scene: each loads a scene with GdUnit4's `ISceneRunner.Load(path)`, whose `autoFree` is false by default, so disposing the runner takes the scene out of the tree but never frees it (89 of the 160 runners were never disposed at all). `CardRemovalTest.A_card_let_go_nearest_each_loose_card_place_rests_on_that_place` loads it twice and reports 322. Loading the same test's scene with `autoFree: true` left it with none. The other two report 1, from game code: `SoundPlayer` creates its `AudioStreamPlayer` in a property initializer and only makes it a child in `Setup`, so a sound player freed before it was set up (`ProjectSettingsTest.Main_scene_loads`, which instantiates the main scene without putting it in the tree, and `SoundLogTest.A_player_that_was_never_set_up_refuses_to_play`) leaves its player behind.

## Requirements

- R1. No in-engine test, in `make test-game` or `make frames`, leaves orphan nodes: every scene a test loads to run is freed by the end of that test, whether the test passes or fails.
- R2. A `SoundPlayer` freed before it was set up leaves no orphan node: its audio player is freed with it.
- R3. A test run in which any test leaves orphan nodes fails, naming each such test and its count, in `make test-game` and in `make frames`. A run that wrote no results fails too, so the check can't pass by not looking.

## Acceptance criteria

- AC1 (R1, R2, R3): `make test-game` on main, with the orphan check (`tools/orphan_check.py` on the run's `reports/game.trx`), fails and names the 67 tests above; after the fix it reports "no test left orphan nodes" and passes. `make frames` does the same for the frame suites, on `reports/frames.trx`.
- AC2 (R2): `ProjectSettingsTest.Main_scene_loads` and `SoundLogTest.A_player_that_was_never_set_up_refuses_to_play` are among the tests AC1's check names on main, with 1 orphan node each, and not after the fix.
- AC3 (R3): `tools/tests/orphan_check_test.sh` (in `make test-tools`): a results file with no orphan reports passes; one where tests report orphan nodes fails, naming each such test with its largest count and no clean test; a missing results file and one with no results both fail.

## Out of scope

- The Godot runtime host's failing exit after every result was reported (134, SIGABRT, in CI run 49415414783; 137, a forced kill after a hang at shutdown, locally on main). Whether the orphaned scenes cause it is a hypothesis this fix tests but doesn't promise; the PR reports what the runs showed. Tolerating that exit (GdUnit4's `TolerateExitCodeAfterCompletion`) is not a fix and is not used.
