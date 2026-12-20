# Spec: Lay out the .NET projects the standard way, starting with a spike

Intent: ./intent.md

## Summary

The change has two parts, in order. First a spike, in a throwaway Godot .NET project outside this repo, proves that a game folder and a sibling in-engine test project (each with its own `project.godot`) build and test with GdUnit4Net 5.1.0-rc7, that the export carries no test code, that audio code can live in its own namespace folder or project and still be tested, and that GdUnit4Net can run Godot for the audio check. Its findings are written up in the change folder, and Kieron sees them before any pc-shop code moves. Then the migration, as the findings allow: the in-engine tests move to their own project, the game moves to its own folder, the audio code gets its own folder (or project) with the audio check as a filtered test run, and the audio judging code leaves the game. Every existing command keeps working and `make test` stays inside `tests/time_limits.json`.

## Requirements

Spike:

- R1. A spike project outside the pc-shop repo has a game folder (`project.godot` and the game's `.csproj` together) and a sibling test folder (its own `project.godot` and test `.csproj`, with a `ProjectReference` to the game). One `dotnet build` of a solution builds both, and `dotnet test` runs the tests headless.
- R2. The spike's game export contains no test code and no test packages.
- R3. The spike has audio code in its own folder and namespace inside the game, and if possible in its own project referenced by the game. The test project tests it, including a `Node` script attached in a scene by its path. The findings say what works and what does not.
- R4. The spike has a test that plays sound through a Godot instance GdUnit4Net starts and stops, sent to a private PulseAudio null sink, then records it and judges the recording inside the test. The findings say how much of `audio_test.sh`'s process handling this replaces.
- R5. The spike's findings (what worked, what didn't, the versions used) are written in the change folder and are available to Kieron before any pc-shop code moves. The spike changes no pc-shop code. Each of the spike's headless runs goes through `~/.local/bin/heavy` and no audio plays to the speakers.

Migration:

- R6. The in-engine tests live in their own test project with its own folder and `project.godot`. `PcShop.csproj` has no test packages, no `WithTests` condition and no `Compile Remove` list.
- R7. The game sits in its own folder with its `project.godot`. Every project has a folder of its own, and all are listed in the root solution.
- R8. The audio code lives in its own namespace folder (or project), and the audio check runs as a filtered set of tests (for example `dotnet test --filter Category=Audio`), not as a hand-built pair of projects in a shell script.
- R9. Code the game does not use leaves Core: ToneCheck, ToneEnvelope, WhirrCheck and AudioSequence move into the audio tests or a library of their own. SoundLog stays in the game.
- R10. The paths the audio check depends on are named in a few folder patterns. The Audio workflow's path filter uses them, so the audio job runs only when they change. A guard test fails if audio code appears outside them.
- R11. `make test`, `make audio`, `make frames`, `make test-job`, `make play`, `make fps`, the export and the release work as before, and `make test` stays inside `tests/time_limits.json`.
- R12. Every file that names the old paths is updated: the `Makefile`, `tools/*.sh`, `tools/fetch_godot.sh`'s worktree copy, `.sdlc-local/hooks`, `export_presets.cfg`, `.runsettings`, `PcShop.sln`, the analyzer and coverage settings, `.github/actions/setup-stack`, README, CLAUDE.md, `docs/review-rules.md` and ADR 0001 where they name the layout. The workflow edits (the Audio workflow's path filter, `setup-stack`, the Release workflow) are prepared for Kieron to push and are not pushed by Claude.
- R13. Godot and GdUnit4Net stay at their pinned versions unless the spike shows a newer one is needed and Kieron agrees.
- R14. Nothing a player sees changes.
- R15. The target structure document names the namespaces of the domain, Core, controller, presentation, game and test code and says which code goes in each. The domain (`src/Domain`) holds the business base classes and interfaces, Core the implementations and wiring; the game and, later, the part workbench only wire Godot to the controller and presentation. Each namespace has its folder from the first build PR, empty if need be, and CLAUDE.md points to the document. Code moves into its namespace as it is touched, and this change moves whatever is left.

## Acceptance criteria

- AC1 (R1): In the spike, one `dotnet build` of its solution exits 0 and builds the game project and the test project, which sit in separate folders, each with its own `project.godot`, and the test `.csproj` has a `ProjectReference` to the game `.csproj`.
- AC2 (R1): In the spike, `dotnet test` exits 0 with at least one test run headless inside Godot, which loads a scene from the game project.
- AC3 (R2): The spike's export of the game, listed after export, has no file from the test project and no `gdUnit4`, `Microsoft.NET.Test.Sdk` or test-adapter assembly, checked by a script that exits 0.
- AC4 (R3): In the spike, a test in the test project, run inside Godot, calls code in the audio namespace folder and passes.
- AC5 (R3): In the spike, a test instantiates a scene that attaches an audio `Node` script by its path and checks that the script runs (a method on it is called, or a signal arrives). If the audio code is in its own project referenced by the game, the same test covers that case. The findings record the result for both.
- AC6 (R4): In the spike, a test starts Godot through GdUnit4Net, plays a tone to a private PulseAudio null sink, records it with `parec`, and asserts on the recording, with GdUnit4Net stopping Godot at the end. It runs under `~/.local/bin/heavy` with no sound to the speakers.
- AC7 (R4): The findings name each part of `tools/tests/audio_test.sh` (PulseAudio server, `xvfb-run`, `timeout`, `setsid`, `parec`, the judge) and say which the GdUnit4Net test replaces and which stays.
- AC8 (R5): A findings document in `changes/0031-project-layout/` lists, for R1 to R4, what worked and what did not, with the Godot, .NET, GdUnit4Net and adapter versions, and answers the open questions below that the spike can answer. `git diff main` for the spike commits shows no change outside `changes/0031-project-layout/`.
- AC26 (R5): The findings document lists each headless command the spike ran (for AC1 to AC6), each prefixed with `~/.local/bin/heavy`, and says that no run used the host audio device (a private PulseAudio server only).
- AC9 (R6): `PcShop.csproj` has no `gdUnit4`, `Microsoft.NET.Test.Sdk` or test-adapter reference, no `WithTests` condition and no `Compile Remove` item. The test project has its own `project.godot` in its own folder, and `make test-game` runs there and exits 0.
- AC10 (R6): No file under `tests/Game/**` is compiled into the game project, checked by a test that parses the game `.csproj` and its output.
- AC11 (R7): The game's `project.godot` and `.csproj` share a folder that holds no other project. `PcShop.sln` lists the game, the test project, the Core, its tests and the analyzers, and `dotnet build` of the solution exits 0.
- AC12 (R7): The game's export (`make` target or the release dry run) exits 0, and the exported files contain no test project file and no test package.
- AC13 (R8): `dotnet test --filter Category=Audio` (or the equivalent that `make audio` calls) runs the audio tests and exits 0, and `make audio` runs it with no shell script building two projects. Any of `audio_test.sh`'s process handling that stays is only what the spike found GdUnit4Net cannot do.
- AC14 (R8): Audio tests carry the audio category and `make test` excludes them, as it does now, checked by listing the tests of each run.
- AC27 (R8): `SoundPlayer` and the audio driver sit under the audio folder pattern(s) of R10, in a namespace that matches the folder (or in the audio project), checked by a test over the sources.
- AC15 (R9): `src/Core` has no ToneCheck, ToneEnvelope, WhirrCheck or AudioSequence, and still has SoundLog. The game assembly has no reference to them, checked by a test that scans the game's output for those types.
- AC16 (R9): The tests of those four types still run, in their new place, and `make coverage` exits 0 under the same thresholds.
- AC17 (R10): The audio folder patterns are written in one place, and the Audio workflow's path filter (prepared for Kieron) lists the same patterns. A test reads both and fails if they differ.
- AC18 (R10): A guard test fails when a file with audio code (a type that uses `AudioStreamPlayer`, `AudioServer` or the audio core types) sits outside the named patterns, shown by a fixture with such a file. It passes on the migrated repo.
- AC19 (R11): `make test`, `make test-job`, `make frames`, `make audio` and `make check` exit 0 on the migrated repo, run through `~/.local/bin/heavy` where the laptop rules ask.
- AC20 (R11): `tools/test_times.py` passes on a `make test` run, so the suite is inside `tests/time_limits.json`.
- AC21 (R11): `make play` and `make fps` start the game from its new folder (a headless start with a quit-after-load flag exits 0), and the Release workflow's dry run exits 0 and uploads the same artifacts as before.
- AC22 (R12): `grep` for the old paths (`PcShop.csproj` at the root, `tests/Game/`, `res://tests/`, `src/Game/` where the folder moved) across the Makefile, `tools/`, `.sdlc-local/`, `.github/`, `export_presets.cfg`, `.runsettings`, `PcShop.sln`, the analyzer and coverage settings (`src/Analyzers`, `.editorconfig`, the settings `make coverage` uses), README, CLAUDE.md and `docs/` finds none that point at a path that no longer exists (`.github/` is read with the AC23 edits applied). CLAUDE.md and README no longer say that the in-engine tests compile into the game project. `make validate` and `make lint` exit 0.
- AC23 (R12): `git diff` of `.github/` in the change's branch is empty on the pushed commits, and the workflow edits are in a patch file or a commit in the change folder that Kieron applies, with README *What CI runs* describing the new filter.
- AC24 (R13): `tools/godot/version.env` and the GdUnit4Net versions in the project files are unchanged unless the findings document records Kieron's approval of a newer one.
- AC28 (R15): The document lists each namespace with its folder and what goes in it, and CLAUDE.md links to it. A test over the sources fails for a namespace the document does not list, one that does not match its folder, or a listed namespace with no folder, from the first build PR on; fixtures show each failure.
- AC29 (R15): When the change is done, no type is left directly in `PcShop.Core`, `PcShop.Game` or `PcShop.Tests`, checked by the same test.
- AC30 (R15): A test reads the project files and fails if `src/Domain` references another project of ours, if `src/Core` references the controller, presentation or game project, or if the controller or presentation references the game, with a fixture for each.
- AC25 (R14): The first job played with the mouse (`make test-job`) exits 0 and the frame suites (`make frames`) match their reference images with no reference changed.

Untestable (R15): "The domain holds the business base classes and interfaces, Core the implementations and wiring" and "the game only wires Godot to the controller and presentation", because which code is a base class, an implementation or wiring is a judgement; the structure document and the review carry them, and AC30 checks the direction of the references.

Untestable (R15): "Code moves into its namespace as it is touched" because it is a way of working, not an output; the CLAUDE.md and review rule carry it, and AC29 checks the end state.

Untestable (R5): "are available to Kieron before any pc-shop code moves" because it is a matter of order and of Kieron's decision; the plan puts the spike and the migration in separate PRs, and the migration begins only on Kieron's go-ahead.

## Product owner decisions

- R5, how the spike's runs are done: criterion AC26 added. Kieron on the review thread, 18 Dec 2026: "Approved: Kieron, 2026-12-18".
- Namespaces (R13, R15, AC24, AC28, AC29): Kieron, 20 Dec 2026, PO terminal: "namespaces go in 0031's target structure, migrate as you go, im fine with creating a target namespace thats empty and leave other agents to move code into it - even a target namespace of \"/parts\" as long we we dont have a bunch of agents asking \"where shold this go\"". This replaces the earlier rule that `src/Core` stays one namespace, and AC24's check of it.
- Layers (R15), Kieron, 20 Dec 2026, in the 0031 session: "actually consider a domain model for the shared component/vs/game - we will have presentation on how bench and game write up godot to our presentation and controller"; "src/Domain unless good reason not to?"; "Domain - business base classes and interfaces"; "Core - implementations and wiring".
- R8 and R12, clauses with no criterion: plain gaps, closed by AC27 and the wider AC22. Nothing was dropped from either requirement.

## Policy concerns

None. The security policy (`sdlc-security-policy`) is a placeholder, and the change handles no user data, credentials, network access or authentication. The one external dependency, the GdUnit4Net examples the spike follows, is used for reference only. The spike runs PulseAudio on a private socket only. Two points on process, not policy conflicts:

- CLAUDE.md says only Kieron changes or runs workflows. R12 and AC23 therefore stop at preparing the workflow edits.
- CLAUDE.md says local heavy runs are approved by a PO first (*Running tests*). AC19 lists the full set; the PO may cut it to the tests that can catch something here.

## Open questions

For the product owner; the spec does not decide them.

- The game's folder name (`game/`, `src/Game/`, something else) and the test project's (`tests/Game/`, `game.tests/`). The criteria say "its own folder" for this reason.
- If the spike shows audio scripts can't live in their own project, is a namespace folder inside the game project enough? R3 and R8 allow either.
- If GdUnit4Net can't host the private PulseAudio setup, does `make audio` keep a shell script that only calls `dotnet test`, or stay as it is? AC13 and AC7 assume the first and would change.
- Is the migration one change after the spike, or several (tests first, then the game folder, then audio)? The criteria for R6 to R14 hold either way, and the plan would split them.

## Out of scope

- Splitting `src/Core` into further projects beyond the domain, controller, presentation and audio ones.
- Creating the part workbench's Godot project; its own change does that.
- Any change a player sees, and any new game behaviour.
- Upgrading Godot, GdUnit4Net or the adapter, unless the spike shows it is needed and Kieron agrees.
- Pushing or running workflow changes; only Kieron does.
