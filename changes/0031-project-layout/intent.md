# Intent: Lay out the .NET projects the standard way, starting with a spike

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0026-project-layout

## Problem

The C# projects are not laid out the way a .NET developer expects, and it makes the build and the CI checks harder to reason about. Kieron found it on 18 Dec 2026, while looking at why `make audio` runs on a PR that changes only the board doctor's documents.

- **One project is both the game and the in-engine test suite.** `PcShop.csproj` sits at the repo root beside `project.godot`. It compiles `tests/Game/**` in, references `Microsoft.NET.Test.Sdk`, `gdUnit4.api` and `gdUnit4.test.adapter`, and leaves them out only in the configurations named `ExportDebug` and `ExportRelease` (lines 11 to 22). A new export configuration that forgot the condition would ship the tests.
- **Because the game is at the root, it must exclude everything else by hand.** Line 15 removes `src/Core`, `src/Analyzers`, `tests`, `tools`, `.artifacts` and `.tools` from its compile.
- **`make audio` manages Godot by hand.** `tools/tests/audio_test.sh` builds `PcShop.csproj` and `tools/tone_check` one at a time, starts a private PulseAudio server, runs Godot under `xvfb-run`, `timeout` and `setsid`, records with `parec`, and judges the recording with a separate console program (about 200 lines of process handling in bash).
- **Nothing says which files are "audio".** The audio code is spread across `src/Core` (ToneCheck, ToneEnvelope, WhirrCheck, AudioSequence, SoundLog, SoundIds, SoundCue), `src/Game/SoundPlayer.cs`, `tests/Game/Support/AudioDriver.cs`, `assets/sounds/` and `tools/tone_check/`. So the only way CI can skip the audio test is to skip it for documents, which is the filter it has now. It runs on every other PR.

Until 18 Dec this layout was believed to be forced by Godot and GdUnit4Net. It is not:
- **Godot's only rule** is that `project.godot` and the game's `.csproj` share a folder.
- **GdUnit4Net 5.1.0-rc7, the version we already use, supports a separate test project.** It has its own folder and `project.godot`, and a plain `ProjectReference` to the game. GdUnit4Net attaches the game's scenes, resources, scripts and settings at test time (the [MultiProjectSetup example](https://github.com/godot-gdunit-labs/gdUnit4NetExamples/tree/master/Examples/Advanced/Setup/MultiProjectSetup)).

## Proposed outcome

**First, a spike, outside the pc-shop code.** A small throwaway Godot .NET project, in a scratch folder or repo and not in this one, proves the structure before any pc-shop code moves. It shows, each with a test that runs headless:

1. **The layout.** A game folder (`project.godot` and the game's `.csproj` together) and a sibling test folder (its own `project.godot` and test `.csproj`, with a `ProjectReference` to the game) build with one `dotnet build` of a solution, and the tests run with `dotnet test`.
2. **The export.** The game's export contains no test code and no test packages.
3. **Audio in its own namespace folder.** Audio code in its own folder and namespace inside the game, and if possible in its own project referenced by the game, can be tested from the test project. That includes a `Node` script attached in a scene by its path. Godot registers scene-attached scripts only from the main assembly (`GodotPlugins/Main.cs:156`); GdUnit4Net registers the referenced game's scripts itself (`GodotProjectMounter.cs`). The spike shows what works and what does not.
4. **GdUnit4Net runs Godot.** A test that plays sound through a Godot instance that GdUnit4Net starts and stops, sent to a private PulseAudio null sink as `make audio` does now, can be recorded and judged inside the test. That would replace the hand-written process handling in `audio_test.sh` where it can.

The spike's findings, with what worked, what didn't and the versions used, are written up in the change folder. They decide the migration plan.

**Then, the migration**, as the spike's findings allow:

- The in-engine tests live in their own test project. `PcShop.csproj` has no test packages, no `WithTests` condition and no `Compile Remove` list.
- The game sits in its own folder with its `project.godot`. Every project has a folder of its own, and all are listed in the root solution.
- The audio code lives in its own namespace folder (or project), and the audio check runs as a filtered set of tests (for example `dotnet test --filter Category=Audio`), not as a hand-built pair of projects in a shell script.
- **The audio test's judging code leaves the game.** Code the game does not use moves out of Core into the audio tests or a library of their own. On 18 Dec 2026 that was ToneCheck, ToneEnvelope, WhirrCheck and AudioSequence, which only `tools/tone_check` and each other call. SoundLog stays in the game, because `src/Game/SoundPlayer.cs` writes it (Kieron, 18 Dec 2026: "tonecheck gets out of the game unless the game uses it").
- The paths that the audio check depends on can be named in a few folder patterns. Then the audio CI job can run only when they change, and a guard test fails if audio code appears outside them.
- `make test`, `make audio`, `make frames`, `make test-job`, `make play`, `make fps`, the export and the release work as before, and `make test` stays inside `tests/time_limits.json`.

## Affected users and systems

- **Kieron and every Claude session:** paths change across the repo, so every worktree, brief and memory note that names `tests/Game/...` or `res://tests/...` paths needs updating.
- **Build and test tooling:** the `Makefile`, `tools/*.sh` (`audio_test.sh`, `fps.sh`, `play.sh`, the frame and job runners), `tools/fetch_godot.sh`'s worktree copy, `.sdlc-local/hooks`, `export_presets.cfg`, `.runsettings`, `PcShop.sln`, the analyzer and coverage settings.
- **CI:** `.github/actions/setup-stack`, the Audio workflow's path filter and the Release workflow. Only Kieron changes workflows, so the change prepares those edits for him to push.
- **Documents:** README (*What CI runs*, the commands), CLAUDE.md (the commands table, and the GdUnit4Net note that currently implies tests must sit in the game project), `docs/review-rules.md` where it names paths, ADR 0001 if the layout is part of it.
- **The game itself:** nothing a player sees changes.

## Constraints

- **The spike comes first** and touches no pc-shop code. The migration starts only after Kieron has seen its findings.
- **Godot 4.7.2 .NET and GdUnit4Net** (api 5.1.0-rc7, adapter 3.2.0) stay at their pinned versions, unless the spike shows a newer one is needed. That would be Kieron's call.
- **`src/Core` stays one namespace** for now; Kieron splits it later. An audio folder or project is the one exception this change proposes, and only if the spike supports it.
- **Workflows change only by Kieron's hand.**
- **The shared laptop rules apply:** the spike's headless runs and the migration's test runs go through `~/.local/bin/heavy`, and audio never plays to the speakers (private PulseAudio only).
- **Merge commits, small logical commits,** each building green. The migration will move many files, so moves should be commits of their own so that history follows them (`git log --follow`).

## Open questions

- **The game's folder name** (`game/`, `src/Game/`, something else), and the test project's (`tests/Game/`, `game.tests/`).
- **If the spike shows that audio scripts can't live in their own project,** is a namespace folder inside the game project enough?
- **If GdUnit4Net can't host the private PulseAudio setup,** does `make audio` keep its shell script, now only calling `dotnet test`, or does it stay as it is?
- **Is the migration one change after the spike, or several** (tests first, then the game folder, then audio)?
