# Intent: Cables

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3

## Problem

The inside of the machine is real, but nothing is wired. A fitted part counts as connected ([`docs/pc-architecture.md`](../../docs/pc-architecture.md), *connection state*), so the power supply, the board and the drives work without a single cable, and the player never plugs one in. M3's scope asks for "cables and connectors that fit only one way round, except where the real ones didn't (AT P8/P9, floppy cables)" ([roadmap](../../docs/roadmap.md)), and its exit criteria for cables that, plugged in wrongly, give a symptom that clears when they are put right.

## Proposed outcome

- **The cables are in the machine:** the P8 and P9 board power leads, the drive power leads, the floppy ribbon and the hard disk ribbon. Each plugs into a connector on a part, and a part whose cable is missing is not connected.
- **Handled by hand, in the machine:** the player clicks one end of a cable, then a connector, to plug it in, and clicks a plug to unplug it. Cables are not taken into the hand view.
- **Every cable fits only one way round, except P8/P9 and the floppy ribbon,** which can go on wrongly, as the real ones could.
- **A wrong way gives a symptom, and putting it right clears it. Nothing breaks for good** (permanent damage is M6, [adjustment 0014](../../docs/roadmap/adjustments/0014-agree-m3-scope.md)):
  - P8 and P9 swapped: the machine does not start (no fans, no POST) until they are put right.
  - Floppy ribbon the wrong way round: the machine starts, but the floppy drive's light stays on and the drive is not found.
- **The board has its own power rails** (Kieron, 17 Dec 2026: "add the board power rails with the cables change"). The board receives the rails from P8/P9 and passes them to its slots, so a board with no power starves what sits on it while the drives still spin.
- **The first job still plays from ticket to payment,** with its machine already wired.

## Amendment, 21 Dec 2026 (Kieron, after the first playtest failed)

Kieron, 21 Dec 2026: "we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them"

A cable is **connected or removed, never held or loose** (Kieron, 21 Dec 2026). A click on a plugged cable removes the whole cable at once: it vanishes and the part it served is then not connected. A click on an empty connector makes the cable that belongs there appear, plugged in at every end. Nothing is held, dropped or left floating, and there is nothing for the player to get wrong in how a cable goes in (no wrong-way mistakes, no swapped P8 and P9).

- **Kept:** the cables and their connectors; the board's rails, now with a base requirement that both P8 and P9 are in (Kieron: "I'm fine for us to add a base requirement on the mobo to have both rails powered"): with either out the machine is dead, black monitor, no POST text, no beeps, the supply's fan still spinning; separate Berg (floppy) and Molex (hard disk) connector kinds ("split them into separate kinds"), a connector takes its own cable only; off-white ribbons; the routing of plugged cables; no cable through a part or the case; the fixed supply ends; nothing changes with the power on.
- **Dropped:** holding a plug, dropping it, floating ends, the "Holding" line and the drop messages, and the wrong-way symptoms above (they were already a future enhancement).

## Decided

- Cables in: power (P8/P9, drive power leads) and the drive ribbons (floppy, hard disk). The front-panel, speaker, keyboard and monitor leads are left for later (Kieron, 21 Dec 2026).
- The wrong-way symptoms above (Kieron, 21 Dec 2026).
- Cables stay in the machine and are plugged by click, plug then connector (Kieron, 21 Dec 2026).
- The small job that needs a loose cable ([adjustment 0014](../../docs/roadmap/adjustments/0014-agree-m3-scope.md)) is its own small change after this one (Kieron, 21 Dec 2026).
- Fault logic stays inside the part, power is per rail, and the checks are ordered ([`docs/pc-architecture.md`](../../docs/pc-architecture.md)).

## Affected users and systems

- **The player:** has to wire a machine put together by hand, and meets the P8/P9 and floppy-ribbon mistakes.
- **The game:** the parts' connectors and their data, the board's rails, the power-on checks, the machine check ([0027](../0027-machine-validator/spec.md)) and the part bench ([0028](../0028-part-test-bench/spec.md)).

## Constraints

- **Builds on [0032](../0032-case-owns-its-parts/spec.md)** (the case owns its parts; the mains cable is already worked by hand and runs into the bench) **and [0036](../0036-take-out-and-refit/spec.md)** (taking parts out and refitting). Cables make a part hold and connect on top of what they give; no second record of what is fitted where.
- Follows ADR [0004](../../docs/adr/0004-parts-model-follows-the-hardware.md) and [0006](../../docs/adr/0006-build-only-what-adds-value.md). New code goes where [`docs/project-structure.md`](../../docs/project-structure.md) says.
- Out of scope: screw states, heat-sink clips and new tools (the fixings step), measuring a rail with a multimeter (M4), permanent damage (M6), saving a game (M7).
- 60 fps or better, as M3 asks.

## Open questions

1. **How is a cable drawn, and how does it route?** *Recommended:* a simple fixed-length run between its two connectors that follows no physics, readable at 640×480 and named on hover; the spec settles the look.
2. **What does a missing (unplugged) drive power or ribbon cable do?** *Recommended:* the drive is not found at start-up, with its own start-up line; the machine still starts.
3. **Does the first job's machine arrive wired, and do easy jobs wire it for the player?** *Recommended:* the first job arrives wired; harder levels may arrive unwired, like the mains in 0032.
