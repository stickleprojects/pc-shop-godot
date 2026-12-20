# Plan: the standard .NET project layout, starting with the new projects

Spec: ./spec.md

## Context

One project (`PcShop.csproj`, repo root) is both the game and the in-engine test suite, and audio code is scattered. Kieron, 20 Dec 2026: set the final structure, make the smallest start so new code goes in the right place (its own PR), then migrate bit by bit, each change moving what it touches.

## Approach

**Final structure** (written to `docs/project-structure.md`, decided by `docs/adr/0003-project-layout.md`):

```
PcShop.sln
src/Core/, src/Analyzers/     unchanged
tests/Core/, tests/Analyzers/ unchanged
game/          project.godot, PcShop.csproj, export_presets.cfg, scenes, shaders, assets, data
game/src/      game code, namespace PcShop            (today src/Game/)
game/src/Audio/ audio code, namespace PcShop.Audio
game.tests/    own project.godot, PcShop.Game.Tests.csproj -> game; in-engine suites, category Audio
tools/         console tools and libraries, incl. tools/AudioJudge (today's judging code and tone_check)
```

- **Adopt** GdUnit4Net's MultiProjectSetup (sibling test project that references the game); nothing is hand-built.
- **`game/` cannot be a second project beside today's.** Code in another Godot project is not in the running game. So `game/src/` is a plain folder now, compiled by the root project; `project.godot` and the rest move into `game/` in one mechanical PR (Kieron, 20 Dec: "game/src/ folder now").
- **Several PRs**, each building green with every command working. Moves are commits of their own.

## Steps

**PR 1: the new projects (on its own, mergeable to main).** Moves no code.
1. `game.tests/`: `project.godot`, `PcShop.Game.Tests.csproj` (same gdUnit4 and test SDK versions as `PcShop.csproj`, `ProjectReference` to `../PcShop.csproj`), one test that loads the game's main scene through the reference. If GdUnit4Net cannot work with a test project nested inside the game's folder, stop and bring the plan back.
2. `tools/AudioJudge/PcShop.AudioJudge.csproj` (references Core, empty until PR 4) and `game/src/` (with a README saying what goes there).
3. Wiring: `PcShop.sln`; `PcShop.csproj` excludes `game.tests/**` (temporary); `export_presets.cfg` excludes `game.tests/*`; `.gitignore`; `Makefile` `test-game` runs both test projects, with orphan check and `make_test` time limit covering both; `setup` builds them; the analyzers' test-path rules (`src/Analyzers/SourcePaths.cs`) also apply under `game.tests/`.
4. Guard test in `tests/Core`: fixed lists of the files in `src/Game/` and `tests/Game/`, which may only shrink (the lists include 0028's new files). A new file there fails with a message naming the new place.
5. `docs/project-structure.md`, ADR 0003, and a short rule in CLAUDE.md and `docs/review-rules.md`: new code goes in the new structure; a change moves the old files it edits when that is a plain move (tests to `game.tests/`), MVP only.

**PR 2: spike** (scratch folder outside the repo, under `heavy`, private PulseAudio only): export without test code; audio folder and audio project, including a scene-attached `Node` script; sound played and judged inside a GdUnit4Net test; where the bench window can live so the released game omits it. Result: `changes/0031-project-layout/findings.md`; `docs/project-structure.md` updated. Kieron merging it is the go-ahead for PRs 3 to 5.

**PR 3: tests.** Remaining `tests/Game/` to `game.tests/`; `PcShop.csproj` loses test packages and `WithTests`.

**PR 4: audio.** Code to `game/src/Audio/` (or its own project, per findings); judging code out of Core into `tools/AudioJudge`; audio tests as `Category=Audio`; `audio_test.sh` cut to what the spike could not replace; one patterns file, the guard test, and the workflow patch.

**PR 5: game folder.** `project.godot`, `PcShop.csproj`, scenes, shaders, assets, data and the rest of `src/Game/` into `game/`; paths updated in Makefile, `tools/`, README, CLAUDE.md, `docs/`; root `Compile Remove` gone. Done when no build PR is open. Release workflow edit prepared as a patch for Kieron.

## Verification

- **Definition of done:** Any code, Command or CLI

Local runs are approved by a `po` agent first and go through `~/.local/bin/heavy`.

| Criteria (requirement) | PR | Command and expected result |
|---|---|---|
| Start: new test project works | 1 | `make test-game` runs both projects, exit 0; `make lint`, `make validate` exit 0 |
| Start: guard | 1 | the guard test fails with a fixture file added to a frozen folder, passes on the repo |
| Start: export unchanged | 1 | `export_scripts_test.sh` (`make test-tools`) exit 0, extended to reject `game.tests/` |
| AC1, AC2 (R1) | 2 | in the spike `dotnet build` and `dotnet test` exit 0; a game scene loads |
| AC3 (R2) | 2 | spike script lists the export: no test files or assemblies, exit 0 |
| AC4, AC5 (R3) | 2 | spike tests pass for the audio folder and the audio project |
| AC6, AC7 (R4) | 2 | spike audio test passes on a private null sink; findings name each part of `audio_test.sh` |
| AC8, AC26 (R5) | 2 | findings list versions, results and each `heavy` command; spike commits touch only the change folder |
| AC9, AC10 (R6) | 3 | a core test parses `PcShop.csproj`; `make test-game` exit 0 |
| AC11, AC12 (R7) | 5 | `dotnet build PcShop.sln` exit 0; a core test checks `game/` holds one project; export check finds no test files |
| AC13, AC14, AC27 (R8) | 4 | `make audio` exit 0; test listings show `Category=Audio` in audio only; source test for folder and namespace |
| AC15, AC16 (R9) | 4 | test scans the game assembly for the four types; `make coverage` exit 0 |
| AC17, AC18 (R10) | 4 | test compares the patterns file with the workflow (or its patch until applied); guard fails on a fixture |
| AC19, AC20, AC25 (R11, R14) | 5 | `make check` exit 0 (PO may cut to what can catch something), `test_times.py` passes, no frame reference changed |
| AC21 (R11) | 5 | headless start of the `play` and `fps` paths with `--quit-after` exit 0; Release dry run (human check) |
| AC22, AC23 (R12) | 5 | `grep` for old paths finds none dead; `.github/` diff empty on Claude's commits, patch in the change folder |
| AC24 (R13) | 4 | source test: one Core namespace; pinned versions unchanged |

## Risks

- Architecture decision needed: how the projects are laid out (no ADR). Kieron decided 20 Dec: write ADR 0003 (PR 1), folders `game/` and `game.tests/`.
- A test project nested in the game's folder is unproven (the GdUnit4Net example uses siblings); PR 1 step 1 settles it.
- Two Godot test runs cost a second start-up; `make test` has a 2 minute limit (ADR 0001 revisit trigger). Measured in PR 1.
- The guard's lists will clash with in-flight branches that add files to `src/Game/` or `tests/Game/` (0028, 0032).
- 0032 edits `src/Core`, the cover, screw and power views in `src/Game/`, their tests, Makefile, README and CLAUDE.md. PRs 3 and 5 move or edit the same files, so 0032's plan should use the new paths; PR 5 waits for open build PRs.
- `.github/` edits (Release `--path game`, Audio path filter) are Kieron's to push.

## Descopes

- Human check: start the Release workflow with `dry_run=true` on PR 5 and check its artifacts match a normal release, because only Kieron may run workflows. Approved: Kieron, 2026-12-20.
