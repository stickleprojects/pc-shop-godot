# Build: A power supply and a hard disk you can see inside the case

- **Change:** `changes/0017-visible-psu-and-drive/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0017-visible-psu-and-drive`
- **Built against:** `origin/main` at `1b083cb` (16 Dec 2026)
- **Coverage:** `make coverage`, run once by `make check` before the PR (see Deviations); Core (`tests/Core`): 90% lines, 80% branches; analyzer: unchanged. `src/Game` has no line coverage (0001 descope, approved).
- **First demo:** after M4: the open case shows the power supply with its fan, the hard disk and the blank bay covers, each named on hover. After M3 the hard disk LED flickers during start-up.
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 16 Dec 2026 ("approved, carry on")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

One milestone per plan step. Commits are small, one logical step each, each building and passing `make lint`. Heavy runs (Blender, headless Godot, frames) go through `~/.local/bin/heavy`, after checking `cpu-quiet`.

### M1. Parts and ordered checks in Core

- **Status:** todo
- **Goal:** the machine has a power supply and drives, runs its checks as ordered stages, and the dead card's fault lives in the card; unscrewed working cards boot; "Card secure" gives `LeftUndone`.
- **Plan steps:** 1
- **Acceptance criteria:** AC14, AC15, AC17, AC18, AC20, AC21, AC23, AC25, AC26; AC10 (partial: Core machine text), AC16 and AC19 (partial: Core side)
- **Demo:** nothing visible new, backend only (the game still plays the first job as before)
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~PowerOnChecksTests|FullyQualifiedName~CardFaultTests|FullyQualifiedName~MachineTests|FullyQualifiedName~HandBackFactsTests|FullyQualifiedName~JobTests"`
  - in engine, via `heavy`: `CardFitTest`, `GuardsTest`, `PowerLightsTest` (filtered)
- **Notes:**

### M2. The data

- **Status:** todo
- **Goal:** the power supply, drive list and card faults come from `data/first_job.json`; the disk line follows the drive list; every fixture is updated; the old shape is refused.
- **Plan steps:** 2
- **Acceptance criteria:** AC10, AC22, AC24, AC25 (data side)
- **Demo:** nothing visible new, backend only
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~ShopDataTests|FullyQualifiedName~PostScreenTests|FullyQualifiedName~PowerOnChecksTests|FullyQualifiedName~MachineTests"`
  - in engine, via `heavy`: the suites that load shop data (filtered by name)
- **Notes:**

### M3. The hard disk LED

- **Status:** todo
- **Goal:** the LED flickers from the fixed disk line until the prompt, then stays dark; dark with the dead card, no card or power off.
- **Plan steps:** 3
- **Acceptance criteria:** AC12, AC13
- **Demo:** the hard disk LED flickers during a start-up
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PostScreenTests`
  - in engine, via `heavy`: `PowerLightsTest`
- **Notes:**

### M4. The models

- **Status:** todo
- **Goal:** the power supply with fan, the hard disk and the blank bay covers are in `case_at_desktop.glb`, named, hoverable and look-only; the card, slot and screw stay clear.
- **Plan steps:** 4
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC11, AC27, AC28
- **Demo:** the open case shows the new parts and their hover labels
- **Done when:**
  - `make lint`, `make models-check` (laptop only: approved descope)
  - in engine, via `heavy`: `ModelsTest`, `DressingParts`, `HoverTest`, `ToolHoverTest`, `InsidePartsTest`, `FanSoundTest`, `CoverTest`
  - frames, via `heavy` and xvfb: `InsidePartsFramesTest`, `LabelTest`, `LidOffFramesTest`
- **Notes:**

### M5. Documents, verify and PR

- **Status:** todo
- **Goal:** README and `docs/pc-architecture.md` updated; the change marked done; the whole check green; the PR open.
- **Plan steps:** 5
- **Acceptance criteria:** AC29, AC30, AC31
- **Demo:** nothing new
- **Done when:**
  - the README/model-data Core test passes
  - `make check`, once, through `heavy`, after asking Kieron (CLAUDE.md, *Running tests*); it covers lint, coverage, in-engine, frames and validate
  - the `sdlc-verifier` subagent on `changes/0017-visible-psu-and-drive`, then the PR
- **Notes:**

## Deviations from the plan

- Milestones do not run `make local-check` (here the whole `make check`); they run `make lint` and small filtered suites, and the full `make check` runs once in M5 before the PR. Why: Kieron's rule of 15 Dec 2026 (run tests deliberately, big runs once per feature). A break elsewhere, or coverage under its floor, shows only in M5. Engineer decides: no.

## Flaky tests

None.

## Session log

- 16 Dec 2026: build plan written and approved.
