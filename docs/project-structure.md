# Project structure: where does this go?

Decided in ADR 0003 (`docs/adr/0003-project-layout.md`, change 0031). The C# models a real PC of the 1990s, and the Godot side develops alongside it. If this page does not answer where something goes, add the answer here in the same PR.

## The rule

Kieron, 20 Dec 2026: "expected is src contains all game code, tests contain all tests code (Regardless of ingame or outside of game), where its a tool it would have tool/mytoolname/src and tool/mytoolname/tests unless there is shared code which would be in /tests if shared with the game or /tool/tests if only shared with other tools". So: game code in `src/`, test code in `tests/`, a tool with a project of its own in `tools/<name>/src/` with its tests in `tools/<name>/tests/`. Test code shared with the game's tests goes in `tests/`, code shared only between tools in `tools/tests/`.

**New code goes in this structure. A change that edits a file in the wrong place moves it, when that is a plain move.**

A plain move is: the file (with its `.uid`) goes to its area folder, its namespace follows the folder, and only `using` lines and the paths that name the file change with it. Make it a commit of its own. If a file needs splitting or rewriting to fit, leave it where it is and say so in the PR.

## Where does this go?

| You are writing | Put it in |
|---|---|
| A business base class or interface | `src/Domain/<area>/` |
| A concrete part, a rule, the state of the machine or the shop | `src/Core/<area>/` |
| A config record: the typed shape of what a file holds, which the serialiser fills (ADR 0006) | `src/Core/Config/` |
| What turns the player's input into a change, with no Godot node | `src/Controller/` |
| What is drawn, worked out with no Godot node | `src/Presentation/` |
| A Godot node or a scene's script, and other Godot wiring | `src/Game/<area>/` |
| A test of `Domain`, `Core`, `Controller` or `Presentation` | `tests/Core/` (xUnit, no Godot) |
| A test of an analyzer rule | `tests/Analyzers/` |
| A new in-engine suite | `tests/InEngine/<area>/` |
| A new frame suite, or a change to the first-job test | `tests/InEngine/Frames/`, `tests/InEngine/FirstJob/` |
| A shared test helper or test data for in-engine suites | `tests/InEngine/Support/`, `tests/InEngine/Fixtures/` |
| A scene, shader, asset or data file | `src/Game/scenes/`, `src/Game/shaders/`, `src/Game/assets/`, `src/Game/data/` |
| A console tool with a project of its own | `tools/<name>/src/`, its tests in `tools/<name>/tests/` |
| A script | `tools/`, its test in `tools/tests/` |

Nodes stay in `src/Game` for now: whether a Godot script works from a referenced library is for change 0031's spike to show. A node's logic that needs no engine goes down into `Core`, `Controller` or `Presentation`.

## Build or adopt

Before writing anything that is not a game rule, see ADR 0006 (`docs/adr/0006-build-only-what-adds-value.md`): what is not needed is not written, and a solved problem (file formats, serialisation, argument parsing) takes what exists. A NuGet package enters `src/Core` only one at a time, each named in an amendment to that ADR.

## Layers

```
Domain  <-  Core  <-  Controller and Presentation  <-  hosts (the game; later, the workbench)
```

Dependencies point towards the domain, and never back.

| Project | References |
|---|---|
| `src/Domain` | no project of ours |
| `src/Core` | `Domain` |
| `src/Controller` | `Domain`, `Core` |
| `src/Presentation` | `Domain`, `Core` |
| the game (`src/Game/PcShop.csproj`) | `Core`, `Controller`, `Presentation` |

`tests/Core/ReferenceDirectionTests.cs` fails a reference against the direction. A host only wires Godot input and scenes to the controller and presentation. `Domain` and `Core` run without the engine and use only Godot's value types (ADR 0001; PCS0005); they are tested with xUnit.

## Adding a library

Kieron, 20 Dec 2026: "we also want to be sure that we can have whatever csproj structure we need (for example, middleware cs projects for various components that both the game and the tests reference, etc)". The layers are not the only libraries: add one for a component whenever the game and tests, or two hosts, share it.

1. Put it in `src/<Name>/PcShop.<Name>.csproj` (`Microsoft.NET.Sdk`, net8.0), then `dotnet sln PcShop.sln add` it. The analyzers and build settings come from `Directory.Build.props` by themselves.
2. Reference it from the projects that use it (`src/Game/PcShop.csproj`, `tests/Core`).
3. Test it with xUnit in `tests/Core/` and add `[PcShop.<Name>]*` to that project's coverage `Include`. `make coverage`, `make lint` and CI then cover it with no Makefile change.
4. Add it to the layer table above and to `tests/Core/ReferenceDirectionTests.cs`, and its folder to the namespace table and `tests/Core/NamespaceTests.cs`.

**`src/Game/` stays a thin host.** The structure follows the design, not Godot's convenience. Kieron, 20 Dec 2026: "just higlhighting dont dump everything into 1 folder if its not a good design", and "only the csproj and godot needs-needs to go into /src/game, we _can_ put other things but those 2 need to be in the same folder".

- `project.godot` and `PcShop.csproj` sit together in `src/Game/`; the solution, `PcShop.sln`, stays at the repository root.
- Beside them goes only what Godot has to reach by `res://`: scenes, shaders, assets, the data the export ships, `export_presets.cfg`, and the scripts Godot loads by path (those attached to scenes, and autoloads). Keep it in area subfolders, not one flat pile.
- Anything that can live in a library goes in one.

**Scene scripts stay in the game.** A script attached to a scene node goes in the game's own project (`src/Game/`): Godot loads it by its file under `res://`, and its class name must match that file ([C# basics](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_basics.html)). A library can hold the logic those scripts call. A library's script cannot be attached to a scene. A `Node` subclass in a library works when added from code only if the library uses `Godot.NET.Sdk`; to attach one to a scene, the game holds a thin `partial class X : LibraryNode` (change 0031, `changes/0031-project-layout/findings.md`).

## Rules for parts

- A test of a part's behaviour never needs its model (`.glb`).
- A part takes its power and its connection from whatever supplies it, and never asks `Machine`, so that the workbench can power one alone.
- ADR 0004 (`docs/adr/0004-parts-model-follows-the-hardware.md`) says which way the parts model is heading.

## Projects and folders

| Folder | What it is |
|---|---|
| `src/Domain/` | `PcShop.Domain`: the business base classes and interfaces |
| `src/Core/` | `PcShop.Core`: implementations and wiring |
| `src/Controller/` | `PcShop.Controller`: the player's actions into changes |
| `src/Presentation/` | `PcShop.Presentation`: shows the domain (views, look) |
| `src/Analyzers/` | the coding-standards analyzer, loaded into every project |
| `src/Game/` | the game: `project.godot`, `PcShop.csproj`, `export_presets.cfg`, its code, `scenes/`, `shaders/`, `assets/`, `data/` |
| `tests/Core/` | xUnit tests of the plain libraries (`tests/Core/Fixtures/`: projects and files they load) |
| `tests/Analyzers/` | xUnit tests of the analyzer |
| `tests/InEngine/` | `PcShop.Game.Tests`: the in-engine test project, with its own `project.godot`; the game project holds no test code |
| `src/Bench/` | **planned, not created**: the part workbench as a second host. Until then its window is `src/Game/Workbench/PartBenchWindow.cs` (left out of exports) and its report is `tools/PartBench/src` |
| `tools/` | console tools, each in `tools/<name>/src/` with its xUnit tests in `tools/<name>/tests/` (`MachineCheck` and `PartBench`, and the `AudioJudge` library; the machine check has a script test too), scripts, and `tools/tests/` their script tests |
| `docs/`, `changes/` | documents; one folder for each change |

## The in-engine test project

`tests/InEngine/` references the game. GdUnit4Net mounts the game's folder at `res://` while its suites run and applies the game's project settings.

- A file in `tests/InEngine/` hides a game file with the same `res://` path, so don't reuse one.
- The game's files are mounted from a resource pack, so they have no path on disk: read them through Godot (`FileAccess`), and repository files through `Support/RepoFiles.cs`.
- Settings Godot reads at engine start come from the test project's `project.godot`, which repeats the game's `display`, `rendering` and `pc_shop` sections (`tests/Core/GameProjectTests.cs`).
- Run its suites through `make test-game` (`FILTER=` for one), `make test-job`, `make frames` or `make audio`.
- A suite of the feature playtest carries `[TestCategory("Playtest")]`, sits in `tests/InEngine/Playtest/` and runs only through `make playtest-suite`; it may play every way to a state and name the shipped first job.
- A suite that plays sound carries `[TestCategory("Audio")]`, sits in `tests/InEngine/Audio/` and runs only through `make audio`, on a private sound server.
- A suite that measures a real duration is listed in `tests/InEngine/kept_at_normal_clock.txt`.

## The audio folders

`tools/AudioJudge/audio_paths.txt` names what the audio check depends on. Code that uses Godot's audio classes or the core's sample types (`Pcm16`, `WavFile`, `BeepCode.Render`) goes inside those paths, or `tests/Core/AudioPathsTests.cs` fails. Naming a cue, a caption or the sound log elsewhere is fine: they are data.

## Namespaces

A file's namespace matches its folder. `tests/Core/NamespaceTests.cs` checks this for `src/Domain`, `src/Core`, `src/Controller`, `src/Presentation`, `src/Game` and `tests/InEngine` only: there it fails a namespace that the table below does not list, one that does not match its folder, and a listed one with no folder. Nothing checks the namespaces of the second table.

| Namespace | Folder | What goes there |
|---|---|---|
| `PcShop.Controller` | `src/Controller` | what turns the player's input into a change, with no Godot node |
| `PcShop.Presentation` | `src/Presentation` | what is drawn, as far as it needs no Godot node |
| `PcShop.Domain.Audio` | `src/Domain/Audio` | base classes and interfaces for sound cues, ids, log, loudness, WAV data |
| `PcShop.Domain.Parts` | `src/Domain/Parts` | base classes and interfaces for a part, its kinds, catalogue, data, models, slots and faults (card, supply, drives) |
| `PcShop.Domain.Checks` | `src/Domain/Checks` | base classes and interfaces for the machine check: rules, fit, collisions, sizes, problems and notes |
| `PcShop.Domain.Chassis` | `src/Domain/Chassis` | base classes and interfaces for the case, cover, screws and the assembled `Machine` |
| `PcShop.Domain.Cables` | `src/Domain/Cables` | base classes and interfaces for the machine's cables: a connector, a cable with its plugs, and the part that owns connectors |
| `PcShop.Domain.Boot` | `src/Domain/Boot` | base classes and interfaces for the hardware level of power on: power, fans, lights, and invoking the BIOS |
| `PcShop.Domain.Bios` | `src/Domain/Bios` | base classes and interfaces for what the BIOS does once the hardware invokes it: POST, POST codes, beep codes, the text on the machine's screen |
| `PcShop.Domain.Jobs` | `src/Domain/Jobs` | base classes and interfaces for tickets, criteria, hand back, shop, stock, money |
| `PcShop.Core.Audio` | `src/Core/Audio` | sound cues, ids, log, loudness, WAV data |
| `PcShop.Core.Parts` | `src/Core/Parts` | a part, its kinds, catalogue, data, models, slots and faults (card, supply, drives) |
| `PcShop.Core.Checks` | `src/Core/Checks` | the machine check: rules, fit, collisions, sizes, problems and notes |
| `PcShop.Core.Chassis` | `src/Core/Chassis` | the case, cover, screws and the assembled `Machine` |
| `PcShop.Core.Cables` | `src/Core/Cables` | the machine's cables: the connectors a part's data gives, the types of cable, the cables a machine has for its parts' connectors, and what a plug is dropped on |
| `PcShop.Core.Boot` | `src/Core/Boot` | the hardware level of power on: power, fans, lights, and invoking the BIOS |
| `PcShop.Core.Bios` | `src/Core/Bios` | what the BIOS does once the hardware invokes it: POST, POST codes, beep codes, the text on the machine's screen |
| `PcShop.Core.Jobs` | `src/Core/Jobs` | tickets, criteria, hand back, shop, stock, money |
| `PcShop.Core.Workbench` | `src/Core/Workbench` | the bench's own things: the screw tray |
| `PcShop.Core.Config` | `src/Core/Config` | config records: what a file holds, with no behaviour, and the step that checks and maps them to the model (ADR 0006) |
| `PcShop.Game.Audio` | `src/Game/Audio` | Godot wiring only: sound playback |
| `PcShop.Game.Parts` | `src/Game/Parts` | Godot wiring only: the nodes that show and hold parts |
| `PcShop.Game.Checks` | `src/Game/Checks` | Godot wiring only: showing the machine check's results |
| `PcShop.Game.Cables` | `src/Game/Cables` | Godot wiring only: the cables drawn in the machine and the mouse on them (change 0038) |
| `PcShop.Game.Chassis` | `src/Game/Chassis` | Godot wiring only: the case, cover, screw, power switch, mains cable and case LED nodes |
| `PcShop.Game.Boot` | `src/Game/Boot` | Godot wiring only: only what drives start-up over time |
| `PcShop.Game.Bios` | `src/Game/Bios` | Godot wiring only: whatever of the BIOS's side is left once the monitor moves out |
| `PcShop.Game.Peripherals` | `src/Game/Peripherals` | Godot wiring only: what is plugged into the machine from outside: the monitor, its screen and its light |
| `PcShop.Game.Jobs` | `src/Game/Jobs` | Godot wiring only: the ticket, shop, stock and money panels |
| `PcShop.Game.Workbench` | `src/Game/Workbench` | Godot wiring only: the player's input wired to the controller: picking up, carrying, turning, zoom, tools, camera, and the screw tray |
| `PcShop.Game.Display` | `src/Game/Display` | Godot wiring only: views, look, window, labels and frame rate, wired to the presentation |
| `PcShop.Tests.Cables` | `tests/InEngine/Cables` | in-engine suites for the cables in the machine |
| `PcShop.Tests.Audio` | `tests/InEngine/Audio` | in-engine suites for sound playback |
| `PcShop.Tests.Parts` | `tests/InEngine/Parts` | in-engine suites for the nodes that show and hold parts |
| `PcShop.Tests.Checks` | `tests/InEngine/Checks` | in-engine suites for showing the machine check's results |
| `PcShop.Tests.Chassis` | `tests/InEngine/Chassis` | in-engine suites for the case, cover, screw, power switch, mains cable and case LED nodes |
| `PcShop.Tests.Boot` | `tests/InEngine/Boot` | in-engine suites for only what drives start-up over time |
| `PcShop.Tests.Bios` | `tests/InEngine/Bios` | in-engine suites for whatever of the BIOS's side is left once the monitor moves out |
| `PcShop.Tests.Peripherals` | `tests/InEngine/Peripherals` | in-engine suites for the monitor, its screen and its light |
| `PcShop.Tests.Jobs` | `tests/InEngine/Jobs` | in-engine suites for the ticket, shop, stock and money panels |
| `PcShop.Tests.Playtest` | `tests/InEngine/Playtest` | the feature playtest suite: a change played through the camera and the mouse as the player plays it (category `Playtest`, run by `make playtest-suite`, outside `make test` and CI) |
| `PcShop.Tests.Workbench` | `tests/InEngine/Workbench` | in-engine suites for the player's input wired to the controller: picking up, carrying, turning, zoom, tools, camera, and the screw tray |
| `PcShop.Tests.Display` | `tests/InEngine/Display` | in-engine suites for views, look, window, labels and frame rate, wired to the presentation |
| `PcShop.Tests.Support` | `tests/InEngine/Support` | the in-engine suites' shared helpers, scenes and drivers |
| `PcShop.Tests.Frames` | `tests/InEngine/Frames` | frame suites |
| `PcShop.Tests.FirstJob` | `tests/InEngine/FirstJob` | the first job, played start to finish |

The `src/Game` areas, and their `tests/InEngine` twins, are grouped by the physical part a node shows; `Core` and `Domain` keep their process areas (`Boot`, `Bios`). Kieron, 20 Dec 2026: "yes, group the game layer by physical part".

The other namespaces, which `NamespaceTests` does not check:

| Folder | Namespace | What it is |
|---|---|---|
| `tests/Core` | `PcShop.Core.Tests` | xUnit suites for the plain libraries |
| `tests/Core/Fixtures` | `PcShop.Core.Fixtures` | small projects those suites load |
| `tests/Analyzers` | `PcShop.Analyzers.Tests` | xUnit suites for the analyzer |
| `src/Analyzers` | `PcShop.Analyzers` | the coding-standards analyzer |
| `tools/MachineCheck/src`, `tools/PartBench/src`, `tools/AudioJudge/src` | `PcShop.Tools` | console tools, and the audio judge's library |
| `tools/AudioJudge/tests`, `tools/MachineCheck/tests`, `tools/PartBench/tests` | `PcShop.Tools.Tests` | the tools' xUnit suites |
