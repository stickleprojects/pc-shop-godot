# PC Shop (Godot)

A PC repair and build shop game: the player opens a machine, finds the fault with real diagnostic tools, fixes it and closes it up, all hands-on in 3D. Built in Godot 4 (C#, the .NET build) with a deliberately retro look: the scene is drawn at 640×480 and scaled up crisp, with real lighting, shadows, textures, edge outlines and hover labels, so every part is recognisable at a glance.

It is the successor to a DOS/486 version that was frozen on 13 Dec 2026 (README, *History: why Godot*). The Blender models, the named attachment points and the bench rules carried over from it; the DOS code did not. The README is the full description of the game: keep it complete, and never rely on the old repo.

- Work goes through the claude-sdlc pipeline: `/sdlc-intent`, `/sdlc-plan`, `/sdlc-build`, `/sdlc-pr`, `/sdlc-next`.
- It is an original game: no names, art, brands or content from existing games. Assets (models, textures, sounds, fonts) are either made by us (models and textures in Blender, through the Blender MCP) or sourced from the internet under a licence that allows their use in the game; a sourced asset is recorded with its source URL, author and licence beside it (for example a `README.md` in its folder). Nothing is taken from an existing game. Each model is drawn by its own folder's `build.py` (`assets/parts/<library>/<kind>/<model>/`, props in `assets/props/<name>/`) and exported to a committed `.glb`; no `.blend` is committed (`make blend` writes `build/models.blend` to look at them together).
- Identifiers and comments are English. C#, formatted and checked with `dotnet format`: a plain core (`src/Core`, Godot's value types only, tested with xUnit) under a thin Godot layer (`src/Game`, tested in engine with GdUnit4Net). Shaders are Godot shader files.
- Targets: Linux and Windows desktop.

Deploy targets: none
Bug path: fast
Tooling paths: tools/ .github/actions/ .sdlc-local/hooks/ Makefile
Merging: PRs merge with a merge commit, never squashed (repo variable `SDLC_AUTO_MERGE=merge`; squash merging is off in the repo settings). A merged branch then stays recognisably merged, so the worktree tools and `git branch -d` see it, and a bug fix keeps its failing-test commit ahead of the fix in main's history.

## Commands

| Command | Does |
|---|---|
| `make setup` | Provides the Godot .NET build in `.tools/` (copied from the main checkout in a worktree if that copy is verified, else downloaded; git-ignored, checked against the SHA512 pinned in `tools/godot/version.env`), restores and builds, and imports the project headless |
| `make blend` / `make models-check` | `make blend` draws every part and prop into `build/models.blend` (never committed) to look at them together. `make models-check` rebuilds every `build.py` and compares each `.glb` byte for byte, for the shipped library and the test library (`tests/Game/Fixtures/parts`). Both need Blender: run them through `~/.local/bin/heavy` |
| `make play` | The game in a real window for a playtest, with no faults in the job (`JOB=<file>` plays another job file). Exclusive: takes the CPU lock and the quiet marker; ask Kieron first |
| `make fmt` / `make lint` | `dotnet format`, and `dotnet format whitespace . --folder --verify-no-changes` (whitespace only; using order is not checked) plus a build of the solution (which runs the analyzer), shellcheck and ruff, on our code |
| `make coverage` | The core's and the analyzer's xUnit suites with coverlet: 90% lines and 80% branches each, or it fails |
| `make test` | `make coverage`, then the in-engine GdUnit4Net suites (`tests/Game`), headless; reports in `reports/` |
| `make test-job` | Group 4: the first job played start to finish with the mouse (`tests/Game/FirstJob`), at the game's normal speed, within the `make_test_job` limit; part of `make check`, outside `make test` |
| `make frames` | The frame suites (`tests/Game/Frames`): real rendering, OpenGL 3 on Mesa software GL under `xvfb-run` (a 2048x1536 display); comparison frames go to `reports/frames/`. Heavy: run it through `~/.local/bin/heavy` |
| `make play` | Builds and opens the game for a playtest, with no faults in the job so Kieron can go straight through it (`JOB=<file>` plays that job file as it is, e.g. `JOB=data/first_job.json`). Takes the CPU lock and the quiet marker itself |
| `make check-machines` | The machine check (change 0027): the machine of each shipped job (`data/*_job.json`) asked for its errors (a part that cannot go in its slot, slots that overlap or face each other, parts that run into each other, a power rail overdrawn: exit 1) and notes (larger than standard, no room, sticking out of the case: printed, exit 0). Rules in `src/Core`, numbers in `data/machine_rules.json`, sizes from each `model.glb`; `--job` and `--parts` take a folder outside the game (README, *The machine check*). Part of `make check` |
| `make check` | lint, test-tools, test, frames, audio, machines, validate, exec-bits: the full check |
| `make check-pr` | What CI runs on a PR once `SDLC_PR_CHECK_TARGET=check-pr` is set: the full check, but without the Godot, frame and audio tests when only workflow files, `.sdlc/`, `.claude/` and documents changed (README, *What CI runs*) |
| `make check-docs` | validate and the core tests, some of which check the README and `docs/`: what CI runs on a documents-only PR once `SDLC_PR_DOCS_TARGET=check-docs` is set |
| Make a release | Start the Release workflow by hand: Actions, Release, Run workflow, or `gh workflow run release.yml -f branch=<branch> -f prerelease=<true\|false> -f dry_run=<true\|false>` (README, *Making a release*). It only runs once it is on `main`. Never in ordinary CI |
| `tools/watch_pr.py N HH:MM` | Watches PR N in the background until something needs attention, then says what (`--known`: changes only, not what already needs attention). Use it for every PR watch, not a hand-written loop |
| One core suite | `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~ModelNamesTests` |
| One in-engine suite | `make test-game FILTER=...`, or `dotnet build PcShop.csproj && dotnet test PcShop.csproj --no-build --settings .runsettings --filter FullyQualifiedName~ModelsTest` with `GODOT_BIN` set |

- Godot is the 4.7.2 **.NET** build; `tools/godot/version.env` is the one place its version and pinned zip SHA512 live. `make` points `GODOT` (and `GODOT_BIN`, which GdUnit4Net reads) at `.tools/godot/...`, which `tools/fetch_godot.sh` provides (in a git worktree it copies the main checkout's verified copy first, else it downloads); CI runs the same script in `.github/actions/setup-stack/action.yml`. `~/.local/bin/godot` is the plain build: it cannot run C#, so use `$(GODOT)`.
- The .NET SDK is pinned in `global.json` (10.0 on the laptop). The projects target net8.0 and roll forward to the installed runtime.
- GdUnit4Net: api 5.1.0-rc7 with test adapter 3.2.0. Stable 5.0.0 does not build against 4.7.2 (its generated runner references `GdUnit4TestRunnerHost`, which it lacks). Suites in `tests/Game` carry `[TestSuite]` and `[RequireGodotRuntime]`; they compile into `PcShop.csproj` in every configuration except the two export ones, because the runner always builds Debug.
- `src/Core` uses only Godot's value types, from the `GodotSharp` package at the version in `tools/godot/version.env` (ADR 0001, Amendment 1); the analyzer rule PCS0005 and `GodotAllowlistTests` enforce the allowlist. The coding-standards analyzer is `src/Analyzers` (PCS0001 to PCS0005, errors, run by the build and `make lint`; `src/Analyzers/README.md`). Game code has no line coverage (an approved descope in change 0001's plan); every behaviour there is tested in engine.
- Reference images for frame checks are made in CI's software renderer (GitHub's runners have no GPU), or compared with a tolerance; never taken from a local GPU.

- **Only Kieron changes or runs workflows on GitHub.** Claude's GitHub App has no permission to (README, *Workflow permissions*). When a GitHub Actions workflow has to change or run, stop and tell Kieron which one and why. Prepare the commit only when he asks for it, and he pushes it. If GitHub rejects a push over a workflow, report it; never look for a way round it, such as his own login.

## Conventions

Standards that tools check where a tool can, and the review checks where none can:
- Analyzer rules (`src/Analyzers`, README there) and their severities: `.editorconfig`.
- Shared test helpers and constants: `tests/Game/Support/`.
- Review rules, with examples and severities: `docs/review-rules.md`.
- Naming numbers: `docs/review-rules.md` rule 2 (names say meaning, never the number; no formulae disguised as constants).
- Guardrail habit: a review finding's fix comes with a lint or analyzer rule where one is possible.

## Watching PRs

Every session and subagent that waits on a PR uses `tools/watch_pr.py <number> <deadline HH:MM>`, run in the background, never a hand-written loop (one missed a review finding on #59 for an hour).

1. Start it without `--known`. If something already needs attention (an open thread, a failing check, behind main, all green), it says so and exits at once: deal with that first.
2. Then start it with `--known` to wait for changes. It exits on the first one, or at the deadline, with one line saying what happened.
3. Act on what it says, then start it again, until the PR merges. One watch per PR: stop the old one first.

## Test speed

In-engine tests are fast, and `make test` has to stay inside the limit in `tests/time_limits.json` (about 2 minutes in CI; `tools/test_times.py` lists the slowest tests and fails a run over it). Kieron, 17 Dec 2026 (change 0021-test-speed, issue #86):
- **In-engine tests do not repeat core rules.** A rule the core tests already prove is not asserted again in `tests/Game`; the in-engine test shows only what the engine adds (the node shows it, the mouse reaches it). A rule is tested once, in core (`docs/review-rules.md`, rule 9).
- **A test starts at its state** through `StartAt.*` (`tests/Game/Support/`) and runs at `TestClock.Fast`, unless it measures a real duration (the list `tests/Game/kept_at_normal_clock.txt`, which calls `TestClock.AssertNormal()`). Only the four mouse tests (screw, cover, card, power switch) and `tests/Game/FirstJob` play through to a state.
- **Time limits live in `tests/time_limits.json` only** (`make test`, `make test-job`, `tests/Core/EngineSpeedTests.cs`); a limit is at least 1.5 times the time measured in CI, and a change adds an entry with its reason and measurement.

## Running tests

Run tests deliberately, so that each run is worth its time (Kieron, 15 Dec 2026):
- Before running tests locally, tell Kieron which tests would run, what each could catch in this change and what is left out, and get his approval. This rule is about local runs (an agent running `make check` or another full suite by habit); it never holds up opening or pushing a PR. Push and open PRs without asking (Kieron, 18 Dec 2026).
- Match the tests to what the change touches. When a skill or plan calls for a full run that can't catch anything here, say so and suggest the smaller set.
- Push only finished work whose relevant tests pass locally, with fixes batched into one push. Never push to CI to see what happens (that is about unfinished work, not a reason to wait for approval).
- Required checks still have to pass before a merge.

## The shared laptop

Several Claude sessions share this laptop, and Kieron playtests on it. Headless Godot and xvfb runs (`make test`, `make frames`, `make check`, imports) are heavy: run them through `~/.local/bin/heavy`, and check `$XDG_RUNTIME_DIR/cpu-quiet` first. A live Godot window or a recording is exclusive (the global CLAUDE.md has the rules).
