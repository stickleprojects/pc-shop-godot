# Plan: the standard .NET project layout, starting with the new projects

Spec: ./spec.md

## Context

One project (`PcShop.csproj`, repo root) is both the game and the in-engine test suite, and audio code is scattered. Kieron, 20 Dec 2026: set the final structure, make the smallest start so new code goes in the right place (its own PR), then migrate bit by bit, each change moving what it touches.

## Approach

**Final structure** (written to `docs/project-structure.md`, decided by `docs/adr/0003-project-layout.md`):

```
PcShop.sln
src/Domain/    business base classes and interfaces (new)
src/Core/      implementations and wiring          -> Domain
src/Controller/   player's actions into changes    -> Domain, Core
src/Presentation/ shows the domain: views, look    -> Domain, Core
src/Analyzers/, tests/Core/, tests/Analyzers/      unchanged
src/Game/      the Godot game: project.godot, PcShop.csproj, export_presets.cfg, scenes, shaders, assets, data, code (namespace PcShop.Game.*)
src/Game/Audio/ audio code, namespace PcShop.Game.Audio
tests/InEngine/ own project.godot, PcShop.Game.Tests.csproj -> game; in-engine suites, category Audio
tools/<name>/src, tools/<name>/tests   each console tool, incl. tools/AudioJudge (today's judging code and tone_check)
tools/tests/   test code shared between tools, and the script tests
```

- **Adopt** GdUnit4Net's MultiProjectSetup ([example](https://github.com/godot-gdunit-labs/gdUnit4NetExamples/tree/master/Examples/Advanced/Setup/MultiProjectSetup)): a test project with its own `project.godot` that references the game; nothing is hand-built. The example's two projects are siblings; here they are `src/Game/` and `tests/InEngine/` (Kieron, 20 Dec, picked from options).
- **Tests first, then the game** (Kieron, 20 Dec): PR 1 adds `tests/InEngine/` beside the older suites, so new in-engine tests have their place; PR 2 moves the game's root into `src/Game/`.
- **Where each kind of file lives** (Kieron, 20 Dec, after the plan merged): "expected is src contains all game code, tests contain all tests code (Regardless of ingame or outside of game), where its a tool it would have tool/mytoolname/src and tool/mytoolname/tests unless there is shared code which would be in /tests if shared with the game or /tool/tests if only shared with other tools". `tools/` keeps its name (CLAUDE.md *Tooling paths* and the pipeline use it). A new tool takes that shape at once; MachineCheck, PartBench, tone_check and their tests (now in `tests/Core/`) move as touched and in PR 4; a loose script stays in `tools/` with its test in `tools/tests/`. This deviates from the plan as merged (#188), which had `game/` and `game.tests/`.
- **Any project graph** (Kieron, 20 Dec): "we also want to be sure that we can have whatever csproj structure we need (for example, middleware cs projects for various components that both the game and the tests reference, etc)". `docs/project-structure.md`, *Adding a library*, is the recipe; a scene's script stays in the game's project.
- **`src/Game/` stays a thin host** (Kieron, 20 Dec: "just higlhighting dont dump everything into 1 folder if its not a good design"). `project.godot` and `PcShop.csproj` together there; beside them only what Godot reaches by `res://`, in area subfolders; anything that can live in a library goes in one.
- **Layers** (Kieron, 20 Dec): Domain <- Core <- Controller and Presentation <- hosts (`src/Game/`, later `src/Bench/`). Dependencies point towards the domain. A host only wires Godot input and scenes to the controller and presentation.
- **Where code goes.** A base class or interface: `Domain`. A concrete part, rule or the state of the machine or shop: `Core`. What turns the player's input into a change (picking up, carrying, turning, zoom, tools, camera): `Controller`. What is drawn (views, look, palette, window, labels, frame rate): `Presentation`. Godot wiring only: the host.
- **Namespaces** (spec R15). Folder equals namespace. `Domain` and `Core` share these areas; `game` and `tests/InEngine` use them too, with `Workbench` for the controller's side and `Display` for presentation's:

| Area | What goes there |
|---|---|
| `Audio` | sound cues, ids, log, loudness, WAV data; playback |
| `Parts` | a part, its kinds, catalogue, data, models, slots and faults (card, supply, drives) |
| `Checks` | the machine check: rules, fit, collisions, sizes, problems and notes |
| `Chassis` | the case, cover, screws, tray and the assembled `Machine` |
| `Boot` | the hardware level of power on: power, fans, lights, and invoking the BIOS |
| `Bios` | what the BIOS does once the hardware invokes it: POST, POST codes, beep codes, the text on the machine's screen (Kieron, 20 Dec: "lets add a bios folder, the boot is the hardware level that invokes bios") |
| `Jobs` | tickets, criteria, hand back, shop, stock, money |

The case's area is `Chassis`, not `Case`, because `Case` is a Visual Basic keyword and CA1716 stays on (Kieron's decision); the player-facing word stays "case".

- **Several PRs**, each building green with every command working. Moves are commits of their own.
- **Three PRs in all** (Kieron, 20 Dec, typed, after PR 1 merged): "put everything not a workflow change into 1 pr, then the workflow in 1 pr on its own (or minimal additinoal changes) since that wont have any ai review". So the steps below called PR 2, PR 3 and PR 4 ship together as PR 2, the final PR from `build/0031-project-layout`, each kind of move in commits of its own; the workflow edits alone are PR 3, which Kieron pushes. The spike's results go in `findings.md` in PR 2, not in a PR of their own.

## Steps

**PR 1: the structure (first and small, on its own, mergeable to main).** Moves no code.
1. `tests/InEngine/`: `project.godot`, `PcShop.Game.Tests.csproj` (same gdUnit4 and test SDK versions as `PcShop.csproj`, `ProjectReference` to `../PcShop.csproj`), one test that loads the game's main scene through the reference. If GdUnit4Net cannot work with a test project nested inside the game's root, stop and bring the plan back.
2. Wiring: `PcShop.sln`; `PcShop.csproj` excludes `tests/InEngine/**` (temporary); `export_presets.cfg` excludes `tests/InEngine/*`; `.gitignore`; `Makefile` `test-game` runs both test projects, with orphan check and `make_test` time limit covering both; `setup` builds them; the analyzers' test-path rules (`src/Analyzers/SourcePaths.cs`) also apply under `tests/InEngine/`.
3. New class libraries `src/Domain`, `src/Controller` and `src/Presentation`, empty, in the solution, with the references above (Core -> Domain; `PcShop.csproj` -> Controller and Presentation); `src/**` stays out of the game's own compile, and `make coverage` counts Domain, Controller and Presentation under the same floors. The area folders under `src/Domain/`, `src/Core/`, `src/Game/` and `tests/InEngine/`, each with a short README naming its namespace and contents. `src/Controller/` and `src/Presentation/` are one namespace each (`PcShop.Controller`, `PcShop.Presentation`) at the project's root, with the same README. No type moves.
4. `docs/project-structure.md` (the layout, the layers, the rule for where code goes and the table above; the workbench `src/Bench/` listed as planned), ADR 0003, a short rule in CLAUDE.md and `docs/review-rules.md` (new code goes where the document says; move what you touch), and a test in `tests/Core` that every namespace is listed and matches its folder (the root namespaces of Core, game and tests stay allowed until PR 4).

**Spike** (before any code moves, spec R5; runs while PR 1 is in review; scratch folder outside the repo, under `heavy`, private PulseAudio only). **First gate, before PR 2 moves anything:** a quick confirmation that GdUnit4Net's mounting of the referenced game's `res://` also works when the projects are not siblings (`tests/InEngine/` referencing `../../src/Game`): a suite there loads and drives the game's main scene. If it cannot, stop and bring it to the PO. **Also confirm the diamond:** that suite's project references both the game and a library the game references, and runs with one copy of that assembly loaded (no duplicate-type or load-context error). Then: the layout and export without test code; whether `Node` scripts in a referenced library work in two Godot projects; audio folder and audio project, including a scene-attached `Node` script; sound played and judged inside a GdUnit4Net test; where the bench window can live so the released game omits it. Its own PR holds only `changes/0031-project-layout/findings.md`. Kieron merging it is the go-ahead for PRs 2 to 4.

**PR 2: move the game.** First update `docs/project-structure.md` with what the spike found. `project.godot`, `PcShop.csproj`, scenes, shaders, assets and data move into `src/Game/`, beside the code already there. The remaining `tests/Game/` moves to `tests/InEngine/` in the same PR, because it is compiled into the game project; `PcShop.csproj` loses the test packages, `WithTests` and `Compile Remove`. `make test-game`, `test-job`, `frames` and `audio`, `.runsettings`, `.runsettings.frames` and the audio driver scene's path move with them. Every file that names an old path is updated: `Makefile`, `tools/*.sh`, `tools/fetch_godot.sh`'s worktree copy, `.sdlc-local/hooks` (if any by then), `export_presets.cfg`, `.runsettings`, `PcShop.sln`, the analyzer and coverage settings (`src/Analyzers`, `.editorconfig`, `make coverage`), README, CLAUDE.md, `docs/review-rules.md` and ADR 0001. The Release workflow and `.github/actions/setup-stack` edits are prepared as a patch for Kieron.

**PR 3: audio.** Code to `src/Game/Audio/` (or its own project, per findings); judging code out of Core into `tools/AudioJudge`; audio tests as `Category=Audio`; `audio_test.sh` cut to what the spike could not replace; one patterns file, the guard test, the Audio workflow's path filter as a patch for Kieron, and README *What CI runs* describing that filter.

**PR 4: layers and namespaces.** Move every type still in a root namespace to its layer and area (moves and `using` lines only, in commits of their own), and stop allowing the root namespaces.

## Verification

- **Definition of done:** Any code, Command or CLI

Local runs are approved by a `po` agent first and go through `~/.local/bin/heavy`.

| Criteria (requirement) | Step | Command and expected result |
|---|---|---|
| Start: new test project works | PR 1 | `make test-game` runs both projects, exit 0; `make lint`, `make validate` exit 0 |
| Start: export unchanged | PR 1 | `export_scripts_test.sh` (`make test-tools`) exit 0, extended to reject `tests/InEngine/` |
| AC1, AC2 (R1) | spike | in the spike `dotnet build` and `dotnet test` exit 0; a game scene loads |
| AC3 (R2) | spike | spike script lists the export: no test files or assemblies, exit 0 |
| AC4, AC5 (R3) | spike | spike tests pass for the audio folder and the audio project |
| AC6, AC7 (R4) | spike | spike audio test passes on a private null sink; findings name each part of `audio_test.sh` |
| AC8, AC26 (R5) | spike | findings list versions, results and each `heavy` command; spike commits touch only the change folder |
| AC9, AC10 (R6) | PR 2 | a core test parses `PcShop.csproj`; `make test-game`, `test-job`, `frames` and `audio` exit 0 |
| AC11, AC12 (R7) | PR 2 | `dotnet build PcShop.sln` exit 0; a core test checks `src/Game/` holds one project; export check finds no test files |
| AC19, AC20, AC25 (R11, R14) | PR 2 | `make check` exit 0 (PO may cut to what can catch something), `test_times.py` passes, no frame reference changed |
| AC21 (R11) | PR 2 | headless start of the `play` and `fps` paths with `--quit-after` exit 0; Release dry run (human check) |
| AC22, AC23 (R12) | PR 2, PR 3 | `make lint`, `make validate` exit 0 and `grep` for old paths finds none dead; `.github/` diff empty on Claude's commits, patches in the change folder |
| AC13, AC14, AC27 (R8) | PR 3 | `make audio` exit 0; test listings show `Category=Audio` in audio only; source test for folder and namespace |
| AC15, AC16 (R9) | PR 3 | test scans the game assembly for the four types; `make coverage` exit 0 |
| AC17, AC18 (R10) | PR 3 | test compares the patterns file with the workflow (or its patch until applied); guard fails on a fixture |
| AC24 (R13) | PR 3 | pinned versions unchanged |
| AC28 (R15) | PR 1 | the namespace test passes, and fails on fixtures with an unlisted namespace, a folder mismatch and a listed namespace with no folder under `src/Domain`, `src/Core`, `src/Controller`, `src/Presentation`, `src/Game` or `tests/InEngine`; CLAUDE.md links the document |
| AC30 (R15) | PR 1 | the reference test passes, and fails on a fixture for each forbidden reference; `dotnet build PcShop.sln` exit 0 |
| AC29 (R15) | PR 4 | the namespace test, with no root namespace allowed, passes; `make lint`, `make test`, `make frames` exit 0 |

## Risks

- Architecture decision needed: how the projects are laid out (no ADR). Kieron decided 20 Dec: write ADR 0003 (PR 1), folders `src/Game/` and `tests/InEngine/` (amended by his words above).
- The example's projects are siblings; ours are not once the root is `src/Game/` (confirmed by the spike's first gate); in PR 1 it sits inside today's root; PR 1 step 1 settles it.
- Two Godot test runs cost a second start-up; `make test` has a 2 minute limit (ADR 0001 revisit trigger). Measured in PR 1.
- PR 2 is large and every open branch must merge it. 0028 and 0032 edit files it moves; git follows the renames, new files must be moved by hand.
- `.github/` edits (Release `--path src/Game`, `setup-stack`, Audio path filter) are Kieron's to push.

- Presentation is under the coverage floors though it will hold engine code that xUnit cannot run; the first change that adds such code must test it or bring a descope.

## Descopes

- Human check: start the Release workflow with `dry_run=true` on PR 2 and check its artifacts match a normal release, because only Kieron may run workflows. Approved: Kieron, 2026-12-20 ("agreed", to: "Will you run the Release workflow dry run on PR 2 and check its artifacts?").
