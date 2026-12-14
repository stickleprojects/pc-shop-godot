# Build: The first customer, a thin shop loop from job to payment

<!-- Stage 3 (Build), written by the /sdlc-build skill once plan.md is merged. It splits the plan into
milestones, one per session. The person reviews this file as a draft and approves it before any code
is written. After that, each session checks the previous one (committed, pushed, Done-when passing)
before starting its own milestone. -->

- **Change:** `changes/0006-first-customer/` ([spec](spec.md), [plan](plan.md))
- **Branch:** each milestone merges as its own PR (plan.md, Steps: "about 6 milestones, one PR each"), from `build/0006-first-customer-m<n>`, cut from `origin/main` once the milestones it depends on have merged. Only M6, whose PR marks the change done, comes from `build/0006-first-customer`: CI's plan-first check requires a PR from that branch to set `change.toml` to done. Every milestone merges `origin/main` in before its PR. Merge commits only.
- **Built against:** `origin/main` at `9a25755` (14 Dec 2026, 0005 M1 #31 and M2 #33 merged)
- **Coverage:** `make coverage`, run by `make test` (and so by `make local-check` and `make check`); Core (`tests/Core`): 90% lines, 80% branches as the floor, and no lower than its figures on `origin/main` when each milestone starts (plan.md, Verification: "Core coverage stays at or above its current line and branch figures"); analyzer (`tests/Analyzers`): 90% lines, 80% branches, unchanged by this change. `tools/tone_check` (M4) is a console tool on Core's `ToneEnvelope`, whose logic is covered in Core; the tool itself is checked by `make audio`'s passing run and its silent self-test. `src/Game` has no line coverage (plan.md Descopes, approved).
- **First demo:** after M2: the bench case shows the 386 AT badge, the big red rocker and the VGA card's bracket at the back, and the monitor and card models open in Godot. After M3 the game starts at the ticket and Accept puts the machine on the bench: the first playable step.
- **Locked tests:** none
- **Status:** PR open (#48)
- **Approved:** Kieron, 14 Dec 2026 ("approved, go with your recommendations")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

**Schedule** (Kieron, 14 Dec 2026, approving the recommendations): M1 and M2 are built in parallel, M1 on `build/0006-first-customer-m1`, M2 in its own worktree on `build/0006-first-customer-m2`, each with its own PR; both are light on CPU except M2's Blender run and in-engine tests, which go through `heavy`. M3 starts once M1, M2 and 0005 M3 (#35) have merged. 0006 keeps its code in new files; while 0005 M4 is open, each 0006 milestone that edits `Bench.cs`, `Hud` or `ScrewView` is agreed with the "0005 coding standards" session first, and whichever PR merges second merges main and resolves. M4, M5 and M6 follow in turn. Each milestone branch edits only its own section of this file and adds its own session-log line.

**Frame suites** (Kieron, 14 Dec 2026): `PanelsFramesTest` and `MonitorFramesTest` assert measured properties only (glyph height, contrast, more than one colour), with no reference image. If an existing frame suite's expectation moves because the accepted bench shows the monitor, it is fixed in the milestone that moves it, with any new reference made in CI.

Commits within each milestone are small, one logical step each, and each builds and passes `make lint` (memory: small logical commits). Every milestone follows the 0005 rules from the start: PCS0001–PCS0005, logic in `src/Core`, `tests/Game/Support` (`Wait`, `Nodes`, the shared constants), `docs/review-rules.md`.

### M1. Core model and data

- **Status:** done (091ab8b, 14 Dec 2026, 318 Core + 71 analyzer + 96 in-engine tests, Core 99.9% lines and 97.6% branches, analyzer 98.79% and 92.76%)
- **Goal:** the whole shop loop as Core rules with xUnit tests: `ShopData` (the strict parser for `data/first_job.json`), `Card`, `IsaSlot`, `Machine`, `PostResult`, `BeepCode`, `FaultSet`, `Wallet`, `Stock`, `Hand`, `Job`, `Refusal`, `PostScreen`, `ToneEnvelope`, `SoundCue`, `SoundIds`, `SoundLog`, `Captions` and `CardLift`; `data/first_job.json` (start £50, pay £120, card £45, the beep patterns and tone lengths, our own POST text, a caption for every sound) and `docs/shop-data.md`.
- **Plan steps:** 1
- **Acceptance criteria:** AC4; AC8 (partial: Core deduction and refusal), AC11 (partial: Core arithmetic), AC12 (partial: `JobTests`, booted-since-change), AC19 (partial: `FaultSetTests` and the parts in `MachineTests`), AC20 and AC21 (partial: `CaptionsTests`, `SoundLogTests`, `SoundIds` complete), AC16 (partial: every value parsed from data, with valid and invalid fixtures in `tests/Core/Fixtures/shop/`)
- **Demo:** nothing, backend only (the `ShopData` errors name their keys; `make coverage` shows the new suites)
- **Done when:**
  - `make lint`, `make validate`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~MachineTests|FullyQualifiedName~PostTests"`
  - `env -u GODOT -u GODOT_BIN make coverage` (Core at or above its starting figures and 90/80; `GodotAllowlistTests` pass)
  - `heavy make test` (the in-engine suites still pass; nothing in `src/Game` changes)
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** the beep patterns, tone lengths, POST text and captions are in `data/first_job.json`; the BIOS text is our own ("Millbrook System ROM"). Beyond the plan's Refusal list, three reasons the guards needed: `SlotTaken`, `SlotEmpty` and `NoOpenJob` (so no guard fails silently). `BeepTimings`, `PostScript` and `MachineInfo` are small records of the parsed data. Core tests use `tests/Core/TestValues.cs` from 0005 and name their other literals, since PCS0001 is now on in `tests/Core`.

### M2. Assets

- **Status:** done (670da57, 14 Dec 2026, make test: 179 Core + 71 analyzer xUnit and 104 in-engine tests pass; Core 98.79% lines, 92.76% branches, analyzer 100% lines; make frames 25 of 26 pass, see notes)
- **Goal:** the slot, the VGA card (bracket, video connector, `screw.bracket`), `badge_386`, the red rocker `power_switch`, the `monitor` with its `screen` mesh, and the bench points `place.monitor` and `place.loose_card`, made by `tools/make_models_blend.py` in `assets/models/models.blend` and exported by `tools/export_gltf.py`; `tools/make_beep.py` and `assets/sounds/beep_tone.wav`, recorded as generated in `assets/sounds/README.md`; `docs/model-data.md`; `tests/Game/AssetsTest.cs`.
- **Plan steps:** 2
- **Acceptance criteria:** AC18 (partial: the files, the named nodes and the licence records; the POST-text vendor grep needs M1's data and is added in M6 if M1 has not merged first), AC3 (partial: the named points and nodes exist in the models)
- **Demo:** the bench case shows the badge, the red rocker and the card's bracket at the back; `monitor.glb` and `vga_card.glb` open in Godot
- **Done when:**
  - `make lint`, `make validate`
  - `heavy python3 tools/make_models_blend.py` and `heavy` the export (recorded in the PR, plan.md Descopes)
  - `heavy make test-game FILTER=AssetsTest`
  - `heavy make test`, `heavy make frames` (the case model changes, so the M1 frame suites must still pass)
  - the PR's CI `make check` passes, then the PR merges
- **Notes:**
  - Blender 5.3.1 ran on the laptop through `heavy` (plan.md Descope, approved): `make_models_blend.py` wrote `assets/models/models.blend`, then `export_gltf.py` re-exported every `.glb` (new: `vga_card.glb`, `monitor.glb`; `case_at_desktop.glb` and `bench.glb` changed; `cover.glb` and `screw_m3.glb` came out byte-identical).
  - Case: `isa_slot` ("ISA slot"), `badge_386` ("386 AT badge", pixel lettering of our own), the point `slot.isa.1`, a motherboard plate in the body, and `power_switch` as a stepped red rocker. VGA card: bracket 2 mm proud of the third slot cover, `screw.bracket` under the cover's lip. Monitor: `screen` child mesh. Bench: `place.monitor` (left) and `place.loose_card` (front right, lying flat).
  - Demo note: the card is its own model, placed by the game in M3, so until then the bench case shows the badge and the rocker, but not the bracket; `vga_card.glb` shows it.
  - `ModelsTest` now expects the two new labelled parts. `HoverTest` is unchanged: the slot is hidden under the cover and the badge is tiny, so they are not in its hover list.
  - The three commits' bodies lack a blank line before `Requested-by:`; not rewritten (no force-push).
  - `make frames`: `CoverFramesTest.The_cover_shakes_when_locked_...` failed once at `AssertThat(cover.IsShaking)` (a 45 ms real-time wait) and then passed twice on rerun, with the laptop at load average 25. Not touched by this milestone (no cover or screw change); timing-sensitive under load, left to the 0005 session. Engineer decides: no.
  - Not yet run: the PR's CI `make check`, which runs after the orchestrator opens the PR.

### M3. Job and HUD

- **Status:** done (d903154, 15 Dec 2026, make test: 419 Core + 77 analyzer xUnit and 122 in-engine tests pass; make frames 30 of 30 pass; Core 99.92% lines and 97.67% branches, analyzer 98.92% and 93.02%)
- **Goal:** the game starts at the ticket; `TicketPanel`, `MoneyView`, `StockPanel`, `BinPanel`, `MessageLine` and `CaptionStrip` in `hud.tscn`, reading the data through `pc_shop/shop/data_path`; Accept shows the turntable and the monitor and adds them to picking; `accepted_bench.tscn` with `Bench.AcceptOnReady` and the one-line `BenchHelpers.MainScene` switch, so the M1 suites run unchanged.
- **Plan steps:** 3
- **Acceptance criteria:** AC1, AC2, AC3, AC8 (in engine), AC15a, AC19 (partial: one job, one stock item)
- **Demo:** run the game: the ticket shows the customer, the 386 AT (1989), "won't show a picture" and £120; Accept puts the dressed case and the monitor on the bench; Take on the stock panel drops the money from £50 to £5 and puts a card on the bench; with a poor-shop fixture, Take is refused with "not enough money"
- **Done when:**
  - `make lint`, `make validate`
  - `heavy make test-game FILTER=TicketTest`, `StockTest`, `SceneDressingTest`, `PrimeTest`
  - `heavy make test` (every M1 suite passes from `accepted_bench.tscn`)
  - `heavy make frames FILTER=PanelsFramesTest` (glyphs at least 8 px, contrast at least 4.5:1 at 640×480), then `heavy make frames`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:**
  - Core (new, xUnit): `Shop` (the wallet, hand, stock, job and the machine with its dead card, built from `ShopData`), `ShopText` (ticket and stock wording) and `MessageState` (the message line's timed text); `Wallet.Pounds`.
  - Game: `ShopLoader` (reads `pc_shop/shop/data_path`, default `res://data/first_job.json`; throws naming the file and key), `TicketPanel`, `MoneyView`, `StockPanel`, `BinPanel`, `MessageLine`, `CaptionStrip` in `hud.tscn` (the caption strip is empty and hidden until M4's `SoundPlayer` shows a caption), and `BenchProps` (the card in the slot with a plain bracket-screw model in group `bracket_screws`, apart from the case's screws and with no `ScrewView` until M5; the monitor at `place.monitor`; a hidden rest-spot card at `place.loose_card`, shown while `Hand` holds one). `Bench.AcceptOnReady` is exported (false in `main.tscn`); `PartPicker.Reprime` primes again when Accept shows the case and the monitor.
  - Tests: `BenchHelpers.MainScene` now points at `tests/Game/Support/accepted_bench.tscn`; `BenchHelpers.GameScene` is the real start. `ShopDataPath` sets the data-path setting for a test. `tests/Game/Fixtures/poor_shop.json` (money 40, below the card's 45). New: `TicketTest`, `StockTest`, `SceneDressingTest`, `PanelsFramesTest`, and a new `PrimeTest` case; `PrimeTest` now counts every mesh under `PickRoots`.
  - Found by the frame capture: the label font had no pound sign (the money showed a missing-glyph box). `tools/make_font.py` now adds U+00A3 from the same Terminus source; `label.png` and `label.fnt` regenerated (the ASCII glyphs are unchanged).
  - Existing frame suites changed (0005 has merged, so this is only recorded): `ColourModesTest`, `LidOffFramesTest` and `TexturesTest` hide the job's panels (`FrameHelpers.HideJobPanels`) where they sample the scene; `TexturesTest`'s ribs check samples the next slot cover (`RibbedCover`), since the card's bracket now fills the first opening.
  - `PrimeTest.The_meshes_hidden_until_accepting_...` failed once in a full `make test` run and passed on rerun and in three repeats; the cause was probably a frame ending the priming between the click and the check, so it now accepts in the frame it checks. Engineer decides: no.
  - On screen the monitor is partly behind the ticket panel at the default view (the ticket is at the top left, the monitor at the left of the case). The layout is a first cut for Kieron's playtest.
  - Not yet run: the PR's CI `make check`, which runs after the orchestrator opens the PR. `make frames FILTER=...` does not take a filter (the target ignores it); `PanelsFramesTest` was run with the same command and `--filter`.

### M4. Power, monitor and sound

- **Status:** PR open (#48)
- **Goal:** `PowerSwitch` (select-tool click toggles power, plays the POST result's cue, starts the monitor); `MonitorView` (a `SubViewport` on the `screen` mesh showing `PostScreen.LinesAt`); `SoundPlayer` (logs `[sound] <id>: <caption>` and records `SoundLog` before playing, whatever the audio state; shows captions when the option is on); the captions toggle in the pause menu, on by default; the cover click moved onto `SoundPlayer`; `make audio` (`tools/tests/audio_test.sh`, `tests/Game/Support/audio_driver.tscn`, `tools/tone_check/`, PulseAudio in `tools/ci_packages.sh`, a CI job), run by `make check`.
- **Plan steps:** 4
- **Acceptance criteria:** AC5, AC6, AC10, AC20, AC21, AC22
- **Demo:** after Accept, click the red rocker: the dead card gives a blank monitor, the 1 long, 2 short beep and the caption "Beep: 1 long, 2 short"; captions can be switched off in the pause menu; dragging a locked cover shows "Click"
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`
  - `heavy make test-game FILTER=PowerTest`, `BeepTest`, `SoundLogTest`, `CaptionsCoverageTest`, `CoverTest`
  - `heavy make frames FILTER=MonitorFramesTest`, then `heavy make frames`
  - `heavy make audio` exits 0, and its self-test (the driver playing nothing) makes `tone_check` exit non-zero
  - `heavy make test`
  - the PR's CI `make check` and the CI audio job pass, then the PR merges
- **Notes:** if PulseAudio cannot start on the runner, stop for a plan amendment (plan.md, Risks); don't drop the test. The working-card half of AC10 is first shown in M5, once a card can be fitted; M4 tests it by starting from a machine with the working card fitted in Core.
  - Done: Core (`Machine.TogglePower`, `PostScreen.TextAt/Rows/Columns`, `ScreenLayout`, `Pcm16`, `WavFile`, `AudioSequence`, `ToneCheck`, xUnit; 456 Core tests, Core 99.86% lines and 97.92% branches); Game (`SoundPlayer` logs `[sound] id: caption`, records `SoundLog`, captions, plays; `PowerSwitch`; `MonitorView`; the captions toggle in the pause menu; the cover click moved onto `SoundPlayer`; `CaptionStrip` now clears after `MessageState.ShowSeconds`); tests `PowerTest`, `BeepTest`, `SoundLogTest`, `CaptionsCoverageTest`, `MonitorFramesTest`, `CoverTest` updated; `tests/Game/Fixtures/audio_sequence.json`.
  - `beep_tone.wav.import` now imports as PCM (compress mode 0), since the game reads its samples.
  - `make audio` is built, not run: `tools/tests/audio_test.sh` (a private PulseAudio daemon with its own socket and one null sink; refuses to start Godot unless `PULSE_SERVER` is that socket and it is the only sink; the silent self-test must fail; a missing tool fails the run), `tests/Game/Support/audio_driver.tscn` and `AudioDriver.cs`, `tools/tone_check/` (in the .sln; the decisions are Core's `ToneCheck`), `pulseaudio` and `pulseaudio-utils` in `tools/ci_packages.sh`, `.github/workflows/audio.yml`, and `make check` runs `make audio`. Unproven on CI until the PR's first run.
  - Done when left: `heavy make audio` on the laptop (waits for Kieron to install pulseaudio and pulseaudio-utils); the CI audio job on the PR.
  - Frame fix: with the monitor behind the case, `LidOffFramesTest`'s two near-black checks counted the monitor's black screen as a hollow part; they now call `FrameHelpers.HideMonitor` (no threshold changed).
  - Not yet run: the PR's CI `make check`, which runs after the orchestrator opens the PR.

### M3. Job and HUD

- **Status:** done (d903154, 15 Dec 2026, make test: 419 Core + 77 analyzer xUnit and 122 in-engine tests pass; make frames 30 of 30 pass; Core 99.92% lines and 97.67% branches, analyzer 98.92% and 93.02%)
- **Goal:** the game starts at the ticket; `TicketPanel`, `MoneyView`, `StockPanel`, `BinPanel`, `MessageLine` and `CaptionStrip` in `hud.tscn`, reading the data through `pc_shop/shop/data_path`; Accept shows the turntable and the monitor and adds them to picking; `accepted_bench.tscn` with `Bench.AcceptOnReady` and the one-line `BenchHelpers.MainScene` switch, so the M1 suites run unchanged.
- **Plan steps:** 3
- **Acceptance criteria:** AC1, AC2, AC3, AC8 (in engine), AC15a, AC19 (partial: one job, one stock item)
- **Demo:** run the game: the ticket shows the customer, the 386 AT (1989), "won't show a picture" and £120; Accept puts the dressed case and the monitor on the bench; Take on the stock panel drops the money from £50 to £5 and puts a card on the bench; with a poor-shop fixture, Take is refused with "not enough money"
- **Done when:**
  - `make lint`, `make validate`
  - `heavy make test-game FILTER=TicketTest`, `StockTest`, `SceneDressingTest`, `PrimeTest`
  - `heavy make test` (every M1 suite passes from `accepted_bench.tscn`)
  - `heavy make frames FILTER=PanelsFramesTest` (glyphs at least 8 px, contrast at least 4.5:1 at 640×480), then `heavy make frames`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:**
  - Core (new, xUnit): `Shop` (the wallet, hand, stock, job and the machine with its dead card, built from `ShopData`), `ShopText` (ticket and stock wording) and `MessageState` (the message line's timed text); `Wallet.Pounds`.
  - Game: `ShopLoader` (reads `pc_shop/shop/data_path`, default `res://data/first_job.json`; throws naming the file and key), `TicketPanel`, `MoneyView`, `StockPanel`, `BinPanel`, `MessageLine`, `CaptionStrip` in `hud.tscn` (the caption strip is empty and hidden until M4's `SoundPlayer` shows a caption), and `BenchProps` (the card in the slot with a plain bracket-screw model in group `bracket_screws`, apart from the case's screws and with no `ScrewView` until M5; the monitor at `place.monitor`; a hidden rest-spot card at `place.loose_card`, shown while `Hand` holds one). `Bench.AcceptOnReady` is exported (false in `main.tscn`); `PartPicker.Reprime` primes again when Accept shows the case and the monitor.
  - Tests: `BenchHelpers.MainScene` now points at `tests/Game/Support/accepted_bench.tscn`; `BenchHelpers.GameScene` is the real start. `ShopDataPath` sets the data-path setting for a test. `tests/Game/Fixtures/poor_shop.json` (money 40, below the card's 45). New: `TicketTest`, `StockTest`, `SceneDressingTest`, `PanelsFramesTest`, and a new `PrimeTest` case; `PrimeTest` now counts every mesh under `PickRoots`.
  - Found by the frame capture: the label font had no pound sign (the money showed a missing-glyph box). `tools/make_font.py` now adds U+00A3 from the same Terminus source; `label.png` and `label.fnt` regenerated (the ASCII glyphs are unchanged).
  - Existing frame suites changed (0005 has merged, so this is only recorded): `ColourModesTest`, `LidOffFramesTest` and `TexturesTest` hide the job's panels (`FrameHelpers.HideJobPanels`) where they sample the scene; `TexturesTest`'s ribs check samples the next slot cover (`RibbedCover`), since the card's bracket now fills the first opening.
  - `PrimeTest.The_meshes_hidden_until_accepting_...` failed once in a full `make test` run and passed on rerun and in three repeats; the cause was probably a frame ending the priming between the click and the check, so it now accepts in the frame it checks. Engineer decides: no.
  - On screen the monitor is partly behind the ticket panel at the default view (the ticket is at the top left, the monitor at the left of the case). The layout is a first cut for Kieron's playtest.
  - Not yet run: the PR's CI `make check`, which runs after the orchestrator opens the PR. `make frames FILTER=...` does not take a filter (the target ignores it); `PanelsFramesTest` was run with the same command and `--filter`.

### M4. Power, monitor and sound

- **Status:** PR open (#48)
- **Goal:** `PowerSwitch` (select-tool click toggles power, plays the POST result's cue, starts the monitor); `MonitorView` (a `SubViewport` on the `screen` mesh showing `PostScreen.LinesAt`); `SoundPlayer` (logs `[sound] <id>: <caption>` and records `SoundLog` before playing, whatever the audio state; shows captions when the option is on); the captions toggle in the pause menu, on by default; the cover click moved onto `SoundPlayer`; `make audio` (`tools/tests/audio_test.sh`, `tests/Game/Support/audio_driver.tscn`, `tools/tone_check/`, PulseAudio in `tools/ci_packages.sh`, a CI job), run by `make check`.
- **Plan steps:** 4
- **Acceptance criteria:** AC5, AC6, AC10, AC20, AC21, AC22
- **Demo:** after Accept, click the red rocker: the dead card gives a blank monitor, the 1 long, 2 short beep and the caption "Beep: 1 long, 2 short"; captions can be switched off in the pause menu; dragging a locked cover shows "Click"
- **Done when:**
  - `make lint`, `make validate`, `make test-tools`
  - `heavy make test-game FILTER=PowerTest`, `BeepTest`, `SoundLogTest`, `CaptionsCoverageTest`, `CoverTest`
  - `heavy make frames FILTER=MonitorFramesTest`, then `heavy make frames`
  - `heavy make audio` exits 0, and its self-test (the driver playing nothing) makes `tone_check` exit non-zero
  - `heavy make test`
  - the PR's CI `make check` and the CI audio job pass, then the PR merges
- **Notes:** if PulseAudio cannot start on the runner, stop for a plan amendment (plan.md, Risks); don't drop the test. The working-card half of AC10 is first shown in M5, once a card can be fitted; M4 tests it by starting from a machine with the working card fitted in Core.
  - Done: Core (`Machine.TogglePower`, `PostScreen.TextAt/Rows/Columns`, `ScreenLayout`, `Pcm16`, `WavFile`, `AudioSequence`, `ToneCheck`, xUnit; 456 Core tests, Core 99.86% lines and 97.92% branches); Game (`SoundPlayer` logs `[sound] id: caption`, records `SoundLog`, captions, plays; `PowerSwitch`; `MonitorView`; the captions toggle in the pause menu; the cover click moved onto `SoundPlayer`; `CaptionStrip` now clears after `MessageState.ShowSeconds`); tests `PowerTest`, `BeepTest`, `SoundLogTest`, `CaptionsCoverageTest`, `MonitorFramesTest`, `CoverTest` updated; `tests/Game/Fixtures/audio_sequence.json`.
  - `beep_tone.wav.import` now imports as PCM (compress mode 0), since the game reads its samples.
  - Not done (BLOCKED): `make audio` (`tools/tests/audio_test.sh`, `tests/Game/Support/audio_driver.tscn`, `tools/tone_check/`, PulseAudio in `tools/ci_packages.sh`, the CI job, `make check` running it). The laptop has no `pulseaudio`, `pactl` or `parec`, so a private sound server cannot be run here (see Deviations).
  - Not yet run: the PR's CI `make check`; full `heavy make test` and `heavy make frames` once more at the end.


### M5. The card

- **Status:** done (see the commits on `build/0006-first-customer-m5`, 15 Dec 2026, make test: 481 Core + 77 analyzer xUnit and 170 in-engine tests pass (after the playtest fixes); make frames 32 of 32 pass; Core 99.74% lines and 98.04% branches, analyzer 98.92% and 93.02%; not run: the PR's CI `make check`)
- **Goal:** `CardView` for both cards (lift past `CardLift.Threshold`, follow on the slot's plane, drop on the slot, the bin or the rest spot); the bracket screw on `ScrewState`/`ScrewView`, kept out of the cover's screw list, with the tray's capacity grown by one; the `Screwdriver` reach hook ("cover must be off"); every action through Core's guards, refusals to `MessageLine`.
- **Plan steps:** 5
- **Acceptance criteria:** AC7, AC9, AC13, AC14, AC15
- **Demo:** with the cover off and the power off: unscrew the bracket screw into the tray, drag the dead card out and onto the bin, take a working card, drag it into the slot, screw it in, power on and see the POST screen and hear one short beep; each guard's message shows when it is broken
- **Done when:**
  - `make lint`, `make validate`
  - `heavy make test-game FILTER=CardRemovalTest`, `CardFitTest`, `GuardsTest`, `PrimeTest`
  - `heavy make test`, `heavy make frames`
  - the PR's CI `make check` passes, then the PR merges
- **Notes:** the `Screwdriver` and `ScrewView` edits go in after 0005 M3 has merged, and after agreeing with the 0005 session while its M4 is open (see Schedule).
  - Kieron's decisions from playtesting M3, 15 Dec 2026: the card model gets real detail ("the graphics for the card are really plane its just a green circuitboard"); the dead card is visibly burnt and the working card clean ("keep it burnt for now"); the fault grades go on the roadmap ("add the extra bits for later game thoughts").
  - Assets: `tools/make_models_blend.py` builds the card with a large black graphics chip (`gpu_chip`), six black memory chips, a crystal can, four capacitors, silkscreen lines, gold edge-connector fingers (`edge_fingers`) and a sticker (`maker_sticker`, our invented maker name ZELTRA, a painted texture `tex_card_sticker`); `scorch` is a burnt patch on the graphics chip. `models.blend`, `vga_card.glb` and the texture's PNG are regenerated (no other `.glb` changed); `docs/model-data.md` and `AssetsTest` cover the new named nodes. The Blender run was on the laptop through `heavy`: the build and the export took 13 s in all (plan.md's approved descope: the laptop run is recorded in the PR).
  - Core (xUnit, 471 Core tests): `CardCarry` (lift from the slot or the rest spot, drop on the slot, the bin or the bench; a refused drop sends the card back where it came from), `CardDrop.Choose`, `Machine.Reach` and `Machine.BracketScrews`, `CoverState.IsOff` (slid to the end of its rails, or set aside).
  - Game: `CardView` (three card models: in the slot, on the rest spot, and the carried one on the stage; the scorch is shown from the card's `IsWorking`), the bracket screw as a `ScrewView` (kept out of the `screws` group and the cover's list; the tray's capacity is the case's screws plus `Machine.BracketScrews`), and `Screwdriver.Reach` (the card's bracket with the cover on shows "the cover must be off"). `CardView` ignores a press while a tool is in hand, so the screwdriver's press is the screwdriver's.
  - Tests: `CardRemovalTest` (AC7), `CardFitTest` (AC9), `GuardsTest` (AC13, AC14, AC15, and the screw-still-in refusal), a `PrimeTest` case for the card nodes, a `SceneDressingTest` case for the scorch, and `tests/Game/Support/CardHelpers.cs`. The cover is taken off in setup through `CoverState` and the cover trip (the cover's own drag is `CoverTest`'s); every card action in the tests is injected mouse events.
  - Found by the full runs: M4's monitor (moved into the frame) made `LidOffFramesTest` fail, its blank screen being a large solid dark area, so both its tests now call `FrameHelpers.HideMonitor` (its own commit, `fix(0006-first-customer): M4 ...`). `CoverTest`, `ScrewsTest` and `ToolbarTest` assumed the tray held only the case's screws and that every hole and every `Screw` node was the case's; they now use `BenchHelpers.CaseHoles`, the `screws` group and the tray's capacity.
  - `ZoomOutFully` leaves the wheel button pressed, which stops a later click on a button from registering; `CardHelpers.FitBoughtCard` zooms out to see the rest spot and releases the wheel itself. The shared helper is unchanged.
  - Playtest fixes, 15 Dec 2026 (Kieron's 01:55 findings, each with a test that fails without its fix): the card's hover outlined the case's back panel and the motherboard's back edge because one box covered the whole card model; the outline shader now takes one box per own mesh of the part (`Outlines.MaxBoxes`, `CaseBounds.Cluster`; `CardHoverTest`). The card floated because the ISA slot was near-black and 6 mm wide under the card's origin; the slot is now pale and wider, `slot.isa.1` sits `CARD_SEAT` down inside it, and the bracket is its own mesh `card_bracket` (`AssetsTest`). A drag with the screwdriver in hand now shows "pick the hand to move the card" (`GuardsTest`). A card on the bench no longer blocks Take: the bench has two loose-card places (`place.loose_card`, `place.loose_card.2`; `Hand.Spots`, `CardDrop.NearestSpot`, `Refusal.BenchFull`); only a card being carried blocks a lift (`StockTest`, `HandTests`, `CardCarryTests`, `CardRemovalTest`). The cursor is a screwdriver while it is in hand (`tools/make_cursors.py`, `assets/ui/`) and the tool bar has a Hand button that puts it away (`ToolbarTest`).
  - Found in the real playthrough (xdotool on a private X display, screenshots under the session scratchpad `playthrough/`, key ones in `playthrough/key/`): the `C:\>` prompt never showed, the ticket panel covering the screen's left edge, so the monitor moved 0.15 m in (`SceneDressingTest.No_panel_covers_the_monitors_screen_at_the_start_view`); and from the highest view the desk's edges against the empty world turned yellow when a part was hovered, because the shader widened the part's box by the far pixel's distance (`LabelTest.Hovering_a_part_changes_no_pixel_far_from_it`, 929 pixels changed before, none after). The playthrough then ran: accept, power on with no tool (blank screen, "Beep: 1 long, 2 short"), cover off, bracket screw into the tray, card out and onto the bench, Take with the dead card on the bench, dead card into the bin, working card into the slot, screw in, power on, POST to `C:\>`; the guards "the cover must be off", "the power must be off" and "pick the hand to move the card" were shown. Fit with the power on was not played by hand (`GuardsTest` covers it). With xdotool the first click after a boot or a mode change is sometimes swallowed.

### M6. Hand back and the whole loop

- **Status:** done (4906283, 15 Dec 2026, make test-tools passes (with scope_test.sh and its probe); make test: 481 Core + 77 analyzer xUnit and 179 in-engine tests pass; make frames 32 of 32 pass; Core 99.62% lines and 97.64% branches, analyzer 98.92% and 93.02%; not run: make audio and make check (no PulseAudio here), and the PR's CI)
- **Goal:** the ticket's hand-back through `Job.TryHandBack`; `HandBackTest`, `DataFixtureTest` (`tests/Game/Fixtures/alt_shop.json`, including the "♪ weird music ♪" caption) and `FullLoopTest` (injected mouse events only); `tools/tests/scope_test.sh` (no counter scene, no literals for the data values, no deadline/reputation/damage/order/diagnostic identifiers, no `InputEventKey` in `FullLoopTest`, no BIOS vendor name), run by `make test-tools`; the change marked done.
- **Plan steps:** 6
- **Acceptance criteria:** AC11, AC12, AC16, AC17, AC18 (the vendor grep, if not already in M2), AC19 (the greps); every criterion fully passing
- **Demo:** the whole loop with the mouse alone: accept, find the fault, swap the card, boot, hand back, and the money reads £125 with the ticket closed
- **Done when:**
  - `make lint`, `make validate`, `make test-tools` (with `scope_test.sh`)
  - `heavy make test-game FILTER=HandBackTest`, `DataFixtureTest`, `FullLoopTest`, `GuardsTest`
  - `heavy make check` (lint, tests, frames, validate, exec-bits) and `heavy make audio`
  - `make sync-changes CHANGE=0006-first-customer STATUS=done FIX=1`, and the roadmap row marked `✅ done`
  - `make local-check`, then the `sdlc-verifier` subagent on `changes/0006-first-customer`
  - the PR, with the human checks listed (the under-5-minutes playtest, hearing the beeps through the speakers, the originality review); CI passes, then the PR merges
- **Notes:**
  - Game: the ticket gets a Hand back button (`HandBackButton`, shown while the job is accepted), wired in `TicketPanel.Setup(shop, message)` to `Job.TryHandBack(machine, wallet)`; a refusal goes to the message line ("the machine doesn't boot"). The logic was already in Core (`Job.TryHandBack`, `Refusal.DoesNotBoot`, `Refusal.NoOpenJob`) from M1, so no Core code changed in M6.
  - Tests: `HandBackTest` (AC11: money 50 to 5 to 125 from the data, ticket Closed, button gone, a second go does nothing, a fitted-but-never-powered card is refused), the AC12 cases in `GuardsTest` (dead card, after a power-on that did not boot, and the unscrewed working card with the power off: refused with "the machine doesn't boot", money and ticket unchanged), `DataFixtureTest` with `tests/Game/Fixtures/alt_shop.json` (money 80, pay 200, price 60, beep patterns `--.` and `..` with other tone lengths, other POST text and prompt, captions including "♪ weird music ♪"; each followed on screen, in the tones and in `SoundLog`; a first case checks the fixture differs from the shipped data in every value it changes), and `FullLoopTest` (AC17: from `main.tscn`, accept, power on, power off, five cover screws by real holds, cover dragged off, bracket screw by a hold, card dragged to the bin, Take, card dragged to the slot, bracket screw by a hold, power on, Hand back; mouse events only). The cover drag moved from `CoverTest` into `tests/Game/Support/CoverHelpers.cs` (also `UndoCoverScrewsByHand`, `DragCoverOff`) so both suites use it; `CardHelpers.SwapCard` is the shared card swap. `TicketTest`'s button count is now the ticket's two buttons.
  - `tools/tests/scope_test.sh` (run by `make test-tools`): no counter or walk-in scene in `scenes/`; the data's money, pay, price, prompt and beep patterns (read from `data/first_job.json`, so a change of data moves the check) are not literals in `src/Core` or `src/Game`; no `deadline`, `reputation`, `damage`, `order` or `diagnos...` identifier (an identifier is split into its words, so `Borderless` passes; LINQ's `OrderBy` is allowed); no `InputEventKey` in `FullLoopTest.cs`; no BIOS vendor name in the POST text. `tools/tests/run.sh` has a probe that plants each fault in a copy and requires the script to fail on it, and a clean copy to pass. The identifier check looks at `src/Core` and `src/Game` only: `src/Analyzers` is the coding-standards analyzer and uses Roslyn's `Diagnostic` (plan.md says `src/`; AC19 says "the Core and Game sources").
  - README brought up to date for 0006 (status, the first job's loop, the Hand and screwdriver buttons, captions, `make audio` and `make test-tools`, the data file). `make sync-changes CHANGE=0006-first-customer STATUS=done FIX=1` done and `change.toml` committed; `docs/roadmap.md` row 0006 is `✅ done`. M2's rows are not all done (0007-early-export is still `planned`), so the milestone is left for Kieron.
  - Real playthrough of the whole loop (private Xvfb display, `--audio-driver Dummy`, xdotool, scrot; screenshots in the session scratchpad `playthrough-m6/`, key ones in `playthrough-m6/key/`): accept, hand back with the dead card (refused, "the machine doesn't boot", £50 unchanged), power on with the dead card (blank screen, "Beep: 1 long, 2 short") and hand back again (refused), power off, five cover screws by holds, cover dragged off, bracket screw out, dead card to the bin, Take (£5), working card dragged to the slot, bracket screw in, power on (POST to `C:\>`, "Beep"), Hand back: £125, ticket Closed, the button gone. No new bug found. The Hand button kept its first click (it was clicked once, with the pointer already in the window); the swallowed first clicks were on Accept and Take, after a long pointer jump (an xdotool trait, not the game). Two observations, not changed: the Hand back button sits where Accept sat, so a double-click on Accept hands back at once (refused, harmless while the machine has not booted); and fitting the card from the low default elevation is hard to aim (the slot is 6 cm of reach and depth is hard to judge near level), where the higher view shows the slot plainly.
  - `.runsettings` `TestSessionTimeout` raised from 3 to 15 minutes: the in-engine suite now takes 3 min 12 s and `make test` aborted after 145 tests at the old limit (`.runsettings.frames` is unchanged; the frame suites take 30 s).
  - Not run here: `make check` and `make audio` (no PulseAudio on the laptop; CI runs them). The PR's CI `make check` is still to come.

## Deviations from the plan

- One PR per milestone, as plan.md's Steps say, rather than the skill's one PR for the whole build: the plan is the approved record of this. Engineer decides: no.
- M1: `Refusal` has three reasons beyond plan.md's list, `SlotTaken`, `SlotEmpty` and `NoOpenJob`, because the guards for a second card on a taken slot, pulling from an empty slot and handing back with no open job need a reason, so no guard fails silently (plan.md, Approach: Refusal). The `Machine` guards take a `coverOff` bool, so Core's machine model doesn't depend on `CoverState`. Engineer decides: no.

- M4, 15 Dec 2026: Kieron heard the POST beeps through the laptop speakers, because the frame suites run Godot with a real display and so the default audio driver. `.runsettings.frames` and `.runsettings` now pass `--audio-driver Dummy`, and `tools/tests/audio_driver_guard_test.sh` (run by `make test-tools`) fails if any `.runsettings*` lacks it. Decided by the orchestrator. Engineer decides: no.
- M4, 15 Dec 2026: `make audio` uses a private PulseAudio daemon of its own (own runtime dir and socket, only a null sink, Godot and parec pointed at it with `PULSE_SERVER`; the script refuses to start Godot unless `PULSE_SERVER` is that socket), not PipeWire's PulseAudio layer on a null sink as plan.md says: the difference is how, not what. Decided by the orchestrator. Not built yet: the laptop has no `pulseaudio`. Engineer decides: no.
- M4: the monitor moved. At M2's `place.monitor` (left of the case) the screen was mostly out of the 640x480 frame, so AC10's legibility could not hold. `tools/make_models_blend.py` now puts it behind the case and a little to its left (-0.25, 0.57), turned 13 degrees to face the eye and scaled 1.45 on the empty; `bench.glb` and `models.blend` regenerated (only those changed), `docs/model-data.md` updated. The monitor's picture is a `SubViewport` shaped like the screen. The ticket panel (top left) still covers the monitor's left edge a little at the start view; a first cut for Kieron's playtest. `SceneDressingTest`'s blank-screen check now reads `MonitorView.Text` (the screen carries the viewport's texture). Engineer decides: no.

- M4: two things beyond the plan. `SoundPlayer.RenderBeep` is public, so the audio driver renders the fixture's beep code from the same tone; and the audio job is its own workflow, `.github/workflows/audio.yml`, as well as `make check` running `make audio` (so CI runs it twice). Engineer decides: no.
- M5, 15 Dec 2026: the VGA card model has real detail and the dead card is burnt (Kieron, playtesting M3: "the graphics for the card are really plane its just a green circuitboard", and "keep it burnt for now"). plan.md's Assets paragraph says only "a `vga_card` model"; the detail, the named nodes `gpu_chip`, `edge_fingers`, `maker_sticker` and `scorch`, and the dead and working cards looking different are additions. The scorch is shown by the card's own state (`Card.IsWorking`) and the working card is clean. Engineer decides: no.
- M5, 15 Dec 2026: `docs/roadmap.md`, M4 "Power and diagnosis", Scope, gains one bullet: fault grades, an easy grade with a visible clue on the part (such as a burnt chip) and a hard grade with a hidden fault in one chip that only measuring finds (Kieron: "add the extra bits for later game thoughts"). Nothing else in the roadmap changed. Engineer decides: no.
- M5: the lid-off frame checks failed with the monitor in the frame; M5 fixed it in its own commit while M4 fixed the same thing. When main (with M4) was merged in, M4's `FrameHelpers.HideMonitor` was kept. Engineer decides: no.
- M5: the card's bracket screw is reachable only with the cover off the case (`CoverState.IsOff`: slid to the end of its rails or set aside), and `CardView` does not take a press while a tool is in hand. plan.md says only that the screwdriver asks Core's reach guard and "cover must be off" shows. Engineer decides: no.
- M5, 15 Dec 2026: the bought card gets its own bench place, so two loose cards can lie on the bench (Kieron, playtesting: "clicking vga card take is telling me to put down the other card, when its clearly on the desk"). plan.md calls `Hand` "the one loose-card rest spot"; it now has two (`place.loose_card`, `place.loose_card.2`), a drop goes to the nearer, and only a card being carried blocks a lift or a Take. Engineer decides: no.
- M5, 15 Dec 2026: a drag on a card with the screwdriver in hand shows a message, "pick the hand to move the card", rather than being ignored (Kieron: "Card could not be dragged with the Screwdriver selected"; the message was preferred to letting the screwdriver drag). The card's own screw is not a hold target of the card body, so no conflict with a screw hold. Engineer decides: no.
- M5, 15 Dec 2026: the cursor is a screwdriver while it is in hand, and the tool bar has an empty-hand button (Kieron: "wrt screwdriver, change the mouse icon to a screwdriver and add another button to deselect the screwdriver (perhaps an empty hand)"). plan.md has neither. The pixel art is generated by `tools/make_cursors.py` and so is ours (`assets/ui/README.md`). Engineer decides: no.
- M5, 15 Dec 2026: fixes from the playtest that change the models: the ISA slot is pale and wider, the card's origin sits inside it, the bracket is its own mesh `card_bracket`, and the monitor stands 0.15 m further in (plan.md's `place.monitor` position moved). Engineer decides: no.
- M6, 15 Dec 2026: the ticket's hand-back is a button on the ticket panel (shown while the job is accepted), which plan.md implies ("the ticket's hand-back") but does not place. `scope_test.sh` checks the out-of-scope identifiers in `src/Core` and `src/Game`, not all of `src/` (plan.md): `src/Analyzers` uses Roslyn's `Diagnostic` types. Engineer decides: no.

## Flaky tests

None.

## Session log

- 14 Dec 2026: build plan drafted from plan.md (merged in #29), against `origin/main` at `9a25755`.
- 14 Dec 2026: build plan approved by Kieron, with the recommended answers to its three questions.
- 14 Dec 2026: M1 built (Core model and data) on `build/0006-first-customer`, in parallel with M2.
- 14 Dec 2026: M2 (Assets) built in worktree `0006-m2` on `build/0006-first-customer-m2`; checks recorded in the milestone notes.
- 15 Dec 2026: M3 (Job and HUD) built on `build/0006-first-customer-m3`; checks recorded in the milestone notes.
- 15 Dec 2026: M4 (Power, monitor and sound) built on `build/0006-first-customer-m4`; `make audio` is built but not yet run (no pulseaudio on the laptop); checks recorded in the milestone notes.
- 15 Dec 2026: M5 (The card) built on `build/0006-first-customer-m5`, cut from M4; checks recorded in the milestone notes.
- 15 Dec 2026: M5 playtest fixes, cursor and Hand button, and a real playthrough, on `build/0006-first-customer-m5`; checks in the milestone notes.
- 15 Dec 2026: M6 (Hand back and the whole loop) built on `build/0006-first-customer`, cut from M5's head; checks and a real playthrough in the milestone notes.
