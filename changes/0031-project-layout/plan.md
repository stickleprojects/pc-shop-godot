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
game/          project.godot, PcShop.csproj, export_presets.cfg, scenes, shaders, assets, data
game/src/      game code, namespace PcShop.Game.*     (today src/Game/)
game/src/Audio/ audio code, namespace PcShop.Game.Audio
game.tests/    own project.godot, PcShop.Game.Tests.csproj -> game; in-engine suites, category Audio
tools/         console tools and libraries, incl. tools/AudioJudge (today's judging code and tone_check)
```

- **Adopt** GdUnit4Net's MultiProjectSetup (sibling test project that references the game); nothing is hand-built.
- **Tests first, then the game** (Kieron, 20 Dec): PR 1 adds `game.tests/` beside today's game, so new in-engine tests have their place; PR 2 moves the game into `game/`. Until then `game.tests/` sits inside the game's folder.
- **Layers** (Kieron, 20 Dec): Domain <- Core <- Controller and Presentation <- hosts (`game/`, later `bench/`). Dependencies point towards the domain. A host only wires Godot input and scenes to the controller and presentation.
- **Where code goes.** A base class or interface: `Domain`. A concrete part, rule or the state of the machine or shop: `Core`. What turns the player's input into a change (picking up, carrying, turning, zoom, tools, camera): `Controller`. What is drawn (views, look, palette, window, labels, frame rate): `Presentation`. Godot wiring only: the host.
- **Namespaces** (spec R15). Folder equals namespace. `Domain` and `Core` share these areas; `game` and `game.tests` use them too, with `Workbench` for the controller's side and `Display` for presentation's:

| Area | What goes there |
|---|---|
| `Audio` | sound cues, ids, log, loudness, WAV data; playback |
| `Parts` | a part, its kinds, catalogue, data, models, slots and faults (card, supply, drives) |
| `Checks` | the machine check: rules, fit, collisions, sizes, problems and notes |
| `Case` | the case, cover, screws, tray and the assembled `Machine` |
| `Boot` | power on: POST, beeps, fans, screen text of the machine |
| `Jobs` | tickets, criteria, hand back, shop, stock, money |

- **Several PRs**, each building green with every command working. Moves are commits of their own.

## Steps

**PR 1: the structure (first and small, on its own, mergeable to main).** Moves no code.
1. `game.tests/`: `project.godot`, `PcShop.Game.Tests.csproj` (same gdUnit4 and test SDK versions as `PcShop.csproj`, `ProjectReference` to `../PcShop.csproj`), one test that loads the game's main scene through the reference. If GdUnit4Net cannot work with a test project nested inside the game's folder, stop and bring the plan back.
2. Wiring: `PcShop.sln`; `PcShop.csproj` excludes `game.tests/**` (temporary); `export_presets.cfg` excludes `game.tests/*`; `.gitignore`; `Makefile` `test-game` runs both test projects, with orphan check and `make_test` time limit covering both; `setup` builds them; the analyzers' test-path rules (`src/Analyzers/SourcePaths.cs`) also apply under `game.tests/`.
3. New class libraries `src/Domain`, `src/Controller` and `src/Presentation`, empty, in the solution, with the references above (Core -> Domain; `PcShop.csproj` -> Controller and Presentation); `src/**` stays out of the game's own compile, and `make coverage` counts Domain, Controller and Presentation under the same floors. The area folders under `src/Domain/`, `src/Core/`, `src/Game/` and `game.tests/`, each with a short README naming its namespace and contents. `src/Controller/` and `src/Presentation/` are one namespace each (`PcShop.Controller`, `PcShop.Presentation`) at the project's root, with the same README. No type moves.
4. `docs/project-structure.md` (the layout, the layers, the rule for where code goes and the table above; the workbench `bench/` listed as planned), ADR 0003, a short rule in CLAUDE.md and `docs/review-rules.md` (new code goes where the document says; move what you touch), and a test in `tests/Core` that every namespace is listed and matches its folder (the root namespaces of Core, game and tests stay allowed until PR 4).

**Spike** (before any code moves, spec R5; runs while PR 1 is in review; scratch folder outside the repo, under `heavy`, private PulseAudio only): the layout and export without test code; whether `Node` scripts in a referenced library work in two Godot projects; audio folder and audio project, including a scene-attached `Node` script; sound played and judged inside a GdUnit4Net test; where the bench window can live so the released game omits it. Its own PR holds only `changes/0031-project-layout/findings.md`. Kieron merging it is the go-ahead for PRs 2 to 4.

**PR 2: move the game.** First update `docs/project-structure.md` with what the spike found. `project.godot`, `PcShop.csproj`, `src/Game/` (to `game/src/`), scenes, shaders, assets and data move into `game/`. The remaining `tests/Game/` moves to `game.tests/` in the same PR, because it is compiled into the game project; `PcShop.csproj` loses the test packages, `WithTests` and `Compile Remove`. `make test-game`, `test-job`, `frames` and `audio`, `.runsettings`, `.runsettings.frames` and the audio driver scene's path move with them. Every file that names an old path is updated: `Makefile`, `tools/*.sh`, `tools/fetch_godot.sh`'s worktree copy, `.sdlc-local/hooks` (if any by then), `export_presets.cfg`, `.runsettings`, `PcShop.sln`, the analyzer and coverage settings (`src/Analyzers`, `.editorconfig`, `make coverage`), README, CLAUDE.md, `docs/review-rules.md` and ADR 0001. The Release workflow and `.github/actions/setup-stack` edits are prepared as a patch for Kieron.

**PR 3: audio.** Code to `game/src/Audio/` (or its own project, per findings); judging code out of Core into `tools/AudioJudge`; audio tests as `Category=Audio`; `audio_test.sh` cut to what the spike could not replace; one patterns file, the guard test, the Audio workflow's path filter as a patch for Kieron, and README *What CI runs* describing that filter.

**PR 4: layers and namespaces.** Move every type still in a root namespace to its layer and area (moves and `using` lines only, in commits of their own), and stop allowing the root namespaces.

## Verification

- **Definition of done:** Any code, Command or CLI

Local runs are approved by a `po` agent first and go through `~/.local/bin/heavy`.

| Criteria (requirement) | Step | Command and expected result |
|---|---|---|
| Start: new test project works | PR 1 | `make test-game` runs both projects, exit 0; `make lint`, `make validate` exit 0 |
| Start: export unchanged | PR 1 | `export_scripts_test.sh` (`make test-tools`) exit 0, extended to reject `game.tests/` |
| AC1, AC2 (R1) | spike | in the spike `dotnet build` and `dotnet test` exit 0; a game scene loads |
| AC3 (R2) | spike | spike script lists the export: no test files or assemblies, exit 0 |
| AC4, AC5 (R3) | spike | spike tests pass for the audio folder and the audio project |
| AC6, AC7 (R4) | spike | spike audio test passes on a private null sink; findings name each part of `audio_test.sh` |
| AC8, AC26 (R5) | spike | findings list versions, results and each `heavy` command; spike commits touch only the change folder |
| AC9, AC10 (R6) | PR 2 | a core test parses `PcShop.csproj`; `make test-game`, `test-job`, `frames` and `audio` exit 0 |
| AC11, AC12 (R7) | PR 2 | `dotnet build PcShop.sln` exit 0; a core test checks `game/` holds one project; export check finds no test files |
| AC19, AC20, AC25 (R11, R14) | PR 2 | `make check` exit 0 (PO may cut to what can catch something), `test_times.py` passes, no frame reference changed |
| AC21 (R11) | PR 2 | headless start of the `play` and `fps` paths with `--quit-after` exit 0; Release dry run (human check) |
| AC22, AC23 (R12) | PR 2, PR 3 | `make lint`, `make validate` exit 0 and `grep` for old paths finds none dead; `.github/` diff empty on Claude's commits, patches in the change folder |
| AC13, AC14, AC27 (R8) | PR 3 | `make audio` exit 0; test listings show `Category=Audio` in audio only; source test for folder and namespace |
| AC15, AC16 (R9) | PR 3 | test scans the game assembly for the four types; `make coverage` exit 0 |
| AC17, AC18 (R10) | PR 3 | test compares the patterns file with the workflow (or its patch until applied); guard fails on a fixture |
| AC24 (R13) | PR 3 | pinned versions unchanged |
| AC28 (R15) | PR 1 | the namespace test passes, and fails on fixtures with an unlisted namespace, a folder mismatch and a listed namespace with no folder under `src/Domain`, `src/Core`, `src/Controller`, `src/Presentation`, `src/Game` or `game.tests`; CLAUDE.md links the document |
| AC30 (R15) | PR 1 | the reference test passes, and fails on a fixture for each forbidden reference; `dotnet build PcShop.sln` exit 0 |
| AC29 (R15) | PR 4 | the namespace test, with no root namespace allowed, passes; `make lint`, `make test`, `make frames` exit 0 |

## Risks

- Architecture decision needed: how the projects are laid out (no ADR). Kieron decided 20 Dec: write ADR 0003 (PR 1), folders `game/` and `game.tests/`.
- A test project nested in the game's folder is unproven (the GdUnit4Net example uses siblings); PR 1 step 1 settles it.
- Two Godot test runs cost a second start-up; `make test` has a 2 minute limit (ADR 0001 revisit trigger). Measured in PR 1.
- PR 2 is large and every open branch must merge it. 0028 and 0032 edit files it moves; git follows the renames, new files must be moved by hand.
- `.github/` edits (Release `--path game`, `setup-stack`, Audio path filter) are Kieron's to push.

- Presentation is under the coverage floors though it will hold engine code that xUnit cannot run; the first change that adds such code must test it or bring a descope.

## Descopes

- Human check: start the Release workflow with `dry_run=true` on PR 2 and check its artifacts match a normal release, because only Kieron may run workflows. Approved: Kieron, 2026-12-20 ("agreed", to: "Will you run the Release workflow dry run on PR 2 and check its artifacts?").
