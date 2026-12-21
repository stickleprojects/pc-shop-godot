# Spec: Cables

Intent: ./intent.md

## Summary

The machine gets cables: the P8 and P9 board power leads, the drive power leads, the floppy ribbon and the hard disk ribbon. Each cable has two or three plugs (a drive power lead and a ribbon can have a plug partway along, so two drives share one cable); each plug goes into a connector on a part. The player removes a cable by clicking it (it vanishes, whole) and brings it back by clicking the empty connector it belongs in (it appears, plugged in at every end); a cable is never held, dropped or loose, and never taken into the hand view (Kieron, 21 Dec 2026, after the first playtest). A part whose cable is missing is not connected (today a fitted part counts as connected). Each cable plug fits only a connector of its own kind (the floppy's Berg power connector and the hard disk's Molex one are different kinds), and a connector takes only its own cable, so nothing can be mixed up. A cable is routed when it is laid: round the parts and the cables already there, which never move, and checked so that no cable passes through another or through a part. The board gets its own power rails, fed by P8/P9 and passed on to its slots; the board runs only with both P8 and P9 in. Cables are an advanced feature: at a high-help hint level (today's default) nothing is drawn and a fitted part counts as connected as now, and below a threshold in config the machine has cables to plug in. The first job still plays from ticket to payment, with its machine already wired. The wrong-way-round mistakes (a plug turned the wrong way, P8 and P9 swapped, the floppy ribbon reversed) are a future enhancement (Kieron, 21 Dec 2026).

## Requirements

- R1. The machine has these cables: P8 and P9 (board power), the drive power leads, the floppy ribbon and the hard disk ribbon. A cable has two or three plugs: a lead or ribbon that serves two drives has a plug partway along as well as at its end. Each plug goes into a connector on a part.
- R2. A connection has a plugged-in fact, held by the part that owns the connector, on top of the fitted fact from 0032 and 0036. A part whose power or ribbon cable is not plugged in at every end it needs is not connected. No second record of what is fitted where is added.
- R3. *(Amended 21 Dec 2026, Kieron.)* A cable is connected or removed, never held. A click on a plugged cable removes it whole: every plug comes out at once and the cable is not drawn. A click on an empty connector brings back the cable that belongs to it, plugged in at every end. A connector belongs to one cable (its own kind; the floppy's Berg and the hard disk's Molex power connectors differ). A click on an empty connector no cable belongs to does nothing and says so on the message line. With the cover on or the power on, a click is refused with its reason, as before. The supply end of a power lead is fixed to the supply: it is never left loose, and it goes and comes with its cable.
- R4. Cables are handled in the machine only; they are not taken into the hand view or the parts bin.
- R5. The board has its own power rails. It receives them from P8/P9 and passes them to its slots. *(Amended 21 Dec 2026, Kieron: "I'm fine for us to add a base requirement on the mobo to have both rails powered".)* The board runs only when both P8 and P9 are in and fed: with either out, or both, the machine is dead (black monitor, no POST text, no beeps, because no BIOS runs; the supply's own fan still spins), through the same path as a board with no power at all. Drives fed by their own power leads still spin.
- R6. A drive whose power lead or ribbon is unplugged is not found at start-up, with its own start-up line; the machine still starts.
- R7. A cable is drawn as a thin, smooth run between its plugs, with no physics, readable at 640×480, and named on hover. It can still be hovered and clicked at 640×480 where it is thin.
- R8. A cable is routed when it is laid: round the parts and the cables already laid, which never move, so laying a cable never changes another. No cable passes through another cable or through a part, and none leaves the case. Routing a cable does not stall the game.
- R9. Cables are an advanced feature switched by the career's hint level (0036: 1 to 10, 10 is the most help). At or above a threshold level, set in config, no cables are drawn and a fitted part counts as connected, as today. Below it the machine has the cables of R1 to R8. The default level keeps today's game.
- R10. The machine check (0027) reports an unplugged cable as an error (for the shipped jobs, at a cable level) and the part bench (0028) shows a part's cables and their state.
- R11. The first job's machine arrives with every cable plugged in, and the first job still plays from ticket to payment with the mouse, at a cable level and at the default level.
- R12. The game keeps 60 fps or better in the machine view.
- R13. Fault logic stays inside the part, power is per rail, and the power-on checks stay ordered, as `docs/pc-architecture.md` says.

## Acceptance criteria

- AC1 (R1): A test of the shipped parts data finds, for the board, each drive, the drive controller card and the power supply, the connectors for P8, P9, the drive power leads and the ribbons; a core test lists the cables of the first job's machine and finds P8, P9, one drive power lead with a plug at the hard disk and one at the floppy, the floppy ribbon and the hard disk ribbon, each with two or three plugs.
- AC2 (R2): A core test finds a fitted part with its power lead unplugged not connected, the same part with the cable plugged at every end connected, and the same part with the cable plugged at one end only not connected, and the same for the floppy and hard disk ribbons. A core test finds the plugged-in fact answered by the part that owns the connector, not by the cable or the case. A core test, and review of the diff, find no new record of what is fitted where outside the 0032 owners.
- AC3 (R3): *(Amended.)* A core test finds a click on a plugged cable removing every plug of it (the part it served not connected), a click on an empty connector plugging its cable in at every end (the part connected again), a click on an empty connector with no cable of its own changing nothing, and each click refused with its reason with the cover on or the power on and for the fixed supply end alone. In engine, with the mouse, one scenario for each row of `playtest-plan.md`, with the message line's exact text asserted.
- AC4 (R4): A core test finds no call path that takes a cable into the hand view or the bin; in engine, clicking a cable only removes it and never opens the hand view.
- AC5 (R5): A core test with P8 out, P9 out, both out and both in finds the board dead (no POST text, no beep) with either or both out and running normally with both in, the supply's fan on throughout, and a drive on its own power lead still spinning; with P8 and P9 in the rails reach the board's slots. A test of the shipped parts data finds the board's rails. The first job's seeded dead card, with both in, still gives its graphics fault beeps.
- AC6 (R6): A core test unplugs each drive's power lead, then its ribbon, in turn, and finds the machine started, that drive not found with its own start-up line, and the other drives unchanged.
- AC7 (R7): An in-engine test finds each cable's node running between its plugs' connectors with no physics body or joint under it and its hover label naming it. A test finds every power lead no thicker than 4 mm across and every ribbon no wider than 18 mm and no thicker than 1 mm, and every route free of sharp corners (the turn angle limit is set in the plan, after its review of curved routes). In engine, at 640×480, a click within a few pixels of a thin power lead removes it as in AC3, and a hover over it picks that cable. P8 and P9 lie side by side and look alike, so a hover or click that lands on either one counts as a hit, as long as the label then names the cable actually picked (Kieron, 21 Dec 2026: "since those 2 are next to each other, and as a human there is no visual difference between them, we need to allow for either hit being followed by the tooltip, as a success"). A frame test shows the cables at 640×480.
- Untestable (R7): "readable at 640×480" is a judgement of the look: checked by Kieron by eye on the frame test's picture of the cables, attached to the code PR. Kieron, 21 Dec 2026, chose "numbers plus your eye" for the cable look; the numbers above are the plan's to confirm.
- AC8 (R8): Core tests of the router find a route round a wall and never through it, a second cable beside the first and not through it, the cables already laid unchanged when another is laid, no route (with its reason) when the plug is boxed in, and the same route for the same request on a worker thread as on the main thread. A core test of the cable check (overlap, part hits, out of bounds, smallest gap) finds each fault it is built to find and a clean layout clean. The first job's machine, and that machine with a second hard disk and a graphics card with two power leads added, check clean (no overlap, no part hit, none out of the case). Routing runs off the main thread: a test finds the worst case (a plug boxed in; the first job's machine with a second hard disk and a graphics card with two power leads added) finishes within a time set in the plan, and a frame test finds no frame longer than 50 ms while a cable is being laid; `make fps` stays at 60 or better.
- AC9 (R9): A core test finds, for each hint level from 1 to 10, the cables present only below the threshold in config and a fitted part counting as connected at and above it; a bad threshold is refused naming the key. In engine, at a cable level the cables are drawn, and at the default level none is.
- AC10 (R10): A core test of the machine check finds an unplugged cable reported as an error and a fully wired machine clean; `make check-machines` exits 0 on the shipped jobs. A test of the part bench report finds a part's cables and their state listed.
- AC11 (R11): A core test loads the first job's machine and finds every cable plugged in; the first job played start to finish with the mouse (`make test-job`) ends in payment within its time limit at the default level, and a cable-level first job does the same.
- AC12 (R12): The frame rate measured with `make fps` is 60 or better in the machine view with every cable in place.
- AC13 (R13): A core test finds the cable faults raised only through the owning part's own answer and the power-on checks in their stated order, per rail; review of the diff confirms no outside code inspects a part's fault.

## Product owner decisions

Kieron, 21 Dec 2026, after the first playtest failed (an amendment, SDLC_BUILD_AMENDS_PLAN on):
- **Interaction:** Kieron, 21 Dec 2026: "we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them". A cable is connected or removed, never held: click a plugged cable and it vanishes whole; click an empty connector and the cable that belongs there appears, plugged in at every end.
- **Both rails:** "I'm fine for us to add a base requirement on the mobo to have both rails powered".
- **Kinds:** "split them into separate kinds": the floppy and the hard disk power connectors are of different kinds.
- **Colours:** ribbons off-white, as real ribbon cables are.

Kieron, 21 Dec 2026, in the 0038 terminal, after a working prototype was played:
- **Cables are an advanced feature switched by the hint level:** the recommended option, "high help = no cable game", picked from a menu.
- **The wrong-way-round mistakes are dropped for now:** "ditch the wrong way round option - leave it as a future enhancement". That takes out the keyed plug orientation, P8 and P9 swapped, and the floppy ribbon reversed.
- **Drive leads and ribbons can serve two drives:** "on the psu we used to have say 2 powerline with 2 connectors on it (1 about halfway down and 1 on the end), so we would use 1 cable for 2 hdds, and 1 cable for floppy+cd depending on space"; ribbons "had at least 2 connectors but one of them was slave".
- **Routing is done when a cable is added, so the algorithm must be a good one, tested, with a way to evaluate overlap;** the cables look like pipes at the moment, and curved routes are to be reviewed in the plan.
- **How a cable is drawn and routed, a missing cable's effect and the first job arriving wired** are as in the first draft of R7, R6 and R11 (the intent's recommended answers).

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Front-panel, speaker, keyboard and monitor leads (Kieron, 21 Dec 2026).
- The small job that needs a loose cable (its own change after this one).
- Screw states, heat-sink clips and new tools (the fixings step), measuring a rail with a multimeter (M4), permanent damage (M6), saving a game (M7).
- Holding, dropping and leaving a plug loose or floating, the \"Holding\" line and the drop messages (Kieron, 21 Dec 2026: the player does not manipulate cables, only connects or removes them).
- The wrong-way-round mistakes: a plug turned the wrong way, P8 and P9 swapped, the floppy ribbon reversed, and the master/slave setting of two drives on one ribbon (Kieron, 21 Dec 2026: a future enhancement).
- A cable's real length (a cable too short to reach), a second hard disk model and a graphics card power connector (the router is tested with them, but the parts are not added here).
