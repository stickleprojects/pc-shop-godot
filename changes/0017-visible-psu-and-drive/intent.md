# Intent: A power supply and a hard disk you can see inside the case

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0013-visible-psu-and-drive

## Problem

What the player hears and reads doesn't match what is in the case. Kieron noticed it playing the first job on 15 Dec 2026:

- The fan can be heard, but there is no fan or power supply to see inside the open case.
- The start-up text reports "Fixed disk 0 ... 40 MB" and ends at `C:\>`, but there is no disk inside, and the front's drive bays are empty.

The machine's behaviour is also too simple for the faults to come. The power-on checks are one test: a working graphics card, screwed in. So a card that is fitted but not screwed in stops the machine from starting, which a real one wouldn't do. The dead card's effect is decided outside the card, so every new fault would have to be built into the machine. `docs/pc-architecture.md` describes the model Kieron agreed on 16 Dec 2026. This change is its first stage.

## Proposed outcome

**What the player sees**

1. **A power supply with its fan is inside the case,** seen when the cover is off, recognisable and named when hovered. The fan that is heard is this one.
2. **A hard disk is inside the case too,** recognisable and named when hovered. It is the "Fixed disk 0 ... 40 MB" of the start-up text.
3. **Both can only be looked at.** Neither can be removed or opened.
4. **The front has blank covers on its drive bays,** because the hard disk is inside and no floppy drive is fitted.
5. **A repaired machine starts up as it does now:** the start-up text lists the fixed disk and ends at `C:\>`, with one short beep. The player has no new message to make sense of.
6. **The hard disk LED flickers while the start-up reaches the disk,** then goes dark. It stays dark when the checks stop before the disk, as with the dead card, and when the power is off.

**How the machine behaves**

7. **A card that is fitted but not screwed in boots.** Only "Card secure" on the ticket catches the missing screw.
8. **A card that isn't screwed in counts as left undone.** When it is the only thing wrong, the customer says something like "Have you forgotten something?", not "It's still broken!".
9. **Doing up or undoing the bracket screw keeps the last test's result.** Only pulling or fitting a card means the machine has to be tested again. Without this, a player who tests the card and then screws it in would be told that the machine is still broken.
10. **The power-on checks run in a fixed order:** power, CPU, memory, video, drives. A fatal fault stops them at that stage. A dead or missing graphics card stops them at video, with the same blank screen and beeps as now. The drives stage finds the hard disk.
11. **The machine's model has a power supply and a list of drives,** and the first job's list holds one working hard disk.
12. **The dead card's fault belongs to the card.** The data names the fault and the card decides its effect. The machine, the checks and the job see only how the card answers, so a new card fault needs no change to them.

## Affected users and systems

- **Players:** they see the source of the fan's noise, and the start-up text matches the machine.
- **Models (`assets/models/models.blend`, `tools/make_models_blend.py`, the case's `.glb`, `docs/model-data.md`):** the power supply and its fan, the hard disk, and the blank covers.
- **Core (`src/Core`):** the power supply, the drive list, the ordered checks, the card's own fault, what clears a test result, and which replies "Card secure" gets. Tested in xUnit.
- **Godot layer (`src/Game`):** the new parts' names on hover, and the hard disk LED. Tested in engine.
- **Data (`data/first_job.json`, `docs/shop-data.md`):** the hard disk and the card's fault.
- **Existing tests:** those that expect no boot from an unscrewed card, a retest after its screw is touched, or a hard disk LED that is always dark.
- **Documents:** the README's account of the first job and of the models, and `docs/pc-architecture.md`, which is added with this intent.

## Constraints

- **The parts are our own generic design,** recognisable at 640×480, with no brands.
- **The card, its slot and its screw must stay easy to see and reach** with the power supply and the hard disk in the case.
- **The fan sounds as it does now:** same volumes, cover on and off.
- **A first-time player must still be able to finish in under 5 minutes** (M2's exit criterion).
- **Causes stay hidden.** The player sees symptoms, never the name of the fault.
- **Left out, for later changes:** a machine without a drive, and its "No system disk" message; floppy drives; the drive controller and all cables; removing the power supply or the hard disk; a sound for the disk; power per rail, overloads and shorts; CPU and memory as parts (their checks always pass for now); any new fault, including a dead fan or disk; starting an operating system.
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

None. Kieron settled the scope, the bracket screw and the LED on 16 Dec 2026. He first chose a machine with no drives that ends at "No system disk", then replaced that the same day with a hard disk that is fitted and named but can't be removed, so that the player needs no explanation of a message that looks like a failure.
