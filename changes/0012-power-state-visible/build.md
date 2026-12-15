# Build: See and hear that the power is on: a case LED, a fan and a monitor light

- **Change:** `changes/0012-power-state-visible/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0012-power-state-visible`
- **Built against:** `origin/main` at `008118a` (2026-12-15)
- **Coverage:** `make coverage` (core and analyzer suites: 90% lines, 80% branches each). `src/Game` has no line coverage (plan Descope, approved by Kieron, 2026-12-15).
- **First demo:** after M2: the case's power LED and the monitor's lamp change colour with the machine's state in the running game.
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

1. **Done when and `make check`.** This repo has no `make local-check`; its full check is `make check` (lint, tests, frames, audio, validate), which is heavy. Each milestone's Done when is therefore `make lint`, `make coverage` and the in-engine/frame/audio suites that milestone touches, run through `heavy`, as the plan's *Test runs* paragraph says. Full `make check` is run once, in M4, only if Kieron agrees (plan AC18). Recommendation: as written. Alternative: full `make check` every milestone (slow, and it competes for the shared laptop's CPU).
2. **Test approval per run.** CLAUDE.md requires telling Kieron which tests run and getting his OK before each heavy run or push. Workers cannot ask. Recommendation: approving this build plan also approves, for each milestone, running exactly the suites in its Done when through `heavy`; a worker that needs more returns `BLOCKED`. Alternative: each worker returns `BLOCKED` before every heavy run.

## Milestones

### M1. Core state and signs

- **Status:** todo
- **Goal:** `Machine` knows its fan and picture; `PowerSigns.Of` decides case LED, whirr and monitor light.
- **Plan steps:** 1
- **Acceptance criteria:** AC1, AC2, AC3
- **Demo:** nothing, backend only
- **Done when:**
  - `make lint`
  - `make coverage`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~MachineTests` and `...~PowerSignsTests`
- **Notes:**

### M2. Models and lights

- **Status:** todo
- **Goal:** `power_led`, `hard_disk_led` and `monitor_light` parts exist; `PowerLights` lights them from `PowerSigns`; frame checks size and contrast.
- **Plan steps:** 2, 3
- **Acceptance criteria:** AC4, AC5, AC6, AC7, AC10, AC11, AC12, AC15 (the part about meshes, materials and pixels), AC17
- **Demo:** switch the machine on in the game: the power LED lights green, the monitor lamp goes amber or green.
- **Done when:**
  - `make lint` and `make coverage`
  - `heavy make models-check` (laptop only; result recorded in the PR)
  - `heavy make test-game FILTER=FullyQualifiedName~AssetsTest`, `~ModelsTest`, `~HoverTest`, `~PowerLightsTest`
  - `heavy make frames` (includes `PowerLightsFramesTest`, `LabelTest`, `ColourModesTest`, `TexturesTest`)
- **Notes:** only `case_at_desktop.glb` and `monitor.glb` may change. Final LED sizes recorded in the PR.

### M3. The whirr and the audio check

- **Status:** todo
- **Goal:** a looping fan sound plays while the machine runs and pauses with Esc; `make audio` still passes and now checks the whirr.
- **Plan steps:** 4
- **Acceptance criteria:** AC8, AC9, AC13, AC14, AC14b, AC16
- **Demo:** switch the machine on and hear a quiet fan whirr; Esc silences it.
- **Done when:**
  - `make lint` and `make coverage`
  - `heavy make test-game FILTER=FullyQualifiedName~FanSoundTest` and `~AssetsTest`
  - `heavy make audio` (private PulseAudio only, per the no-sound-to-speakers rule) and a silent run that must fail
  - `make validate`
  - `heavy make audio-repeat RUNS=20`
- **Notes:** no workflow changes (`audio.yml` already runs `make audio`).

### M4. The whole loop, docs and close

- **Status:** todo
- **Goal:** the full mouse-only loop checks the three signs; README, roadmap and change status updated; verifier; PR.
- **Plan steps:** 5
- **Acceptance criteria:** AC18 (and the final pass over all)
- **Demo:** the full first job in the game, with the signs following the machine.
- **Done when:**
  - `make lint` and `make coverage`
  - `heavy make test-game FILTER=FullyQualifiedName~FullLoopTest`
  - `make validate`
  - full `heavy make check`, if Kieron agrees (otherwise CI's required checks)
  - `sdlc-verifier` on `changes/0012-power-state-visible`, then the PR
- **Notes:** `make sync-changes CHANGE=0012-power-state-visible STATUS=done FIX=1`; roadmap row to done. Human checks (listen to the whirr; look at the LED and lamp) go in the PR's "To check by hand".

## Deviations from the plan

None yet.

## Flaky tests

None.

## Session log

- 2026-12-15: build plan drafted (orchestrator).
