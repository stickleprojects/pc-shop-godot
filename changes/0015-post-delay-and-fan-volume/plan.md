# Plan: A start-up delay before the power-on checks, and a fan volume that depends on the cover

Spec: ./spec.md (checked against b360b5d)

**Read first: descopes and risks**

- Human check: Kieron picks the fan's two volumes by ear before the code merges.
- Descope: the core test for the Esc freeze checks that nothing moves while no time is passed in. The in-game test proves that Esc really stops the time.
- The fan can only go 2.65 dB louder than today before the beep is less than 12 dB above it. The intent said "about 3 dB".
- `make test` is already over ADR 0001's 2-minute mark (4 min 23 s in game). Kieron, 16 Dec 2026: keep going.

## Context

Today `Machine.PowerOn` decides the result of the checks at once, so the beep and the memory count start with the click of the switch. The fan plays `fan.wav` at one fixed level. Kieron asked for a short start-up delay (1 second for the 386 AT), a volume for each fan model and a noise reduction for each case model.

## Approach

**The machine gets a starting-up state, in Core.** `Machine.PowerOn` only switches on. `Machine.Advance(seconds)` counts the start-up delay, and when it is over runs the checks once and raises `Checked` with the result. The card is judged at that moment, so undoing its screw during the delay gives the video fault. `BootedSinceChange` is set only by the checks, so the delay never counts as a boot, and an earlier boot still counts (R11). Switching off drops the delay and stops the fan at once, as it does today in a running machine. Switching on starts a new delay.

**The game layer only passes time in.** `PowerSwitch._Process` calls `Advance`. It is a pausable node, like `MonitorView` and the fan's player, so the Esc menu stops all three where they are. `PowerSwitch` plays the beep and starts the monitor on `Checked` instead of on the click.

**Fans and cases are models in the data.** `data/first_job.json` gets:

```json
"machine": { "name": "386 AT", "year": 1989, "startUpSeconds": 1, "case": "at-desktop", "fan": "psu-fan" },
"caseModels": { "at-desktop": { "noiseReductionDb": 2.5 } },
"fanModels": { "psu-fan": { "volumeDb": 2.5 } }
```

The machine names its case and its fan, so another machine can use the same models, and several fans can be added later. Volumes are in decibels relative to `fan.wav` as it is. Cover on is then 2.5 - 2.5 = 0 dB, which is exactly today's volume, and cover off is 2.5 dB louder. The sound file doesn't change.

**The fan gets louder as soon as the cover starts to slide** (Kieron, 16 Dec 2026), and quiet again only when `CoverState.IsClosed`. `CoverState.Changed` already reports every move. Only the player's `VolumeDb` changes, so the sound never restarts.

**Build or adopt:** nothing here replaces a library. A Godot `Timer` could count the delay, but then the rule would sit in the Godot layer, outside the core's tests.

## Steps

1. **Data.** `src/Core/ShopData.cs`, `src/Core/ShopJson.cs`, new `src/Core/FanModel.cs` and `src/Core/CaseModel.cs`, `data/first_job.json`, the fixtures in `tests/Core/Fixtures/shop/` and `tests/Game/Fixtures/`, `docs/shop-data.md`. Parse the new keys. Reject a missing or negative `startUpSeconds`, a missing or negative `volumeDb` or `noiseReductionDb`, and a machine that names a model the data doesn't have.
2. **The start-up delay in Core.** `src/Core/Machine.cs`, `src/Core/Shop.cs`, `tests/Core/MachineTests.cs`, `PowerSignsTests.cs`, `JobTests.cs`, `CardCarryTests.cs`. `PowerSigns` needs no change: the light is amber while there is no picture.
3. **The fan's level in Core.** New `src/Core/FanLevel.cs`: the fan's volume, less the case's noise reduction when the cover is closed. It also holds the smallest difference between cover on and off that we accept (2 dB, chosen, not derived). Tests in new `tests/Core/FanLevelTests.cs`.
4. **The game layer, with its tests.** `src/Game/PowerSwitch.cs` (advance, `Checked`), `src/Game/SoundPlayer.cs` (`SetFanLevel`), `src/Game/Bench.cs` (wires the cover's `Changed` to the level, and sets it at the start). New helper `FinishStartUp` in `tests/Game/Support/BenchHelpers.cs`, which passes the delay's time straight to the machine, so tests that aren't about the delay don't wait for it. Update the suites that switch the power on: `BeepTest`, `PowerTest`, `PowerLightsTest`, `FanSoundTest`, `CardFitTest`, `HandBackTest`, `GuardsTest`, `DataFixtureTest`, `FullLoopTest`, `Frames/MonitorFramesTest`, `Frames/PowerLightsFramesTest`. `FullLoopTest` waits for the real delay.
5. **README**: the first job's steps 2 and 7, and *Sound and captions*.
6. **Samples for the ear check.** Three pairs (cover on, then cover off), each with the beep over it, made into the scratch folder and not committed. Put the chosen numbers in `data/first_job.json`.

| Sample | Cover on | Cover off | Difference |
|---|---|---|---|
| A | today | +2.5 dB | 2.5 dB |
| B | -2 dB | +2.5 dB | 4.5 dB |
| C | -4 dB | +2.5 dB | 6.5 dB |

This is small enough for one build session, with a commit for each step. Steps 2 and 4 go in one commit if the solution doesn't build between them.

## Verification

- **Definition of done:** Any code, UI, Data or schema

While building, run only the suites named here, with `--filter`. Run lint before the push, and the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1, AC2 (R1) | `MachineTests`: switched on, the LED and fan signs are on and `Checked` has not been raised. Just under the delay: still not. At the delay: raised once | pass |
| AC3 (R1) | `PowerTest`, through the real switch and the real delay: fan and LED at once, no beep or text until the delay has passed. One case with the dead card, one with the working card | pass |
| AC4 (R2) | `ShopDataTests`: the shipped data gives 1 second | pass |
| AC5 (R2) | `MachineTests`: a shop opened from data with 2.5 seconds | pass |
| AC6 (R2) | `ShopDataTests`: invalid fixtures, delay missing and delay negative. The error names the key | pass |
| AC7, AC8 (R3, R4) | `ShopDataTests`: every shipped model has its value. Invalid fixtures: value missing, unknown model named | pass |
| AC9 (R4) | `FanLevelTests`: three fan and case pairs, cover on and off | pass |
| AC10, AC11 (R5) | `FanSoundTest`: the cover is dragged off and back on with the machine running. The level is Core's by the next frame, changes at the first slide, returns only when closed, and the playback position keeps going with no restart | pass |
| AC12 (R6) | `MachineTests`: 0.4 s in, nothing moves while no time is passed in, then 0.6 s more finishes it. `PostScreen`'s text stays the same for the same time (see Descopes) | pass |
| AC13 (R6) | `PauseMenuTest`: Esc during the delay, and again during the memory count. Still switched on, fan paused, text frozen, then all carry on from there | pass |
| AC14 (R7) | `FanLevelTests`, on the shipped data and the real `fan.wav` and `beep_tone.wav`: cover on no louder than 0 dB, cover off at most 3 dB above it or the beep margin, beep at least `ToneCheck.BeepOverWhirrDecibels` above both | pass |
| AC15 (R7) | `FanLevelTests`: the difference is at least the smallest we accept | pass |
| AC16, AC17 (R8) | `MachineTests`: off during the delay: the fan and LED signs go off at once, and no checks come however long passes. On again: a full new delay | pass |
| AC18 (R8) | `PowerTest`, through the switch: off during the delay, the fan's player is stopped, and no beep or text comes afterwards. On again: a full delay | pass |
| AC19, AC20 (R9) | `PowerSignsTests`, and `PowerLightsTest` for the lamp's colour: amber in the delay, green with the picture | pass |
| AC21 | `make test` | exit 0 |
| AC22 (R10) | `make validate`, and a read of `docs/shop-data.md` and the README against the data | exit 0, all three values described |
| AC23, AC24 (R11) | `JobTests` in Core, and `HandBackTest` through the ticket's button: refused with "the machine doesn't boot" in the first delay, with the money and ticket unchanged. Allowed after the checks, and allowed in a later delay | pass |
| Extra | `MachineTests`: the bracket screw undone during the delay gives the video fault | pass |

AC14's 3 dB limit applies only between the shipped cover-on and cover-off levels if the cover-on level stays at today's. If Kieron picks sample B or C, the limit is checked from today's volume, as R7's "lowered instead" allows.

## Risks

- **Tests that expect the beep at once.** Many suites switch the power on. The shared helper keeps each change to one line, and `make test` finds any that were missed.
- **The fan's margin is small.** With today's sound files the beep is 14.65 dB above the fan, so cover off can be at most 2.65 dB louder than today. AC14's test fails if a later number goes past that.
- **The recorded audio check** (`make audio`) plays the fan without a machine, so it stays at 0 dB, as now. The cover-off level is checked by calculation, not by recording.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the current architecture for this change. Most tests skip over the delay, and test speed stays its own change. Kieron, 16 Dec 2026. No other trigger is met.

## Descopes

- Descope: AC12's pause is not tested as a paused state in Core, only as no time being passed in, because Core has no clock or pause of its own; AC13's in-engine test proves that Esc stops the time. Approved: Kieron, 2026-12-16.
- Human check: listen to samples A, B and C, each with the beep over it, pick the fan's two volumes, then take the cover off in the running game and hear the change, because no test can judge whether a difference is noticeable and pleasant. Approved: Kieron, 2026-12-16.
