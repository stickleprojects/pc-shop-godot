# Roadmap

<!-- The format is described in .sdlc/docs/roadmap-format.md. The order is the product owner's:
the pipeline reads it and never reorders it. Sections that aren't `## M<n>:` aren't checked. -->

The plan for the first release: the 1986–95 career (README, *Eras*), built so that a thin version of the shop loop can be played straight after the bench, and each later milestone adds depth to that loop.

## M1: The bench and the cover · ✅ `done`

**Goal:** the case sits on the bench in the game's retro look, and the player can turn it, zoom in and take the cover off by hand. It comes first because everything after it builds on the bench, the look and the tool interaction, and because the old version showed that parts must be recognisable before anything else works (README, *History: why Godot*).

**Scope**
- The bench scene: turning the case, eye height on an arc, zoom (README, *Controls on the bench*).
- The retro look: 640×480 scaled up crisp, a limited palette or posterised colour, key and fill lights with shadows, textured models, black edge outlines, hover labels (README, *A deliberately retro look*).
- The tool bar with the screwdriver, the five cover screws, the screw tray, and sliding the cover off and back on along its rails (README, *The cover and screws*).
- Settles the README's open questions: a 256-colour palette or posterised colour (left to the spec), the cover-click sound. Hover labels are always on, and the bench stays plain, with its surroundings left for later ([adjustment 0001](roadmap/adjustments/0001-agree-m1-scope.md)).
- CI tooling (a pinned Godot version and checksum), as finishing work ([adjustment 0002](roadmap/adjustments/0002-aws-runner-tooling.md)).
- Caching the Godot download and NuGet packages in CI, as finishing work ([adjustment 0003](roadmap/adjustments/0003-ci-cache.md)).
- Coding standards, enforced by analyzers and the Claude review, with the existing code brought up to them, as finishing work ([adjustment 0004](roadmap/adjustments/0004-coding-standards.md)).

**Exit criteria**
- [x] The scene renders at 640×480 and scales to fill the window with nearest-neighbour filtering ([adjustment 0010](roadmap/adjustments/0010-start-view-and-window.md)). Met: `ScalingTest`.
- [x] Left-drag turns the case and raises or lowers the eye within the limits set on the case's model. The wheel, `+`/`-` and right-drag zoom. Met: `CameraTest`.
- [x] The part under the pointer is highlighted and named. Met: `HoverTest` and `LabelTest`.
- [x] With the screwdriver, holding on a screw for about 1 s undoes it into the tray, and progress is kept if the button is let go early. Met: `ScrewsTest`.
- [x] The cover won't move while any screw is in. With all five out it slides off, and it goes back on and screws up the same way. Met: `CoverTest`.
- [x] Screw positions come from the model's named points, not from code. Met: `ScrewsTest` and `NoLiteralsTests`.
- [x] Runs at 60 fps or better on a desktop GPU at the supported window sizes. Met: `make fps` on 16 Dec 2026 (Intel UHD Graphics 620) averaged 119.9 fps at 1280×960 and 104.5 fps at 1920×1024, the largest window that screen allows. One frame at 1280×960 took 26.7 ms, over the benchmark's own 25 ms limit, which this criterion doesn't include.

### Changes

| Change | Summary | Status |
|---|---|---|
| [0001-bench-and-cover](../changes/0001-bench-and-cover/) | The bench, the retro look, and the cover and screws | ✅ done |
| [0002-aws-runner-tooling](../changes/0002-aws-runner-tooling/) | CI tooling: a pinned Godot version and checksum, and an apt step that skips when the packages are present | ✅ done |
| [0004-ci-cache](../changes/0004-ci-cache/) | Cache the Godot download and NuGet packages in CI | ✅ done |
| [0005-coding-standards](../changes/0005-coding-standards/) | Coding standards, enforced by analyzers and the Claude review | ✅ done |

## M2: The first customer · ✅ `done`

**Goal:** a thin version of the whole shop loop can be played from start to finish: take a job, find the fault, fix it, hand the machine back and get paid. It comes straight after M1 so the game is a game early, and every later milestone deepens a loop that already works, instead of building layers no one can play yet.

**Scope**
- One customer, one machine and one kind of fault (for example a dead card), on a simple job board.
- Power on: the machine fails to boot in a way that points at the fault (a beep or a POST code).
- Open the case, pull the faulty part and fit a working one from stock. Only what this one fault needs: the full inside of the machine is M3.
- Power on again: it boots. Hand back, and the money goes up.
- Deliberately thin: no deadlines, reputation, damage or ordering in parts yet.
- The fault is a dead ISA VGA card in the bench case, dressed as a 386 AT. Failure shows on a monitor on the bench with a beep code, also captioned. The job is one ticket on a 2D panel, and the working card comes from a stock panel at a cost ([adjustment 0005](roadmap/adjustments/0005-agree-m2-scope.md)).
- A playtest build: the game exported for Windows and Linux, published as zips on a GitHub Release, which needs nothing installed ([adjustment 0006](roadmap/adjustments/0006-early-export.md)).
- Polish from the first playtest: a right-click puts the tool down, hover highlights only what the selected tool can use, the power switch works with any tool, and an open parts box holds removed parts ([adjustment 0007](roadmap/adjustments/0007-tools-and-parts-box.md)).
- The power state can be seen and heard: a power LED on the case, a fan that whirrs while the power is on, and a monitor light that is amber without a picture and green with one ([adjustment 0009](roadmap/adjustments/0009-power-state-visible.md)).
- The window opens at a size that fits the screen and the picture fills it at any size down to 640×480. The game starts zoomed out with the whole, lettered parts box in view, and zooms in when the machine lands on the bench ([adjustment 0010](roadmap/adjustments/0010-start-view-and-window.md)).
- After switching on, the fan runs for a configurable start-up delay before the power-on checks start. The fan model sets its own volume, and the case model sets how much quieter the fan is with the cover on ([adjustment 0011](roadmap/adjustments/0011-post-delay-and-fan-volume.md)).
- Each job lists its success criteria in the data. The ticket shows them and hand back checks them all; the first job also needs the card secure, the cover back on and its screws in ([adjustment 0012](roadmap/adjustments/0012-job-success-criteria.md)).
- What the player hears and reads matches the machine: a power supply with its fan and a hard disk to look at inside the case, and blank covers on the empty drive bays. The power-on checks run in order, and a card that isn't screwed in boots ([adjustment 0013](roadmap/adjustments/0013-visible-psu-and-drive.md)).
- Process tooling: Claude's GitHub App can't change or run a GitHub Actions workflow ([adjustment 0008](roadmap/adjustments/0008-workflow-permission-hook.md)).

**Exit criteria**
- [x] The whole loop can be played from accepting the ticket to being paid, with no developer keys: power on fails, the card is swapped, power on boots, the machine is handed back and the money goes up. Met: a full playtest by Kieron on 16 Dec 2026 (main at `c01d231`), and `FullLoopTest`, which plays the first job through the UI.
- [x] The fault lives in the Core machine model: a dead card fails POST with its beep code, and a working card boots, every time. Met: `CardFaultTests`, `PowerOnChecksTests` and `MachineTests`.
- [x] A machine that doesn't boot can't be handed back, and a card can't be pulled or fitted with the power on; each refusal shows its reason. Met: `GuardsTest`, `HandBackTest` and `CardRemovalTest`.
- [x] A first-time player finishes the loop in under 5 minutes (a playtest). Not tested in M2: moved to M7, where it is tested on the Windows version ([adjustment 0016](roadmap/adjustments/0016-first-time-player-test-moves-to-m7.md)).

### Changes

| Change | Summary | Status |
|---|---|---|
| [0006-first-customer](../changes/0006-first-customer/) | The first customer: a thin shop loop from job to payment | ✅ done |
| [0008-tools-and-parts-box](../changes/0008-tools-and-parts-box/) | Tools and the parts box: clearer tool handling and a box for removed parts | ✅ done |
| [0007-early-export](../changes/0007-early-export/) | Early desktop export: Windows and Linux zips on a GitHub Release, for playtesting | ✅ done |
| [0012-power-state-visible](../changes/0012-power-state-visible/) | See and hear that the power is on: a case LED, a fan and a monitor light | ✅ done |
| [0011-workflow-permission-hook](../changes/0011-workflow-permission-hook/) | Agents can't change or run a workflow | ✅ done |
| [0014-start-view-and-window](../changes/0014-start-view-and-window/) | Fit the window to the screen, and start zoomed out on the labelled parts box | ✅ done |
| [0015-post-delay-and-fan-volume](../changes/0015-post-delay-and-fan-volume/) | A start-up delay before the power-on checks, and a fan that is louder with the cover off | ✅ done |
| [0016-job-success-criteria](../changes/0016-job-success-criteria/) | Each job lists what counts as done, and hand back checks the list | ✅ done |
| [0017-visible-psu-and-drive](../changes/0017-visible-psu-and-drive/) | A power supply and a hard disk you can see inside the case, and power-on checks in order | ✅ done |

## M3: Inside the machine · `agreed`

Target: 3 Jan 2027

**Goal:** the open machine is fully hands-on: every major part can be seen, named, picked up, turned and refitted.

**Scope**
- The motherboard, power supply, drive cage, drives and cards, all recognisable and labelled.
- Pick up a part into the hand view in front of a blurred background, turn it on X, Y and Z, look closely (README, *Hands-on 3D*).
- Cards screwed to their brackets, screw thread state (loose, tight, stripped), heat sinks clipped on.
- Cables and connectors: plugged in and out by hand, each into a connector of its own kind, routed round the parts; an advanced feature switched by the hint level. Plugging them the wrong way round moves to M6 ([adjustment 0032](roadmap/adjustments/0032-wrong-way-cables-move-to-m6.md)).
- More tools: flat and Phillips screwdrivers, the IC puller.
- One small job that needs the new parts, such as a loose drive cable ([adjustment 0014](roadmap/adjustments/0014-agree-m3-scope.md)).
- Permanent damage is M6 ([adjustment 0014](roadmap/adjustments/0014-agree-m3-scope.md)); so are the wrong-way cable mistakes (P8/P9 swapped, a floppy cable reversed) ([adjustment 0032](roadmap/adjustments/0032-wrong-way-cables-move-to-m6.md)).
- Built in this order: the hand view, a folder for each part, the real inside, taking parts out and refitting them, cables, fixings and tools ([adjustment 0014](roadmap/adjustments/0014-agree-m3-scope.md), [adjustment 0015](roadmap/adjustments/0015-part-folders.md)).
- Before the real inside, a machine can check that it is put together properly: room, slots and power ([adjustment 0022](roadmap/adjustments/0022-machine-validator.md)).
- Process tooling: the in-engine tests made fast again and kept fast, before the parts' folders are built ([adjustment 0017](roadmap/adjustments/0017-test-speed.md)).
- Process tooling: PRs that change only workflow or pipeline files skip the game tests ([adjustment 0018](roadmap/adjustments/0018-check-pr.md)).
- Process tooling: PRs that change only documents run the core tests too, because some of them check documents ([adjustment 0019](roadmap/adjustments/0019-check-docs.md)).
- Process tooling: the PO agent gets its own GitHub App, so its PR opinions and requested changes show under their own name ([adjustment 0020](roadmap/adjustments/0020-po-app-identity.md)).
- A test bench for single parts: one command makes a report on a part alone and in place, so a part's PR needs no playthrough ([adjustment 0023](roadmap/adjustments/0023-part-test-bench.md)).
- Process tooling: a progress board with a Stage for every change, bug and idea, kept in step with the repo by a sync script ([adjustment 0024](roadmap/adjustments/0024-progress-board.md)).
- A stricter written check that a part is recognisable, run again on 0026's parts, before the test bench builds on it ([adjustment 0025](roadmap/adjustments/0025-recognisable-parts.md)).
- Process tooling: the .NET projects laid out the standard way, the in-engine tests in their own project, proved first by a spike outside the game's code ([adjustment 0026](roadmap/adjustments/0026-project-layout.md)).
- The case owns its cover, screws and what is inside it; the power supply supplies the power once the player plugs the mains in; a motherboard owns the ISA connector and POST ([adjustment 0027](roadmap/adjustments/0027-case-owns-its-parts.md)).
- Process tooling: the team's roles, when the PO runs, and metrics that show each role's value ([adjustment 0028](roadmap/adjustments/0028-team-roles.md)).
- A part's figures are checked for plausibility by a rule any caller can ask, for any part library ([adjustment 0029](roadmap/adjustments/0029-part-figure-plausibility.md)).
- Process tooling: code is written by hand only where it adds value, with libraries for solved problems ([adjustment 0030](roadmap/adjustments/0030-adopt-before-build.md)).
- Process tooling: CI records the time of each group and step, and of the slowest tests, where it can be read without the log, with a history across runs ([adjustment 0031](roadmap/adjustments/0031-ci-timings.md)).
- Process tooling: the feature playtest suite can be watched in a window at a chosen speed, with an on-screen panel to change the speed, pause and step ([adjustment 0033](roadmap/adjustments/0033-playtest-throttle.md)).

**Exit criteria**
- [ ] The motherboard, power supply, drive cage, drives and cards are separate parts, each recognisable at 640×480 and named on hover.
- [ ] Each of them can be taken out, turned on X, Y and Z in the hand view, and refitted, by hand. Whatever holds a part in place has to come off first, and a refusal shows its reason.
- [ ] Cables plug in and out by hand, each into a connector of its own kind, and a part whose cable is missing is not connected. At a high-help hint level the machine has no cables.
- [ ] Screws can be loose, tight or already stripped when the machine arrives, and the player can tell which. A heat sink can be unclipped and clipped back on.
- [ ] The flat and Phillips screwdrivers and the IC puller each have a use in the machine, and the wrong tool is refused with a reason.
- [ ] A job that needs one of the new parts can be played from accepting the ticket to being paid, and the first job still can.
- [ ] Runs at 60 fps or better on a desktop GPU with the cover off and every part in, and with a part in the hand view.

### Changes

| Change | Summary | Status |
|---|---|---|
| [0018-hand-view](../changes/0018-hand-view/) | Pick up a part, turn it any way round and look at it closely | ✅ done |
| [0019-part-folders](../changes/0019-part-folders/) | A folder for each part, with the Python for its model, its facts and the slots it has | ✅ done |
| [0026-real-inside](../changes/0026-real-inside/) | The real inside: the board with its CPU and memory, the drive cage, the drives and the cards as separate, named parts | ✅ done |
| [0024-po-app-identity](../changes/0024-po-app-identity/) | The PO agent gets its own GitHub App, so its PR opinions and requested changes show under their own name | ✅ done |
| [0021-test-speed](../changes/0021-test-speed/) | `make test` back under 2 minutes in CI, and kept there | ✅ done |
| [0022-check-pr](../changes/0022-check-pr/) | Workflow-only PRs skip the game tests | ✅ done |
| [0023-check-docs](../changes/0023-check-docs/) | Documents-only PRs run the core tests | ✅ done |
| [0027-machine-validator](../changes/0027-machine-validator/) | A machine can check that it is put together properly: room, slots and power | ✅ done |
| [0028-part-test-bench](../changes/0028-part-test-bench/) | A report on one part, alone and in place: pictures, size against slot, plugs, power, start-up answers | ✅ done |
| [0029-progress-board](../changes/0029-progress-board/) | A progress board with a Stage for every change, bug and idea, kept in step with the repo by a sync script | ✅ done |
| [0030-recognisable-parts](../changes/0030-recognisable-parts/) | A stricter, written check that a part is recognisable: recorded prompts, views per feature, a negative control, 0026's parts checked again | ✅ done |
| [0031-project-layout](../changes/0031-project-layout/) | The .NET projects laid out the standard way: a spike first, then the in-engine tests in their own project and audio as a test set of its own | ✅ done |
| [0032-case-owns-its-parts](../changes/0032-case-owns-its-parts/) | The case owns what is inside it, and the machine needs mains | ✅ done |
| [0033-team-roles](../changes/0033-team-roles/) | The team's roles written down, the PO run only where it adds value, and metrics that show it | planned |
| [0034-part-figure-plausibility](../changes/0034-part-figure-plausibility/) | A part's figures outside the typical range are noted, for any part library | ✅ done |
| [0035-adopt-before-build](../changes/0035-adopt-before-build/) | Production-quality code, written only where it adds value (ADR 0006) | ✅ done |
| [0036-take-out-and-refit](../changes/0036-take-out-and-refit/) | Take the major parts out and refit them, by hand | ✅ done |
| [0037-ci-records-its-timings](../changes/0037-ci-records-its-timings/) | CI records the time of each group, step and slowest test where it can be read, with a history across runs | planned |
| [0038-cables](../changes/0038-cables/) | Cables: P8/P9, drive power and the drive ribbons, removed and connected with the Cable tool, with the board's own power rails | ✅ done |
| [0039-recognisable-parts-follow-up](../changes/0039-recognisable-parts-follow-up/) | Memory, the drive controller card, the drive cage and the hard disk redrawn, and the CPU better shown, until the five pass the unchanged check | planned |
| [0040-playtest-throttle](../changes/0040-playtest-throttle/) | Watch the playtest suite in a window at a speed you choose, with an on-screen panel to change the speed, pause and step | planned |

## M4: Power and diagnosis · `draft`

Target: 17 Jan 2027

**Goal:** faults are electrical and logical state, and the player finds them by measuring, the way a 1990 technician would (README, *Diagnostic equipment*).

**Scope**
- A fault model: power rails, shorts, bad parts, giving the same readings on every tool. The parts' slot and power facts come from M3 ([adjustment 0015](roadmap/adjustments/0015-part-folders.md)).
- The power-on sequence: POST, beeps, boot.
- The multimeter (volts DC on the rails, resistance), the POST card, the inline current adapter.
- More fault kinds for M2's loop to draw on.
- Fault grades: an easy grade with a visible clue on the part (such as a burnt chip) and a hard grade with a hidden fault in one chip that only measuring finds (Kieron, 15 Dec 2026).
- A dead-fan fault: the machine runs without its whirr, and the player finds and replaces the fan ([adjustment 0009](roadmap/adjustments/0009-power-state-visible.md)).
- Exact highlighting: the hovered part alone is coloured, with no bleed onto the parts beside it, through a general list of highlights, each with its own colour, that later changes use to point out slots and parts ([adjustment 0021](roadmap/adjustments/0021-general-highlights.md)).

**Exit criteria**
<!-- To be agreed before the milestone is. -->

### Changes

| Change | Summary | Status |
|---|---|---|
| [0025-general-highlights](../changes/0025-general-highlights/) | Highlight exactly the part, and anything the game points out | planned |

## M5: Configuration puzzles · `draft`

Target: 31 Jan 2027

**Goal:** the jobs of the AT and 486 years that come from setting a machine up, not just from broken parts.

**Scope**
- Jumpers (with the pliers to move them, [adjustment 0014](roadmap/adjustments/0014-agree-m3-scope.md)) and DIP switches, IRQ and DMA conflicts, SIMMs and memory settings.
- Loopback plugs and the diagnostic floppy.
- Upgrade and build-to-order jobs ("too slow for this new game", "build me a 486"): choosing parts from stock and ordering them in.

**Exit criteria**
<!-- To be agreed before the milestone is. -->

### Changes

| Change | Summary | Status |
|---|---|---|

## M6: The career, 1986–95 · `draft`

Target: 14 Feb 2027

**Goal:** the first release's career is complete: enough machines, parts, faults and customers to fill the AT and 486 years.

**Scope**
- Deadlines and budgets, reputation, complaints when a fix fails.
- Unlocks: better tools, more bench space, moving from the 286/386 years into the 486 years.
- The anti-static strap, which prevents static damage ([adjustment 0014](roadmap/adjustments/0014-agree-m3-scope.md)).
- Damage on by default (static, stripped screws, forced cards, P8/P9 the wrong way round), and the forgiving setting (README, *Damage*).
- The wrong-way cable mistakes: a plug turned the wrong way, P8 and P9 swapped, the floppy ribbon reversed, master/slave on one ribbon ([adjustment 0032](roadmap/adjustments/0032-wrong-way-cables-move-to-m6.md)).
- The machines and parts of 1986–95 (README, *Eras*).

**Exit criteria**
<!-- To be agreed before the milestone is. -->

### Changes

| Change | Summary | Status |
|---|---|---|

## M7: First release · `draft`

Target: 28 Feb 2027

**Goal:** the game can be installed and played start to finish on Linux and Windows.

**Scope**
- The sandbox bench, unlocked by finishing the first era.
- Saving and loading, a menu and settings.
- Linux and Windows desktop exports, building on M2's playtest export ([adjustment 0006](roadmap/adjustments/0006-early-export.md)).
- A first-time player finishes the first job in under 5 minutes, tested on the Windows version (moved from M2, [adjustment 0016](roadmap/adjustments/0016-first-time-player-test-moves-to-m7.md)).

**Exit criteria**
<!-- To be agreed before the milestone is. -->

### Changes

| Change | Summary | Status |
|---|---|---|

---

## Later, not yet ordered

- **The bench's surroundings and camera angles.** Dress the bench as a real retro repair workbench (tools, spare parts, test kit, lighting) and review the camera angles used to show work on it. A reference for the feel: Jan Beta's retro-computer repair videos on YouTube. Inspiration only: everything we make is our own design. It could join M1's look or become its own change once the bench exists.
- **1981–85:** the 8088 XT, MFM drives, CGA and Hercules, DIP switches that set the memory size.
- **1996–99:** Pentium and K6, ATX power and the PSU tester, EDO and SDRAM, AGP.
- **Torx screws** on some branded machines.
