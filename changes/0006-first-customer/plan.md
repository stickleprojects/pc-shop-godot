# Plan: The first customer: a thin shop loop from job to payment

Spec: ./spec.md (checked against 3f9d2be, which adds R16, R17 and AC20–AC22)

## Context

M1 left a bench with a case whose cover comes off, but no game. 0006 (M2) adds the first playable loop: one ticket, one 386 AT with a dead ISA VGA card, a monitor, beeps, a stock panel, a bin, and money (start £50, card £45, pay £120, so 50 → 5 → 125). Kieron's decisions are recorded in the spec (PR #26). The planning answers of 14 Dec 2026:
- a loose card rests on the bench;
- hand-back needs a real boot;
- every sound is logged whenever it would have played, so tests trust the log even with no audio device, and the log replaces any audio capture;
- a separate real-audio test checks the sound system itself through a virtual sound card (a PulseAudio null sink), in CI and on the laptop. It is for explicit audio tests only. Gameplay sounds, such as the POST beeps, are tested through the log (Kieron, 14 Dec);
- each sound carries a free-text caption, such as "Beep" or "♪ weird music ♪", shown behind an option.

0005 (coding standards) is being built alongside. This plan follows its rules from the start:
- the PCS0001–PCS0005 analyzer rules;
- logic in `src/Core`, with `src/Game` as wiring only;
- `Wait.Until`, and `tests/Game/Support/Nodes`;
- shared test constants, and guarded division;
- `docs/review-rules.md`.

## Approach

**Core (`src/Core`, new files, xUnit, Godot value types only):**
- `ShopData`: the strict parser for `data/first_job.json` (System.Text.Json, part of the BCL).
  - It holds the customer, the machine name and year, the complaint, the pay, the start money, the stock (part id, name, price), the beep tone lengths and patterns, and the POST screen (lines, memory count and timing).
  - Every value is checked, and unknown or missing keys are errors. Each error names its key, as `ModelData` does.
  - This parser is the format's schema, and `docs/shop-data.md` lists the keys.
- `Card` (kind, plus working or dead), `IsaSlot` (`Empty → Seated → Fitted`, with the bracket screw's in/out state) and `Machine`:
  - `Machine` holds the power, the slot, `Post()` (returns a `PostResult` with `Boots` and a `BeepCode`) and `BootedSinceChange`.
  - Any change to the slot or its screw clears `BootedSinceChange`. A power-on that passes POST sets it.
  - With no VGA card, or with a dead one, POST fails with the video code.
- `FaultSet`: exactly one fault, the dead VGA card (AC19).
- `Wallet` (money), `Stock` (`TryTake` refuses when there isn't enough money), `Hand` (the one loose-card rest spot), and `Job` (`Offered → Accepted → Closed`; `TryHandBack` needs `Machine.BootedSinceChange`, then pays the job).
- `Refusal`: an enum with its reason text, returned by every guard:
  - not enough money;
  - the power must be off;
  - the cover must be off;
  - the machine doesn't boot;
  - put the other card down first;
  - the bracket screw is still in.

  No guard throws or fails silently.
- `PostScreen.LinesAt(seconds)`: the memory count rising, then the lines, then `C:\>`, all from the data.
- `BeepCode.Render(toneSamples, pattern, rate)`: one PCM16 buffer per code, with long and short tones and gaps of the data's lengths.
- `ToneEnvelope.Measure(samples, rate)`: finds the on and off runs in a PCM buffer, so a test can check the buffer handed to the player has the right tone lengths.
- `Captions` and `SoundLog`:
  - every sound the game plays goes through one `SoundCue`: an id, and a caption that is free text from the data, such as "Beep", "Beep: 1 long, 2 short", "Click" or "♪ weird music ♪". The caption strip shows it as written, like a closed caption;
  - `SoundLog` records each cue with its time;
  - `Captions` decides whether a cue's caption shows, from the option.

**Data:**
- `data/first_job.json` holds the values above, and the POST text is our own fictional BIOS.
- The Game layer reads the file path from the project setting `pc_shop/shop/data_path` (default `res://data/first_job.json`) with `FileAccess`, and passes the text to `ShopData.Parse`.
- In-engine tests set that setting to a fixture before loading, which is how AC16 changes the values.

**Sounds and captions** (R16, R17; Kieron, 14 Dec, added to the spec in PR #30):
- The option is `pc_shop/accessibility/captions`, a toggle in the pause menu, **on by default**, so R5 and AC6 hold as written.
- A `SoundPlayer` node plays every cue (beeps, and the existing cover click is moved onto it). Whenever a cue would play, it first writes `[sound] <id>: <caption>` to the Godot log and records the cue in `SoundLog`, then hands the stream to the player. It does this whatever the audio state: no device (headless, the Dummy driver), a muted bus or zero volume. Every cue id lives in one Core `SoundIds` class, so a test can walk them all. It also shows the caption in the HUD's caption strip when the option is on.
- The caption of each cue is data: `sounds.<id>.caption` in `data/first_job.json` (R12), so the click, the beeps and any later sound can say anything.
- Tests trust the log (Kieron, 14 Dec): `SoundLogTest` proves the log line and the `SoundLog` entry appear with the Master bus muted and under headless Godot's Dummy driver, and that nothing is logged when no cue was asked for.
- Tests read `SoundLog` (and the log line) instead of guessing from nodes.

**Real audio output** (AC22: `make audio`, also a CI job; Kieron, 14 Dec):
- `tools/tests/audio_test.sh` starts PulseAudio with a null sink (a virtual sound card with no speakers) and records its monitor with `parec` to a WAV in `reports/audio/`. On the laptop it uses PipeWire's PulseAudio layer, on a null sink of its own, so nothing is heard.
- **Scope:** this is an explicit test of the audio path (`SoundPlayer` → `AudioStreamWAV` → the real driver → the output), not a way of testing gameplay. No gameplay test depends on it. The POST beeps and every other gameplay sound are tested through `SoundLog` and the buffer checks.
- Meanwhile Godot runs under `xvfb-run` with `--audio-driver PulseAudio` (not headless). It runs `tests/Game/Support/audio_driver.tscn`, a driver scene like `quit_driver.tscn`. It asks `SoundPlayer` directly for a fixed test sequence: a known tone pattern rendered by `BeepCode.Render` from a fixture, plus the click. Then it quits. There is no bench, job or power-on.
- `tools/tone_check` (a small console project on `PcShop.Core`'s `ToneEnvelope`) reads the WAV and exits non-zero unless it finds the fixture's tones, with their lengths, within a tolerance of one mix buffer. It also checks that the driver's `[sound]` log lines match what was heard, which proves the log tells the truth when a device is present.
- `audio_test.sh` itself fails the run, never skips, when PulseAudio or `parec` is missing. `pulseaudio` and `pulseaudio-utils` join the CI packages (`tools/ci_packages.sh`).
- It is heavy: run it through `heavy`.

**Assets** (`tools/make_models_blend.py`, then `tools/export_gltf.py`, committed `.glb` files):
- **Inside the case:** a plain motherboard plate with one ISA slot, and the named point `slot.isa.1` on `case_at_desktop`.
- **The card:** a `vga_card` model (label "VGA card"). Its bracket fills one slot-cover opening at the back, with the video connector, so it can be seen with the cover on. Its bracket screw point `screw.bracket` lies inside, under the cover's lip.
- **The 386 AT dressing:** a `badge_386` node on the case front, with a pixel texture of our own. The data's machine name matches it.
- **The power switch:** the existing `power_switch` becomes a big red rocker. It is still a labelled part.
- **The monitor:** a `monitor` model with a `screen` mesh, at the bench's named point `place.monitor`, on the left of the case and clear of the cover's background place on the right.
- **The bench:** the named point `place.loose_card` for the rest spot.
- **The beep tone:** `assets/sounds/beep_tone.wav`, one loop-aligned square-ish tone made by the new `tools/make_beep.py` (standard library only, like `make_click.py`). It is recorded in `assets/sounds/README.md` as generated by the project.
- `docs/model-data.md` gains the new points and nodes.

**Game (`src/Game`, wiring only, new nodes where possible):**
- `TicketPanel`, `MoneyView`, `StockPanel`, `BinPanel`, a `MessageLine` that shows the last refusal for a few seconds, and a `CaptionStrip`, all in `hud.tscn`.
- Before Accept, the turntable and the monitor are hidden and left out of picking. Accept shows them (no counter scene).
- `PowerSwitch`: a left click with the select tool (no tool chosen in the tool bar, `Tool.None`) on `power_switch` toggles `Machine` power. On power-on it plays the result's cue and starts the monitor.
- `MonitorView`: a `SubViewport` holding a label in the game's font. Its `ViewportTexture` goes on the `screen` mesh, and it shows `PostScreen.LinesAt(t)` (blank when POST fails or the power is off).
- `CardView`, for both cards:
  - **Lifting:** a left-drag up past `CardLift.Threshold` px on a seated card with the screw out lifts it. The card then follows the pointer on the plane at the slot's height.
  - **Dropping:** a release over the slot's screen area seats it, a release over the bin panel bins it, and anywhere else it goes to `place.loose_card`.
  - **Guards:** every action goes through Core first. A refusal goes to `MessageLine`, and the card stays where it is.
  - **The bought card:** "Take" on the stock panel puts the working card at `place.loose_card`, through `Hand`.
- **The bracket screw** reuses `ScrewState` and `ScrewView`, kept out of the cover's screw list. The `Tray` gains one place (capacity = case screws + bracket screws).
- `Screwdriver` gets one hook: a press on the card's bracket asks Core's reach guard, and with the cover on it shows "cover must be off". This is the only edit to an existing behaviour file besides `Bench.cs` (wiring), `hud.tscn`, `main.tscn`, `PauseMenu` (the captions toggle) and `CoverView` (the click through `SoundPlayer`).
- **Hand back:** a ticket button, through `Job.TryHandBack`.

**M1 suites:**
- The game now starts at the ticket.
- `tests/Game/Support/accepted_bench.tscn` inherits `main.tscn` with `Bench.AcceptOnReady = true`.
- `BenchHelpers.MainScene` points there, a one-line change, so the M1 suites run unchanged.

**Build or adopt:**
- **JSON:** System.Text.Json (BCL), not a Godot `Resource`, because a `Resource` would put the parsing in the Godot layer.
- **Audio:** Godot's `AudioStreamWAV`, not a synth library: one tone buffer is all the change needs.
- **Card drag:** follows `CoverView`'s pattern. Nothing new is adopted.

## Steps

`/sdlc-build` turns these into about 6 milestones, one PR each, after 0005's milestones 1–2 (the analyzer, the review rules and `tests/Game/Support`) have merged.

1. **Core model and data.**
   - `src/Core`: `ShopData`, `Card`, `IsaSlot`, `Machine`, `PostResult`, `BeepCode`, `FaultSet`, `Wallet`, `Stock`, `Hand`, `Job`, `Refusal`, `PostScreen`, `ToneEnvelope`, `SoundCue`, `SoundLog`, `Captions`, `CardLift`.
   - `data/first_job.json` and `docs/shop-data.md`.
   - `tests/Core/*Tests.cs`, with valid and invalid fixtures in `tests/Core/Fixtures/shop/`.
2. **Assets.**
   - `tools/make_models_blend.py` (slot, card, screw point, badge, rocker, monitor, bench points).
   - The re-exported `.glb` files, `tools/make_beep.py`, `assets/sounds/beep_tone.wav` and its README entry, and `docs/model-data.md`.
   - `tests/Game/AssetsTest.cs` (the files, the nodes and the licence records).
   - The Blender run goes through `heavy` on the laptop.
3. **Job and HUD.**
   - The ticket, money, stock, bin, message and caption controls in `hud.tscn`, with new scripts.
   - The Accept flow in `Bench.cs`, `accepted_bench.tscn`, and the `BenchHelpers.MainScene` switch.
   - Suites: `TicketTest`, `StockTest`, `SceneDressingTest`, and `PanelsFramesTest` (glyph height and contrast).
4. **Power, monitor and sound.**
   - `PowerSwitch`, `MonitorView`, `SoundPlayer`, the captions option in the pause menu, and the cover click moved onto `SoundPlayer`.
   - Suites: `PowerTest`, `BeepTest` (cues, log, captions with the option on and off, and the tone lengths of the buffer handed to the player, measured by `ToneEnvelope`), `SoundLogTest` (logged with no audio output), and `MonitorFramesTest`.
   - `make audio`: `tools/tests/audio_test.sh`, `tests/Game/Support/audio_driver.tscn`, `tools/tone_check/`, and the CI packages and job (`tools/ci_packages.sh`, `.github/workflows`). `make check` runs it.
5. **The card.**
   - `CardView`, the bracket screw (`ScrewView`/`ScrewState`, tray capacity) and the `Screwdriver` reach hook.
   - Suites: `CardRemovalTest`, `CardFitTest` and `GuardsTest`.
6. **Hand back and the whole loop.**
   - The ticket's hand-back.
   - Suites: `HandBackTest`, `DataFixtureTest` (AC16), and `FullLoopTest` (AC17, injected mouse events only).
   - Scope greps in `tools/tests/scope_test.sh` (run by `make test-tools`).
   - `heavy make check` and `heavy make frames`.

## Verification

- **Definition of done:** Any code, UI, Data or schema, Command or CLI
  - **Command or CLI:** `make audio` and `tone_check` are run as a developer and CI run them. The checks look at the exit code and the tones reported, both for a passing run and for the self-test's silent run, which must fail.
  - **Any code:** every rule has xUnit tests that fail without it. Core coverage stays at or above its current line and branch figures (and above `make coverage`'s 90/80). `make lint` (the format check and the 0005 analyzer) exits 0. Game nodes are tested in engine (the 0001 descope, confirmed below).
  - **UI:** every player-facing behaviour is driven through injected mouse events or button clicks, and checked by reading the labels, the money readout, the message line, the captions and the monitor. `PanelsFramesTest` checks that the panel text is at least 8 px tall with a contrast ratio of at least 4.5:1 at 640×480.
  - **Data or schema:** `ShopData.Parse` is the schema. Valid and invalid fixtures each give a named error. There is no migration, because there is no older format.

| AC | Check | Expected |
|---|---|---|
| AC1 | `make test-game FILTER=TicketTest` (the panel shows the name, "386 AT", 1989, the complaint and the pay from the data; the turntable is hidden and not pickable before Accept); `scope_test.sh` (no counter or walk-in scene in `scenes/`) | pass |
| AC2 | `TicketTest`: clicks Accept, then the case is visible and pickable and the ticket reads accepted | pass |
| AC3 | `SceneDressingTest`: the card is at `slot.isa.1` with its bracket screw in, `badge_386` is present and matches the data's name, the monitor is at `place.monitor` beside the case, and the screen is blank | pass |
| AC4 | `dotnet test tests/Core --filter "MachineTests\|PostTests"`: dead → video code; working → one short; no card → fail; 10 power cycles; swaps dead→working→dead→working; `GodotAllowlistTests`; `make coverage` | pass; exit 0 |
| AC5 | `PowerTest`: a click with the select tool (`Tool.None`) on `power_switch` (injected events), cover on, then cover off → on; a second click → off | pass |
| AC6 | `BeepTest` (dead card): monitor blank; the `SoundLog` cue is the video code with the data's lengths; the caption is shown in the same frame as the cue; the buffer handed to the player, measured by `ToneEnvelope`, holds 1 long and 2 short tones of the data's lengths; the log line is present; with captions off, no caption shows but the cue is logged | pass |
| AC7 | `CardRemovalTest`: the screwdriver hold on the bracket screw puts it in the tray (+1); a drag up lifts the card and leaves the slot empty; a drop on the bin panel removes it; a drag with the screw in leaves the card seated | pass |
| AC8 | `StockTest`: the price comes from the data; Take lowers the readout by exactly the price and puts the card at the rest spot. `StockTests`/`WalletTests` (xUnit): the deduction, and a refusal with the money unchanged | pass |
| AC9 | `CardFitTest`: a drag onto the slot → seated, not fitted; the screwdriver hold → fitted and the tray −1; seated but unscrewed → POST fails | pass |
| AC10 | `BeepTest`/`PowerTest` (working card): the monitor text shows the memory count, then `C:\>`, in order; one short beep (log, caption, and the buffer's tone length). `heavy make frames FILTER=MonitorFramesTest`: the screen region has more than one colour and the glyphs are at least 8 px tall | pass |
| AC11 | `HandBackTest`: the money reads 50 → 5 (buy) → 125 (hand back); the ticket closes and the hand-back button is gone or disabled. `JobTests` (xUnit): the same arithmetic | pass |
| AC12 | `GuardsTest`: hand back with the dead card fitted, and with the power off and the working card unscrewed → refused, money and ticket unchanged, the message says it doesn't boot. `JobTests`: a working card fitted but not powered on since → refused | pass |
| AC13 | `GuardsTest`: pull with the power on (screw out, cover off) → still seated, "power must be off" | pass |
| AC14 | `GuardsTest`: fit with the power on → not seated, "power must be off" | pass |
| AC15 | `GuardsTest`: cover on, the screwdriver on the card's bracket, and a drag on the bracket → nothing changes, "cover must be off" | pass |
| AC15a | `GuardsTest` with the fixture `tests/Game/Fixtures/poor_shop.json` (money £40): Take refused, money unchanged, "not enough money" | pass |
| AC16 | `DataFixtureTest` with `tests/Game/Fixtures/alt_shop.json`: different money, pay, price, beep patterns and POST text, all followed on screen and in `SoundLog`; `scope_test.sh` greps `src/**/*.cs` for 50, 120, 45, `C:\\>` and the beep pattern strings; `make lint` | pass; no match; exit 0 |
| AC17 | `FullLoopTest`: injected mouse events only, from accept to hand back; ticket closed, money 125; no `InputEventKey` in the file (grep in `scope_test.sh`) | pass |
| AC18 | `AssetsTest`: `monitor.glb`, `vga_card.glb` and `beep_tone.wav` exist; the named nodes are present; the README records beep_tone as generated; no BIOS vendor name (a list in the test) in the data's POST text. The laptop Blender run is recorded in the build PR (descope below) | pass |
| AC19 | `scope_test.sh`: no `deadline\|reputation\|damage\|order\|diagnos` identifiers in `src/`; `FaultSetTests`: exactly one fault; `MachineTests`: the parts are exactly case, ISA slot, VGA card, power switch and monitor; `StockTest`: one item; `TicketTest`: one job | pass |
| AC20, AC21 (R16, R17) | `BeepTest` and `CoverTest`: the click is logged and captioned too; the pause-menu toggle switches captions; `SoundLogTest` (in engine), under headless Godot's Dummy driver: with the Master bus muted, with the Master bus volume at zero, and with the player's volume at zero, each cue still writes its `[sound]` log line and `SoundLog` entry; `CaptionsCoverageTest`: every sound id in the data, and every `SoundCue` id the code defines (one `SoundIds` class in Core), has a non-empty caption; `DataFixtureTest`: a fixture caption such as "♪ weird music ♪" is shown and logged exactly as written; `SoundLogTests` and `CaptionsTests` (xUnit) | pass |
| AC22 (R17; explicit audio test, not gameplay) | `heavy make audio` locally, and the CI audio job: the null sink's recording holds the fixture's test tones and the click, with their lengths, matching the `[sound]` log lines; with the driver scene changed to play nothing, `tone_check` exits non-zero (a self-test in `audio_test.sh`) | exit 0; the self-test fails as it should |
| All | `heavy make check` | exit 0 |

## Risks

- **Waits on 0005:** building starts only after 0005's milestones 1–2 (the analyzer, the review rules and `tests/Game/Support`) merge. Later 0005 milestones touch `Screwdriver.cs`, `CoverView.cs`, `Bench.cs` and the `tests/Game` suites. 0006 keeps its code in new files, and each milestone merges from main first. The small hooks in `Screwdriver`, `CoverView` and `Bench` go in after 0005's step 3 has moved their logic.
- **Trusting the log:** the tests check the log and the buffer, not sound coming out of a speaker. `SoundLog` is written before playback is handed over, so a broken audio device can't hide a cue, but it can't show that a speaker made a sound either. `make audio` covers the real output path through a virtual sound card. Only the speaker itself is left to the human check below.
- **PulseAudio in CI:** the runner has to start a user PulseAudio daemon (`pulseaudio -D --exit-idle-time=-1`, then `pactl load-module module-null-sink`). If that can't work on the runner, the build stops for a plan amendment. It doesn't drop the test.
- **The frame suites change:** the accepted bench now shows the monitor and the ticket panel, so frame expectations in `tests/Game/Frames` may move. References are made in CI's software renderer (CLAUDE.md).
- **Picking new meshes:** `PartPicker` caches faces during priming. The card, the monitor and the shown turntable must be primed and cached too. `PrimeTest` covers it.
- **Exports:** `data/*.json` isn't a Godot resource, so a future export preset must include it. There is no export preset yet, so nothing is broken now. Noted for the first release change.
- **A test-only switch in shipped code:** `Bench.AcceptOnReady` (false in `main.tscn`) exists so the M1 suites start at an accepted bench.
- Architecture decision needed: none. No ADR 0001 trigger is met (Core uses only allowlisted value types, and the rules live in Core), and no framework, service or datastore is added. System.Text.Json is part of the BCL (no ADR).

## Descopes

- Descope: the data format's schema is the strict `ShopData` parser and `docs/shop-data.md`, not a separate JSON Schema file, and there's no migration test, because no older format exists. Approved: Kieron Wray, 2026-12-14.
- Descope: `tools/make_models_blend.py` and `tools/export_gltf.py` are run by the builder on the laptop (through `heavy`), not in CI, because the runners have no Blender. CI checks the committed `.glb` files and their named nodes. Approved: Kieron Wray, 2026-12-14.
- Descope: the new `src/Game` nodes have no line coverage (0001's approved descope, unchanged), because they are wiring and every behaviour is tested in engine. Approved: Kieron Wray, 2026-12-14.
- Human check: a first-time player plays the loop from the ticket to being paid in under 5 minutes, with no help, timed by Kieron, because only a person new to the game can show it. Approved: Kieron Wray, 2026-12-14.
- Human check: during the playtest, Kieron hears the beeps through the laptop's speakers, because `make audio` stops at a virtual sound card and can't show that a speaker made a sound. Approved: Kieron Wray, 2026-12-14.
- Human check: Kieron reviews the customer's name, the BIOS text, the beep patterns, the card, the badge and the monitor for originality and the absence of vendor branding, because originality can't be tested by a machine. Approved: Kieron Wray, 2026-12-14.
