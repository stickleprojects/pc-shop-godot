# Spec: Take parts out and refit them

Intent: ./intent.md

## Summary

The player can take out the motherboard, power supply, drive cage, hard disk, floppy drive and both cards (the graphics card and the drive controller card), turn each on X, Y and Z in the hand view, and refit it, by hand. A part comes out only once whatever holds it has come off, and goes in only with the power off and into a slot of its kind; a refusal shows its reason. Every part has a unique id the player never sees, which carries its faults wherever it goes, so two parts of one model stay distinct. The case, the motherboard and the other owners from [0032](../0032-case-owns-its-parts/spec.md) record where a part is and what holds it; this change adds no second record. The first job still plays from ticket to payment, and a machine handed back with a part missing is not accepted. The first playable step takes the drive controller card out and puts it back, with its bracket screw, through the general mechanism the other parts then use. The later steps add the drives, the cage, the power supply and the motherboard.

This spec assumes the recommended answer to each open question below; each is listed again under *Open questions* for the product owner to confirm or change.

## Requirements

- R1. Every part has a unique id, never shown to the player. The player sees a part by its place and kind ("the card in slot 1", "the hard disk in drive bay 1"), not by its id.
- R2. A part keeps its faults, and is the same part, wherever it is moved. Two parts of the same model are told apart by their ids.
- R3. A drop asks what kind of slot the target is and fits the part only into a slot of its kind, using the rule in `SlotFit`. A part dropped on a slot of another kind is refused, and the refusal shows its reason.
- R4. The player can take out, and refit, each of the motherboard, power supply, drive cage, hard disk, floppy drive, graphics card and drive controller card, by hand.
- R5. A part cannot be taken out until whatever holds it has come off. A part held by a screw needs that screw undone with the screwdriver; a part held by another part in the way needs that part taken off first. A refusal shows its reason.
- R6. This change adds the screws that really hold the power supply, drive cage, drives and motherboard, so each of them is held until its screws are undone, and refitted by doing the screws up again.
- R7. A part cannot be taken out, or fitted, with the power on. A refusal shows its reason.
- R8. The player can turn a part on X, Y and Z in the hand view before refitting it.
- R9. The drive cage can come out with the hard disk still in it, or the hard disk can come out of the cage first once its own screws are out.
- R10. A removed card or drive goes to the parts box. A removed drive cage, power supply or motherboard goes onto the bench.
- R11. The CPU, memory and fan do not come out; they stay on their parent.
- R12. The machine behaves as the hardware would with a part missing: with no power supply or no motherboard it is dead; with a drive or the drive controller card missing, its start-up line for that part is missing.
- R13. Handing back a machine with a part missing or not fitted is refused with the existing "left undone" replies.
- R14. The place of a part and what holds it are recorded only by the owners from 0032 (the case for its cover, screws and drives; the motherboard for its connectors). No second record of where a part is, or whether it is screwed in, is added.
- R15. The first job still plays from ticket to payment with the mouse, and the game keeps 60 fps or better.

## Acceptance criteria

- AC1 (R1): A core test creates two parts of the same model and finds their ids different; a test of the text the player sees for a part shows its place and kind and contains neither id.
- AC2 (R2): A core test gives a part a fault, moves it out of one slot and into another, and finds the same id and the same fault; two parts of the same model moved in turn each keep their own fault.
- AC3 (R3): A core test asks `SlotFit` for each kind of part against each kind of slot and finds a fit only for the matching kind. A drop of a card on a drive bay is refused and the refusal text names the reason, shown through the UI in an in-engine test.
- AC4 (R4): In engine, with the mouse, the drive controller card is taken out and put back (first step). Later steps do the same for the hard disk, floppy drive, drive cage, power supply and motherboard, and the graphics card as today. Each ends with the part in its slot and the machine as before.
- AC5 (R5): A core test shows each held part refused while its screw is in or the part in the way is still there, with a reason, and taken out once they are off. In engine, the drive controller card's bracket screw is undone with the screwdriver before the card comes out.
- AC6 (R6): A core test shows that the power supply, drive cage, each drive and the motherboard each have screws, are held while any is in, and are free once all are undone; doing them up holds the part again. A test of the shipped parts data finds those screws.
- AC7 (R7): A core test shows taking out and fitting each part refused with the power on, with a reason, and allowed with it off. In engine, the refusal is shown on screen for the card.
- AC8 (R8): In engine, a part in the hand view turns on X, Y and Z with the mouse, and the part's turn is kept when it is dropped back into its slot.
- AC9 (R9): A core test takes the cage out with its disk in it, and refits it; a second test takes the disk out of the cage first (its screws out), then the cage, and refits both. Both leave the disk fitted in the cage when done.
- AC10 (R10): In engine, a removed card and a removed drive appear in the parts box, and a removed cage, power supply and motherboard appear on the bench.
- AC11 (R11): A core test finds the CPU, memory and fan refused for take-out, with a reason, and still on their parent.
- AC12 (R12): A core test of the machine with the power supply removed, then with the motherboard removed, finds it dead; with a drive removed, then with the controller card removed, finds the start-up line for that part missing and the others unchanged.
- AC13 (R13): A core test hands back a machine with each part missing, in turn, and finds it not accepted with the "left undone" reply for that part; with all parts fitted it is accepted.
- AC14 (R14): A core test, and review of the diff, find that no new record of a part's place or screw state exists outside the 0032 owners: a part's place and held state are read from the case and the motherboard.
- AC15 (R15): The first job played start to finish with the mouse (`make test-job`) ends in payment within its time limit, and the frame rate measured with `make fps` is 60 or better in the machine view.
- AC16 (R1, R2): A test of the saved shape of a part (not a save file, saving a game is M7) finds its id and faults round-trip without change.

## Open questions

For the product owner. The spec assumes the recommended answer to each; none is decided here.

1. **What holds a part, in this change?** Recommended: this change adds the screws that really hold the power supply, cage, drives and motherboard, undone with the existing screwdriver, plus "take that off first" for parts in the way. Cables, screw states and clips come later. (R5, R6)
2. **Do the CPU, memory and fan come out too?** Recommended: no. (R11)
3. **The cage and its disk: which comes out first?** Recommended: either. (R9)
4. **Where does a removed part go?** Recommended: cards and drives to the parts box; cage, power supply and motherboard onto the bench. (R10)
5. **What does the machine do with a part missing?** Recommended: as the hardware would, and hand back answers with the "left undone" replies. (R12, R13)

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Cables, screw states, heat-sink clips, new tools, ordering parts, and tools used on a part on the bench (M4).
- Which way a slot faces, until a part needs it.
- Saving a game (M7); AC16 only checks that a part's id and faults can be written and read back.
- Taking out the CPU, memory and fan (R11).
