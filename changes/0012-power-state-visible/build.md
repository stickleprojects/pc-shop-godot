# Build: See and hear that the power is on: a case LED, a fan and a monitor light

- **Change:** `changes/0012-power-state-visible/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0012-power-state-visible`
- **Built against:** `origin/main` at `008118a` (2026-12-15)
- **Coverage:** `make coverage` (core and analyzer suites: 90% lines, 80% branches each). `src/Game` has no line coverage (plan Descope, approved by Kieron, 2026-12-15).
- **First demo:** after M2: the case's power LED and the monitor's lamp change colour with the machine's state in the running game.
- **Locked tests:** none
- **Status:** PR open (#71)
- **Approved:** Kieron, 2026-12-15

## Questions before approval

None.

## Milestones

Checks and test approval (Kieron approved both with this plan, 2026-12-15):
- The repo has no `make local-check`. Each milestone runs the checks in its own Done when; the full `make check` runs once, in M4.
- That approval covers running exactly the suites in each milestone's Done when, heavy ones through `heavy`. A worker that needs any other heavy run returns `BLOCKED`.

### M1. Core state and signs

- **Status:** done (b64e187, 2026-12-15; Core tests 588 pass, 38 in MachineTests and PowerSignsTests; coverage core 99.75% lines / 97.73% branches, analyzers 98.92% / 93.02%)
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

- **Status:** done (00a2e40, 2026-12-15; AssetsTest, ModelsTest, HoverTest, PowerLightsTest 57 pass; frames 37 pass; models-check ok; lint ok; coverage unchanged)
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

- **Status:** done (65c963d, 2026-12-15; Core 610 pass (Loudness, ToneCheck, WhirrCheck tests 22 of them in the last filtered run), analyzers 77 pass; coverage core 99.77% lines / 97.85% branches, analyzers 98.92% / 93.02%; FanSoundTest and AssetsTest 24 pass; lint ok; validate ok; `make audio` ok, beep over whirr 14.8 dB (minimum 12.0), whirr steady within 0.19 dB; audio-repeat 20 passed, 0 failed)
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
  Built and pushed (633148f, 9a5cf41, 8bea1ef and the audio_test.sh commit): Loudness, WhirrCheck, ToneCheck with the whirr, tone_check `--whirr`, fan.wav and make_fan.py, SoundPlayer.Fan and SetFan, PowerLights passing FanWhirrs on, FanSoundTest, AudioDriver `--whirr`, audio_test.sh. Passed so far: lint ok; Core LoudnessTests, ToneCheckTests, WhirrCheckTests 30 pass; AssetsTest 17 pass; FanSoundTest and PowerLightsTest 15 pass; `make audio` passed (whirr RMS 503.7, beep RMS 8123.7, beep over whirr 24.2 dB against 18.0; whirr alone 8.005 s, 15 windows, furthest 0.19 dB from its level; silent runs fail both modes); `make validate` ok.
  After Kieron's level decision (whirr RMS 1500, minimum margin 12 dB) everything was re-run: see the Status line. A first run after the change failed with the whirr at RMS 504.9 because the imported fan.wav was stale (the re-import had been refused by the quiet marker); after a re-import it passed, with the whirr at RMS 1505.3. The beep's peak (9969) clears the detection level (whirr peak 5433 plus 3 dB, 7674) by 2.3 dB; the click's peak (26166) by 10.6 dB.
  AC8's pause: no code needed. The sound player is pausable, so Godot pauses the Fan player with the tree and `Fan.Playing` reads false while paused (a test with `Playing` alone passed), true again on resume.

### M4. The whole loop, docs and close

- **Status:** done (e5c7d7f, 2026-12-15; one full `heavy make check` exit 0: Core 610 pass, analyzers 77 pass, in-engine 240 pass, frames 37 pass, audio check ok; FullLoopTest 1 pass; coverage core 99.77% lines / 97.85% branches, analyzers 98.92% / 93.02%; verifier and PR still to do)
- **Goal:** the full mouse-only loop checks the three signs; README, roadmap and change status updated; verifier; PR.
- **Plan steps:** 5
- **Acceptance criteria:** AC18 (and the final pass over all)
- **Demo:** the full first job in the game, with the signs following the machine.
- **Done when:**
  - `make lint` and `make coverage`
  - `heavy make test-game FILTER=FullyQualifiedName~FullLoopTest`
  - `make validate`
  - full `heavy make check`, once
  - `sdlc-verifier` on `changes/0012-power-state-visible`, then the PR
- **Notes:** `make sync-changes CHANGE=0012-power-state-visible STATUS=done FIX=1`; roadmap row to done. Human checks (listen to the whirr; look at the LED and lamp) go in the PR's "To check by hand".

## Deviations from the plan

- **The fan whirr is three times louder than first made, and the beep's minimum margin goes from 18 dB to 12 dB** (plan: Approach, *Fan sound* "about 24 dB below the beep's", and *The audio check* `BeepOverWhirrDecibels` (18 dB)). `TARGET_RMS` is 1500, about 14.7 dB under the beep. Decided by Kieron, 2026-12-15, in the build session, after hearing the first level in the game ("have to put volume on max to hear the fan, increase volume by 200%") and then 2x and 3x side by side with the beep over them (chose "3x, the second one", an option that stated the 12 dB minimum). The spec is unchanged: AC14 asks for a named margin, not a number. Engineer decides: yes (decided above; to be approved on the PR).

## Flaky tests

None.

## Session log

- 2026-12-15: build plan drafted (orchestrator).
- 2026-12-15: build plan approved by Kieron, with both recommendations.
- 2026-12-15: M1 done (b64e187).
- 2026-12-15: M2 done (00a2e40). LEDs 14 x 10 mm, monitor light 16 x 10 mm; in the 640x480 start view the LED is 11 x 8 px and the lamp 10 x 7 px, contrast 6.39:1.
- 2026-12-15: M3 built, pushed; coverage and the 20-run audio check wait on the cpu-quiet marker.
- 2026-12-15: human checks (plan, Descopes) by Kieron in the running game with the fan at RMS 1500, answered "all good": the fan's volume, Esc, and the lights with the cover on. Then, with the game reopened for the cover off: "lights work properly on monitor and pc". Both human checks are done; M4 lists them in the PR as done.
- 2026-12-15: M3 done (65c963d).
- 2026-12-15: M4 done (e5c7d7f): FullLoopTest reads the three signs, README, roadmap row and change.toml done; origin/main merged first.
- 2026-12-15: AC15 frame check extended to the hard disk LED (b80418b), 37 frame tests pass; PR #71 opened.
