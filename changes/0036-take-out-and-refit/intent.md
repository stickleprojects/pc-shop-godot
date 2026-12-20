# Intent: Take parts out and refit them

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3

## Problem

The player can see and name every major part, but can take out only the graphics card ([0026](../0026-real-inside/spec.md)). The drive controller card, drives, drive cage, power supply and motherboard cannot be picked up, so the machine cannot be taken apart and put back together, which M3's exit criteria ask for.

In the code, a drop only measures the distance to the one card slot ([`CardDrop.Choose`](../../src/Core/CardCarry.cs)), and two parts of the same model cannot be told apart once moved.

## Proposed outcome

- The player can take out each of the motherboard, power supply, drive cage, hard disk, floppy drive and both cards, turn it on X, Y and Z in the hand view, and refit it, by hand.
- Whatever holds a part in place has to come off first. A refusal shows its reason, and a part cannot be taken out or fitted with the power on, as a card today.
- A part goes only into a slot of its kind.
- A part is still the same part wherever it goes: its faults go with it.
- The first job still plays from ticket to payment, and a machine handed back with a part missing is not accepted.

**The first playable step:** take the drive controller card out and put it back, with its bracket screw, through the general way of doing it that the other parts then use. The later steps add the drives, the cage, the power supply and the motherboard.

## Decided

- Unique ids (Kieron, 17 Dec 2026): "give everything a unique id (we wont expose that to the user, this is for us saving state reliably) to the user its "the chip in slot 1" and "the hdd in drivebay 1" like a normal user".
- A drop asks what kind of slot it is, and a refusal shows its reason (Kieron, 17 Dec 2026). The rule for what fits is already in [`SlotFit`](../../src/Core/SlotFit.cs).
- Which way a slot faces is left alone until a part needs it (Kieron, 17 Dec 2026).
- The hard disk and its cage are already two parts ([0026](../0026-real-inside/spec.md), R2).

## Affected users and systems

- **The player:** every major part comes out and goes back.
- **The game:** the parts' data and slots, carrying and dropping, the parts box, the hand view, the power-on checks and the hand back.

## Constraints

- **Builds on [0032](../0032-case-owns-its-parts/spec.md), after its three steps.** 0032 gives the owners: the case owns its cover, screws and drives, and the motherboard its connectors. This change takes parts out and fits them through those owners, and adds no second record of where a part is or whether it is screwed in.
- Follows ADR [0004](../../docs/adr/0004-parts-model-follows-the-hardware.md) (the model follows the hardware) and [0006](../../docs/adr/0006-build-only-what-adds-value.md) (only what adds value). New code goes where [`docs/project-structure.md`](../../docs/project-structure.md) says. Saving a game is M7.
- Out of scope: cables, screw states, heat-sink clips, new tools, ordering parts, and tools used on a part on the bench (M4).
- 60 fps or better, as M3 asks.

## Open questions

1. **What holds a part, in this change?** Today only the cover and card brackets have screws. *Recommended:* this change adds the screws that really hold the power supply, cage, drives and motherboard, undone with the screwdriver we have, plus "take that off first" for parts in the way. The cables step makes cables hold, and the fixings step adds screw states and clips. Without screws here, a power supply would just lift out.
2. **Do the CPU, memory and fan come out too?** M3's exit criterion does not name them. *Recommended:* no. They stay on their parent; the CPU and memory need tools and rules of their own.
3. **The cage and its disk:** which comes out first? *Recommended:* either. The cage comes out with the disk in it, or the disk comes out of the cage, once its own screws are out.
4. **Where does a removed part go?** *Recommended:* cards and drives to the parts box, as the graphics card does; the cage, power supply and motherboard onto the bench, being too big for it.
5. **What does the machine do with a part missing?** *Recommended:* it behaves as the hardware would (no power supply or motherboard: dead; a missing drive or controller: its start-up line is missing), and hand back answers with the "left undone" replies.
