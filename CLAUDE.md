# PC Shop (Godot)

A PC repair and build shop game: the player opens a machine, finds the fault with real diagnostic tools, fixes it and closes it up, all hands-on in 3D. Built in Godot 4 (C#, the .NET build), with a deliberately retro look: drawn at 640×480 and scaled up crisp, with real lighting, shadows, textures, outlines and hover labels.

It succeeds a DOS/486 version frozen on 13 Dec 2026 (README, *History: why Godot*); the models, attachment points and bench rules carried over, the code did not. The README is the full description of the game: keep it complete, and never rely on the old repo.

- Work goes through the claude-sdlc pipeline: `/sdlc-intent`, `/sdlc-plan`, `/sdlc-build`, `/sdlc-pr`, `/sdlc-next`.
- It is an original game: no names, art, brands or content from existing games. Assets are made by us (Blender, through the Blender MCP) or sourced under a licence that allows their use, with source URL, author and licence recorded beside them (README, *Content pipeline*). Each model is drawn by its own folder's `build.py` and exported to a committed `.glb`; no `.blend` is committed.
- Identifiers and comments are English. C#, formatted and checked with `dotnet format`: a plain core (`src/Core`, Godot's value types only, tested with xUnit) under a thin Godot layer (`src/Game`, the Godot project, tested in engine with GdUnit4Net from `tests/InEngine`). Shaders are Godot shader files.
- **Where code goes** is in `docs/project-structure.md` (ADR 0003): the layers (`src/Domain` <- `src/Core` <- `src/Controller` and `src/Presentation` <- the game), the areas and their namespaces. New code goes there; a file in the wrong place moves when a change edits it, when that is a plain move. Game code goes in `src/`, test code in `tests/`, a tool in `tools/<name>/src` and `tools/<name>/tests`. In-engine suites go in `tests/InEngine/`.
- Targets: Linux and Windows desktop.

Deploy targets: none
Bug path: fast
Tooling paths: tools/ .github/actions/ .sdlc-local/hooks/ Makefile
Merging: PRs merge with a merge commit, never squashed (`SDLC_AUTO_MERGE=merge`; squash is off in the repo settings), so the worktree tools and `git branch -d` see a branch as merged and a bug fix keeps its failing-test commit ahead of the fix.

## Commands

| Command | Does |
|---|---|
| `make setup` | Provides the Godot .NET build in `.tools/` (see the Godot bullet below), restores and builds, and imports the project headless |
| `make blend` / `make models-check` | `make blend` draws every part and prop into `build/models.blend` (never committed). `make models-check` rebuilds every `build.py` and compares each `.glb` byte for byte, for the shipped and the test library (`tests/InEngine/Fixtures/parts`). Both need Blender: run them through `~/.local/bin/heavy` |
| `make play` | Builds and opens the game in a real window for a playtest, with no faults in the job (`JOB=<file>` plays that job file as it is, e.g. `JOB=src/Game/data/first_job.json`). Exclusive: takes the CPU lock and the quiet marker itself; ask Kieron first |
| `make fmt` / `make lint` | `dotnet format`; lint is `dotnet format whitespace . --folder --verify-no-changes` (using order is not checked), a build (which runs the analyzer), shellcheck and ruff |
| `make coverage` | The xUnit suites of the plain libraries (`Domain`, `Core`, `Controller`, `Presentation` together), of the analyzer and of the tools with tests (`tools/*/tests`): 90% lines and 80% branches each, or it fails |
| `make test` | `make coverage`, then the in-engine GdUnit4Net suites (`tests/InEngine`), headless; reports in `reports/` |
| `make test-job` | The first job played start to finish with the mouse (`tests/InEngine/FirstJob`) at normal speed, within the `make_test_job` limit; in `make check`, outside `make test` |
| `make frames` | The frame suites (`tests/InEngine/Frames`): real rendering on Mesa software GL under `xvfb-run`; frames go to `reports/frames/`. Heavy: run it through `~/.local/bin/heavy` |
| `make check-machines` | The machine check (change 0027): each shipped job's machine (`src/Game/data/*_job.json`) asked for its errors (exit 1) and notes (printed, exit 0), and every shipped part asked on its own: a shipped part with a power figure outside the typical range fails too (exit 1). Rules in `src/Core`, numbers in `src/Game/data/machine_rules.json` and `typical_power.json`; errors, notes and `--job` / `--parts` / `--shipped-parts` are in the README, *The machine check*. Part of `make check` |
| `tools/part_bench.sh PART_ID` | The report of one part (change 0028), with four pictures of it alone and four in place (it calls 0030's `tools/part_pictures.sh` unchanged): run it through `~/.local/bin/heavy`; not part of `make check` or CI. README, *The part test bench*. Its window: `make bench PART=<id>` (exclusive, ask Kieron first) |
| `make check` | lint, test-tools, test, frames, audio, machines, validate, exec-bits: the full check |
| `make check-pr` | What CI runs on a PR: the full check, minus the Godot, frame and audio tests when only workflow files, `.sdlc/`, `.claude/` and documents changed (README, *What CI runs*) |
| `make check-docs` | validate and the core tests, some of which check the README and `docs/`: what CI runs on a documents-only PR once `SDLC_PR_DOCS_TARGET=check-docs` is set |
| Make a release | Start the Release workflow by hand (Actions, Release, Run workflow, or `gh workflow run release.yml -f branch=<branch> -f prerelease=<true\|false> -f dry_run=<true\|false>`; README, *Making a release*). Only once it is on `main`; never in ordinary CI |
| `tools/watch_pr.py N HH:MM` | Watches PR N (*Watching PRs*) |
| One core suite | `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~ModelNamesTests` |
| One in-engine suite | `make test-game FILTER=...` (or `dotnet test tests/InEngine/PcShop.Game.Tests.csproj --settings tests/InEngine/.runsettings --filter FullyQualifiedName~ModelsTest`, `GODOT_BIN` set) |

- Godot is the 4.7.2 **.NET** build; `tools/godot/version.env` is the one place its version and pinned zip SHA512 live. `make` points `GODOT` (and `GODOT_BIN`, which GdUnit4Net reads) at `.tools/godot/...`, which `tools/fetch_godot.sh` provides (in a worktree it copies the main checkout's verified copy first, else downloads, checked against the SHA512 in `version.env`; git-ignored); CI runs the same script. `~/.local/bin/godot` is the plain build: it cannot run C#, so use `$(GODOT)`.
- The .NET SDK is pinned in `global.json`; the projects target net8.0 and roll forward.
- GdUnit4Net: api 5.1.0-rc7 with test adapter 3.2.0 (stable 5.0.0 does not build against 4.7.2; README, *Tech stack*). Suites in `tests/InEngine` carry `[TestSuite]` and `[RequireGodotRuntime]`; it is a project of its own that references the game, `src/Game/PcShop.csproj`, which holds no test code.
- `src/Domain` and `src/Core` use only Godot's value types, from the `GodotSharp` package at the version in `tools/godot/version.env` (ADR 0001, Amendment 1); the analyzer rule PCS0005 and `GodotAllowlistTests` enforce the allowlist. The coding-standards analyzer is `src/Analyzers` (PCS0001 to PCS0005; its README). Game code has no line coverage (approved descope, change 0001); its behaviour is tested in engine.
- Frame reference images come from CI's software renderer or are compared with a tolerance; never from a local GPU.

- **Only Kieron changes or runs workflows on GitHub.** Claude's GitHub App has no permission to (README, *Workflow permissions*). When a workflow has to change or run, stop and tell Kieron which one and why; prepare the commit only when he asks, and he pushes it. If GitHub rejects a push over a workflow, report it; never look for a way round it, such as his own login.

## Conventions

Tools check these where they can, the review where none can:
- Analyzer rules (`src/Analyzers`, README there) and their severities: `.editorconfig`.
- Shared test helpers and constants: `tests/InEngine/Support/`.
- Review rules, with examples and severities: `docs/review-rules.md`.
- Naming numbers: `docs/review-rules.md` rule 2 (names say meaning; no formulae disguised as constants).
- Guardrail habit: a review finding's fix comes with a lint or analyzer rule where one is possible.
- Write it only where it adds value: use the production mechanism, the BCL or a well-known library before writing anything, and link the evidence (file:line or commit) when you push back on a review (`docs/review-rules.md`, rule 12; ADR 0006).

## Watching PRs

Every session and subagent that waits on a PR runs `tools/watch_pr.py <number> <deadline HH:MM>` in the background, never a hand-written loop.

1. Start it without `--known`. If something already needs attention (an open thread, a failing check, behind main, all green), it says so and exits at once: deal with that first.
2. Then start it with `--known` to wait for changes. It exits on the first one, or at the deadline, with one line saying what happened.
3. Act on what it says, then start it again, until the PR merges. One watch per PR: stop the old one first.

## Owning a PR

- After opening a PR, and after it merges, run `make board WRITE=1` (it sets the milestone and Stage; a change with no issue is only reported, and `CREATE=1` opens it).
- Every PR you open is yours until it merges; before you end, the PO has handled the Claude review of your last head, or you hand the PR to a running session.
- Call a fresh `po` agent (Agent tool, `subagent_type` po, `model` opus) when the PR opens, when the Claude review posts findings, and when it is green. That run posts the opinion and requests Kieron's review.
- Never request stickleprojects' review yourself, and never before checks are green and a PO has commented.
- Write "Approved: Kieron" only for his own words, quoted, never a menu pick or a plan summary; else the entry stays under "Descope: needs approval", which lists only a requirement the PR does not deliver (doubts go under `## Notes`).
- Watch with `tools/watch_pr.py` (*Watching PRs*). Every Agent call sets `model`.
- Local test lists go to a PO, not Kieron. Keep the terminal quiet: short messages to the PO only.

## Test speed

`make test` has to stay inside the limit in `tests/time_limits.json` (about 2 minutes in CI; `tools/test_times.py` lists the slowest tests and fails a run over it). Kieron, 17 Dec 2026 (change 0021, issue #86; README, *What CI runs*):
- **In-engine tests do not repeat core rules.** A rule is tested once, in core (`docs/review-rules.md`, rule 9); the in-engine test shows only what the engine adds (the node shows it, the mouse reaches it).
- **A test starts at its state** through `StartAt.*` (`tests/InEngine/Support/`) and runs at `TestClock.Fast`, unless it measures a real duration (listed in `tests/InEngine/kept_at_normal_clock.txt`, which call `TestClock.AssertNormal()`). Only the four mouse tests (screw, cover, card, power switch) and `tests/InEngine/FirstJob` play through to a state.
- **Time limits live in `tests/time_limits.json` only**; a limit is at least 1.5 times the CI time, and a change adds an entry with its reason and measurement.

## Running tests

Kieron, 15 Dec 2026:
- Before a local run, a PO (*Owning a PR*) approves the list: which tests, what each could catch in this change, what is left out. A full `make check` needs a justification the PO agrees with. A window (`make play`, `make fps`) still needs Kieron's OK. This never holds up opening or pushing a PR (Kieron, 18 Dec 2026).
- Match the tests to what the change touches; when a plan calls for a full run that can't catch anything here, say so and suggest the smaller set.
- Push only finished work whose relevant tests pass locally, in one batch of fixes; never push to CI to see what happens. Required checks still pass before a merge.
- The laptop is shared: headless Godot and xvfb runs go through `~/.local/bin/heavy` after checking `$XDG_RUNTIME_DIR/cpu-quiet`; a live window or recording is exclusive (global CLAUDE.md).
