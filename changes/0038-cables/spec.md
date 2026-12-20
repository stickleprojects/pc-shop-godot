# Spec: Cables

Intent: ./intent.md

## Summary

The machine gets cables: the P8 and P9 board power leads, the drive power leads, the floppy ribbon and the hard disk ribbon. Each cable has two plugs; each plug goes into a connector on a part. The player plugs a cable in by clicking one end and then a connector, and unplugs it by clicking a plug; cables are never taken into the hand view. A part whose cable is missing is not connected (today a fitted part counts as connected). Every cable fits only one way round, except P8/P9 and the floppy ribbon, which can go on wrongly. P8 and P9 swapped means the machine does not start; the floppy ribbon reversed means the machine starts, the floppy drive's light stays on and the drive is not found. Both clear when put right, and nothing breaks for good. The board gets its own power rails, fed by P8/P9 and passed on to its slots. The first job still plays from ticket to payment, with its machine already wired. The proposed answers to the intent's open questions are written into the requirements below and listed again under *Open questions* for the product owner to confirm.

## Requirements

- R1. The machine has these cables: P8 and P9 (board power), a power lead for each drive, the floppy ribbon and the hard disk ribbon. Each cable has two plugs, and each plug goes into a connector on a part.
- R2. A connection has a plugged-in fact, held by the part that owns the connector, on top of the fitted fact from 0032 and 0036. A part whose power or ribbon cable is not plugged in at both ends is not connected. No second record of what is fitted where is added.
- R3. The player plugs a cable in by clicking one end of it, then a connector; the player unplugs it by clicking a plug. A plug goes only into a connector of its own kind; any other drop is refused and the refusal shows its reason.
- R4. Cables are handled in the machine only; they are not taken into the hand view or the parts bin.
- R5. A cable fits only one way round, except P8/P9 and the floppy ribbon. A plug that can only go one way round is refused at the wrong orientation of connector, with a reason.
- R6. P8 and P9 can be plugged into each other's connectors. With them swapped the machine does not start (no fans, no POST), and it starts once they are put right.
- R7. The floppy ribbon can be plugged on the wrong way round. With it so, the machine starts, the floppy drive's light stays on and the drive is not found at start-up; with it put right the light goes out and the drive is found.
- R8. A wrong way round never breaks a part for good: no fault is added to any part, and putting the cable right clears the symptom with no state to reset.
- R9. The board has its own power rails. It receives them from P8/P9 and passes them to its slots. A board with no P8/P9 power starves the parts that sit on it, while drives fed by their own power leads still spin.
- R10. A drive whose power lead or ribbon is unplugged is not found at start-up, with its own start-up line; the machine still starts.
- R11. A cable is drawn as a fixed-length run between its two connectors, with no physics, readable at 640×480, and named on hover.
- R12. The machine check (0027) reports an unplugged cable as an error (for the shipped jobs) and the part bench (0028) shows a part's cables and their state.
- R13. The first job's machine arrives with every cable plugged in correctly, and the first job still plays from ticket to payment with the mouse.
- R14. The game keeps 60 fps or better in the machine view.
- R15. Fault logic stays inside the part, power is per rail, and the power-on checks stay ordered, as `docs/pc-architecture.md` says.

## Acceptance criteria

- AC1 (R1): A test of the shipped parts data finds, for the board, each drive and the power supply, the connectors for P8, P9, the drive power leads and the ribbons; a core test lists the cables of the first job's machine and finds P8, P9, a power lead per drive, the floppy ribbon and the hard disk ribbon, each with two plugs.
- AC2 (R2): A core test finds a fitted part with its power lead unplugged not connected, the same part with the cable plugged at both ends connected, and the same part with the cable plugged at one end only not connected, and the same for the floppy and hard disk ribbons (unplugged, one end only, both ends). A core test finds the plugged-in fact answered by the part that owns the connector, not by the cable or the case. A core test, and review of the diff, find no new record of what is fitted where outside the 0032 owners.
- AC3 (R3): In engine, with the mouse, a cable end is clicked and then a connector, and the cable is plugged in; a plug is clicked and the cable is unplugged. A core test finds a plug dropped on a connector of another kind refused, and the refusal shown on screen in an in-engine test. A core test finds a plug dropped on a connector that already holds a plug, on a part that is not a connector, and on empty space each refused with a reason; the in-engine test shows that reason on screen.
- AC4 (R4): A core test finds no call path that takes a cable into the hand view or the bin; in engine, clicking a cable only starts a plug or unplug and never opens the hand view.
- AC5 (R5): A core test tries each cable other than P8/P9 and the floppy ribbon at both orientations and finds the wrong one refused with a reason and the right one accepted.
- AC6 (R6): A core test with P8 and P9 swapped finds the machine not started (no fans, no POST), then with them put right finds it started. In engine, with the mouse, P8 and P9 are swapped and put right and the screen shows each result.
- AC7 (R7): A core test with the floppy ribbon reversed finds the machine started, the floppy drive's light on and the drive not found, then with it put right the light off and the drive found. In engine, the same is seen through the UI.
- AC8 (R8): A core test runs through every wrong way of R6 and R7 and finds no fault on any part afterwards, and the machine in its first state once the cable is put right.
- AC9 (R9): A core test with the board's P8/P9 unplugged finds the parts on the board starved of each rail and a drive on its own power lead still spinning; with P8/P9 plugged the rails reach the board's slots. A test of the shipped parts data finds the board's rails.
- AC10 (R10): A core test unplugs each drive's power lead, then its ribbon, in turn, and finds the machine started, that drive not found with its own start-up line, and the other drives unchanged.
- AC11 (R11): An in-engine test finds a cable node between its two connectors with a fixed length (the same length after the machine is turned or moved) and no physics body or joint under it, and its hover label naming it; a frame test of the machine shows the cables at 640×480.
- Untestable (R11): "readable at 640×480" is a judgement of the look; checked by eye on the frame test's picture of the cables, attached to the code PR (Kieron, 21 Dec 2026: agreed).
- AC12 (R12): A core test of the machine check finds an unplugged cable reported as an error and a fully wired machine clean; `make check-machines` exits 0 on the shipped jobs. A test of the part bench report finds a part's cables and their state listed.
- AC13 (R13): A core test loads the first job's machine and finds every cable plugged in correctly; the first job played start to finish with the mouse (`make test-job`) ends in payment within its time limit.
- AC14 (R14): The frame rate measured with `make fps` is 60 or better in the machine view with every cable in place.
- AC15 (R15): A core test finds the cable faults raised only through the owning part's own answer and the power-on checks in their stated order, per rail; review of the diff confirms no outside code inspects a part's fault.

## Open questions

For the product owner. The recommended answers from the intent are used above and need confirming:

1. **How is a cable drawn, and how does it route?** Recommended and used in R11: a simple fixed-length run between its two connectors that follows no physics, readable at 640×480 and named on hover.
2. **What does a missing (unplugged) drive power or ribbon cable do?** Recommended and used in R10: the drive is not found at start-up, with its own start-up line; the machine still starts.
3. **Does the first job's machine arrive wired, and do easy jobs wire it for the player?** Recommended and used in R13: the first job arrives wired; harder levels may arrive unwired, like the mains in 0032.
4. **Which connectors can only go one way round?** The intent says all but P8/P9 and the floppy ribbon; how a wrong orientation is shown on a keyed plug (R5) is not stated, and the spec treats it as a refusal with a reason.

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Front-panel, speaker, keyboard and monitor leads (Kieron, 21 Dec 2026).
- The small job that needs a loose cable (its own change after this one).
- Screw states, heat-sink clips and new tools (the fixings step), measuring a rail with a multimeter (M4), permanent damage (M6), saving a game (M7).
