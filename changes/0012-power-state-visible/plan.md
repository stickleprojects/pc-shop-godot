# Plan: See and hear that the power is on: a case LED, a fan and a monitor light

Spec: ./spec.md (checked against e836a1c)

## Context

Kieron's playtest of 0008 (15 Dec 2026) found that a machine that is on looks almost the same as one that is off. The painted lamps mislead: the case LEDs never change and the monitor's lamp is always red. This change makes the case LED, a fan whirr and the monitor's lamp follow the machine's state.

**Build order:** #67 (0008 M4) merges first. It adds `tests/Game/Support/DressingParts.cs`, whose list names `leds`, and a completeness test that fails on any unlisted labelled part; it also rewrites `FullLoopTest`. The build branch starts from `main` after #67, and its final diff is re-read before step 1. This plan was checked against #67 at ae97d4d.

## Approach

**Core decides, Game shows.**
- `Machine(Card fitted, bool fanWorks = true)` gains `FanWorks` and `HasPicture`. `HasPicture` is set to POST's result at power-on and cleared at power-off, before `Changed` is raised. `MachinePart` is unchanged: the fan isn't a part until M4.
- New `src/Core/PowerSigns.cs`: `PowerSigns.Of(Machine)` returns `CaseLedLit` (power on), `FanWhirrs` (power on and fan works) and `MonitorLight` (`Green` when `HasPicture`, else `Amber`). The `MonitorLight` enum has no dark value, so the light can't be dark.
- **Reading of "working card" (Kieron, 15 Dec 2026): the light follows the picture.** A working card that is seated but not screwed fails POST today (blank screen, video beep), so the light is amber. Undoing the screw while the machine runs leaves the picture, so it stays green. This agrees with the intent ("amber when it has no picture") and AC17.

**Lights (`src/Game/PowerLights.cs`, new node made by `Bench`).** It listens to `Machine.Changed` and applies `PowerSigns` to three lamps. Each lamp gets its own unshaded `StandardMaterial3D` as `MaterialOverride`, and only its colour changes. No new shader variant appears at power-on, so there's no hitch, and the hover tint (`MaterialOverlay`) still works on top. The colours are exact palette entries, so palette mode keeps them: green `#26ed26`, amber `#ed8a26`, dark `#274927`. The hard disk LED is always dark.

**Models (`tools/make_models_blend.py`, existing colour ramps only).**
- `leds` is replaced by `power_led` ("Power LED") and `hard_disk_led` ("Hard disk LED"), two child meshes of the case. Each grows from 8×5 mm to 14×10 mm, with a clear gap, in the free space between the vents and the key lock. That is about 10×6 px at the start view, against about 6×3 px now.
- The monitor's lamp leaves the body mesh and becomes the child mesh `monitor_light` ("Monitor light"), about 16×10 mm before `MONITOR_SCALE`, so about 9×5 px at the start view. It is already in clear view there, above the case.
- These sizes are proposals. The frame tests decide; the builder may enlarge them within the free space and records the final size in the PR.
- The new parts fall under `ThingKind.Dressing`, so the hand names them and the screwdriver ignores them, with no code change.

**Fan sound.**
- `tools/make_fan.py` (new, standard library only, like `make_beep.py`) writes `assets/sounds/fan.wav`: a low hum plus soft noise, about 2 s. Every component is a whole number of cycles of the loop with a fixed seed, so the loop joins exactly. It is our own sound. Its RMS is about 24 dB below the beep's.
- It is imported as uncompressed PCM with forward looping.
- `SoundPlayer` gets a second player, `Fan`, and `SetFan(bool)`, so a beep or click never cuts the whirr off. The whirr is ambience, not a cue: it has no sound id, caption or `[sound]` log line. The README and the `SoundLog` and `SoundPlayer` comments say so.
- Pausing: Godot pauses a pausable node's audio with the tree, and `SoundPlayer` is pausable. AC8's test proves it. If it doesn't hold, `SoundPlayer` sets `StreamPaused` itself.

**The audio check (`make audio`).**
- New `src/Core/Loudness.cs`: RMS and the decibel ratio of two levels, with the zero case handled.
- `ToneCheck.Verify` also takes the whirr file. It looks for tones above the whirr's own peak plus a named headroom, and measures the click file at the same level. It then checks three things:
  - nothing between the sounds is louder than the whirr;
  - the whirr really is heard there, within a named tolerance of the file's RMS, so a run with no whirr fails;
  - the beep's RMS exceeds the whirr's by at least `BeepOverWhirrDecibels` (18 dB).
- New `src/Core/WhirrCheck.cs`: a recording of several loops is one unbroken sound (`ToneEnvelope.Measure` finds one run), lasts at least that many loops, and the RMS of every window stays within `SteadyToleranceDecibels`.
- `AudioDriver` starts the whirr before the lead and keeps it playing through the sequence. A new `--whirr` argument plays only the whirr for several loops. `--silent` plays nothing, and must now fail both checks.
- `.github/workflows/audio.yml` already runs `make audio`, so **no workflow changes**.

**Build or adopt:** nothing new is adopted. Looping, mixing and pausing are Godot's own. The loudness maths is a few lines. ffmpeg's `ebur128` would measure perceived loudness, but it adds a CI package, and plain RMS is the stricter test here because the whirr is mostly low frequencies, which sound quieter than their RMS.

## Steps

1. **Core state and signs (R1, R2).** `Machine.cs`, `PowerSigns.cs`; `MachineTests`, `PowerSignsTests`.
2. **Models (R3, R4, R6, R9).**
   - `tools/make_models_blend.py`; regenerate `models.blend` and export through `heavy`. Only `case_at_desktop.glb` and `monitor.glb` may change. Run `heavy make models-check`.
   - `docs/model-data.md`; `AssetsTest`, `ModelsTest`, `HoverTest` and `DressingParts` (the new names).
3. **The lights in play (R3, R4, R6, R7, R10).** `PowerLights.cs`, `Bench.cs`; new `PowerLightsTest` and `Frames/PowerLightsFramesTest`.
4. **The whirr and the audio check (R5, R8, R9).**
   - `tools/make_fan.py`, `assets/sounds/fan.wav` and its import file, `assets/sounds/README.md`, `assets/LICENSE.md` (adding `fan.wav`, and `beep_tone.wav`, which is missing from its list).
   - `SoundPlayer.cs` and `PowerLights.cs`, which passes `FanWhirrs` on; new `FanSoundTest`.
   - `Loudness.cs`, `ToneCheck.cs`, `WhirrCheck.cs`, `tools/tone_check/Program.cs`, `AudioDriver.cs`, `tools/tests/audio_test.sh`; `LoudnessTests`, `ToneCheckTests`, `WhirrCheckTests`.
5. **The whole loop and close (R11).** `FullLoopTest` checks the three signs along the way; the README (how to play, sound and captions, what's there now); the roadmap row and `make sync-changes CHANGE=0012-power-state-visible STATUS=done FIX=1`.

Each step builds green and is its own commit or commits. Numbers follow `docs/review-rules.md`: named, with a reason, and shared test values in `tests/Game/Support`.

**Test runs:** before each heavy run or push, the builder tells Kieron which suites would run and why, and waits for his OK (CLAUDE.md, *Running tests*). During the build only the suites each step touches are run.

## Verification

- **Definition of done:** Any code, UI, Command or CLI
  - **Any code:** every Core rule has an xUnit test that fails without it; `make coverage` stays above 90% lines and 80% branches; `make lint` exits 0.
  - **UI:** driven by injected mouse and Esc events, reading the lamp's material, the hover label and the drawn pixels. Size and contrast are measured in the frame.
  - **Command or CLI:** `make audio` runs `tone_check` as a user would, in both modes, with a passing run and a silent run that must fail with a non-zero exit.

Core suites: `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~<Suite>`. In-engine suites: `heavy make test-game FILTER=FullyQualifiedName~<Suite>`. Frame suites: `heavy make frames`. All must pass.

| AC | Check |
|---|---|
| AC1 (R1) | `MachineTests`: a new machine's fan works; one made with `fanWorks: false` reports it; the shop's machine has a working fan |
| AC2 (R2) | `PowerSignsTests`: every row of the spec's table (off with each card state; on with a dead card, no card, a fitted working card) gives all three signs. Also: seated but not screwed is amber; unscrewed while running stays green; power off returns it to amber |
| AC3 (R2) | `PowerSignsTests`: with a dead fan, no whirr in any power and card state, and the light is amber or green in every one |
| AC4 (R3) | `PowerLightsTest`: the lit colour is green (its green channel leads) and hover with the hand reads "Power LED" |
| AC5 (R3) | `PowerLightsTest`: clicks on the switch light the LED's material, then darken it |
| AC6 (R3) | `PowerLightsFramesTest`, start view at 640×480, cover on and then off: the LED's pixels differ between on and off, lit against dark is at least 3:1 contrast, and the lit area is at least the minimum size |
| AC7 (R4) | `PowerLightsTest`: the hard disk LED is dark when off and when on with a dead, absent and working card; hover reads "Hard disk LED" |
| AC8 (R5) | `FanSoundTest`: `Fan.Playing` is false at first, true after power-on, false after power-off; with the power on, Esc stops it and a second Esc starts it again. A power-on beep and a click leave it playing |
| AC9 (R5) | `FanSoundTest`: calling `SetFan(true)` on its own shows no caption and adds no log entry; a power-on logs only the beep |
| AC10 (R6) | `PowerLightsTest`: hover with the hand reads "Monitor light" |
| AC11 (R6) | `PowerLightsTest`: amber when off, amber when on with the dead card, green after the card is swapped and the power is on, amber again when off |
| AC12 (R7) | `PowerLightsTest`: with the Master bus muted, the LED still changes on power-on and power-off |
| AC13 (R8) | `heavy make audio` exits 0 with the whirr playing; `ToneCheckTests`: a recording without the whirr, one with something louder between the sounds, and one with a missing tone each fail |
| AC14 (R8) | `make audio` checks `BeepOverWhirrDecibels` on the recording; `ToneCheckTests`: a whirr that is too loud fails |
| AC14b (R5) | `make audio`, the `--whirr` run over several loops; `WhirrCheckTests`: a gap at the seam, a loudness step and too short a recording each fail |
| AC15 (R9) | `AssetsTest`: `power_led`, `hard_disk_led` and `monitor_light` are separate meshes; `PowerLightsTest`: the three materials are different objects; `PowerLightsFramesTest`: each is at least the minimum pixels wide and high |
| AC16 (R9) | `AssetsTest`: `assets/sounds/README.md` has a `fan.wav` section naming its maker, that it isn't sourced, and its licence; `make validate` exits 0 |
| AC17 (R10) | `PowerLightsTest`: in every state, screen text is present exactly when the light is green, including the seated, unscrewed card; `PowerLightsFramesTest`: the screen has more than one colour when green and one when amber |
| AC18 (R11) | `FullLoopTest` (mouse only) and the existing suites pass, changed only for the new names; `heavy make check` before the PR, if Kieron agrees, otherwise CI's required checks |

**Flakiness:** `heavy make audio-repeat RUNS=20` once, because the audio check has been flaky before (0010) and its thresholds change here.

## Risks

- **#67 is open and may still change.** The build waits for it, and merges `origin/main` before each push.
- **The whirr could make the audio check flaky.** The thresholds come from the whirr file itself, and the 20-run check must pass.
- **Frame suites:** the bigger LEDs may move other frame checks (`LabelTest`, `ColourModesTest`, `TexturesTest`). Any fix keeps what the check measures.
- **After hand-back the machine stays on the bench**, so if it is on, it goes on whirring with its LED lit. That follows the spec; switching it off stops it.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the current architecture for this change. The spec asks for in-engine tests, and the cases share scene loads where they can. Test speed stays its own change. Kieron, 15 Dec 2026.
- No other ADR trigger is met: no new Godot type in Core, the rules are in Core, and there is no new framework, service or datastore.

## Descopes

- Descope: the new and changed `src/Game` code (`PowerLights`, and the edits to `SoundPlayer` and `Bench`) has no line coverage because it is wiring, every behaviour is tested in engine, and the decisions are in Core. Approved: Kieron, 2026-12-15.
- Descope: `make models-check` runs on the laptop only, with its result recorded in the PR, because the CI runners have no Blender; CI tests the committed `.glb` files' nodes, labels and meshes. Approved: Kieron, 2026-12-15.
- Human check: listen to the whirr in the running game, with the beep and paused with Esc, and judge that it sounds like a quiet PC fan and isn't annoying, because a test can't judge how a sound feels. Approved: Kieron, 2026-12-15.
- Human check: look at the power LED and the monitor light at the start view in the running game, cover on and off, and confirm on and off can be told apart at a glance, because "at a glance" is a judgement; the tests measure only size, colour and contrast. Approved: Kieron, 2026-12-15.
