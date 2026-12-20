# Spec: Take parts out and refit them

Intent: ./intent.md

## Summary

The player can take out the case, motherboard, power supply, drive cage, hard disk, floppy drive and both cards (the graphics card and the drive controller card), turn each on X, Y and Z in the hand view, and refit it, by hand. Every removed part goes into the parts bin, shown as a list. The player takes a part from the list into the hand view and places it in the slot they choose, so a whole machine can be rebuilt from the bin onto an empty desk. Hints for beginners have a level from 1 to 10. A part comes out only once whatever holds it has come off, and goes in only with the power off and into a slot of its kind; a refusal shows its reason. Every part has a unique id the player never sees, which carries its faults wherever it goes, so two parts of one model stay distinct. The case, the motherboard and the other owners from [0032](../0032-case-owns-its-parts/spec.md) record where a part is and what holds it; this change adds no second record. The first job still plays from ticket to payment, and a machine handed back with a part missing is not accepted. The first playable step takes the drive controller card out and puts it back, with its bracket screw, through the general mechanism the other parts then use. The later steps add the drives, the cage, the power supply and the motherboard.

The product owner's answers to the intent's open questions, and his design for the parts bin and the hints, are under *Product owner decisions*.

## Requirements

- R1. Every part has a unique id, never shown to the player. The player sees a part by its place and kind ("the card in slot 1", "the hard disk in drive bay 1"), not by its id.
- R2. A part keeps its faults, and is the same part, wherever it is moved. Two parts of the same model are told apart by their ids.
- R3. A drop asks what kind of slot the target is and fits the part only into a slot of its kind, using the rule in `SlotFit`. A part dropped on a slot of another kind is refused, and the refusal shows its reason.
- R4. The player can take out, and refit, each of the case, motherboard, power supply, drive cage, hard disk, floppy drive, graphics card and drive controller card, by hand.
- R5. A part cannot be taken out until whatever holds it has come off. A part held by a screw needs that screw undone with the screwdriver; a part held by another part in the way needs that part taken off first. A refusal shows its reason.
- R6. This change adds the screws that really hold the power supply, drive cage, drives and motherboard, so each of them is held until its screws are undone, and refitted by doing the screws up again.
- R7. A part cannot be taken out, or fitted, with the power on. A refusal shows its reason.
- R8. The player can turn a part on X, Y and Z in the hand view before refitting it.
- R9. The drive cage can come out with the hard disk still in it, or the hard disk can come out of the cage first once its own screws are out.
- R10. Every removed part goes into the parts bin, whatever its size (the case, power supply and motherboard included). The bin holds many parts at once.
- R11. The CPU, memory and fan do not come out; they stay on their parent.
- R12. The machine behaves as the hardware would with a part missing: with no power supply or no motherboard it is dead; with a drive or the drive controller card missing, its start-up line for that part is missing.
- R13. Handing back a machine with a part missing or not fitted is refused with the existing "left undone" replies.
- R14. The place of a part and what holds it are recorded only by the owners from 0032 (the case for its cover, screws and drives; the motherboard for its connectors). No second record of where a part is, or whether it is screwed in, is added.
- R15. The first job still plays from ticket to payment with the mouse, and the game keeps 60 fps or better.
- R16. The parts bin is a list panel, like the stock and ticket panels. Each row names a part by what it is and where it came from ("hard disk (was in drive bay 1)"); loose screws are one row with a count.
- R17. The player takes a part from the bin's list into the hand view, can turn it there, then carries it to the machine and places it, by hand, in the slot they choose. Nothing fits a part by itself. A slot of the wrong kind, or one that is blocked, refuses it with its reason (R3, R5).
- R18. The empty desk is a slot for a case: with everything out, the player puts the case on the desk first and rebuilds the machine from the bin.
- R19. Hints for beginners, each with the lowest hint level at which it shows: the slots the held part can go in light up; the bin's list puts parts that fit somewhere now first and greys out those that cannot go in yet; hovering an empty slot filters the bin's list to the parts that fit it. Refusal reasons always show, at every level.
- R20. The hint level is a number from 1 to 10, where 10 is the most help, and defaults to 10. It is a field of the career's settings record (a typed config record, ADR 0006), read for now from a small settings file in `data/`; no settings screen or New game screen in this change. (Note, not a requirement here: the career is where the level will live; the player will choose it at New game, and a save (M7) will keep it with the career. A profile is the person playing; a career is one playthrough. Kieron, 20 Dec 2026: "profile and career"; "player chooses 'new game / hard level' we should store the hint level in there".)
- R21. A job file can start with the machine taken apart: every part in the bin and the desk empty.

## Acceptance criteria

- AC1 (R1): A core test creates two parts of the same model and finds their ids different; a test of the text the player sees for a part shows its place and kind and contains neither id.
- AC2 (R2): A core test gives a part a fault, moves it out of one slot and into another, and finds the same id and the same fault; two parts of the same model moved in turn each keep their own fault.
- AC3 (R3): A core test asks `SlotFit` for each kind of part against each kind of slot and finds a fit only for the matching kind. A drop of a card on a drive bay is refused and the refusal text names the reason, shown through the UI in an in-engine test.
- AC4 (R4): In engine, with the mouse, the drive controller card is taken out and put back (first step). Later steps do the same for the hard disk, floppy drive, drive cage, power supply and motherboard, and the graphics card as today, and the case: taken off and put back on the desk with the mouse, ending with the case on the desk and the machine as before. Each ends with the part in its slot and the machine as before.
- AC5 (R5): A core test shows each held part refused while its screw is in or the part in the way is still there, with a reason, and taken out once they are off. In engine, the drive controller card's bracket screw is undone with the screwdriver before the card comes out.
- AC6 (R6): A core test shows that the power supply, drive cage, each drive and the motherboard each have screws, are held while any is in, and are free once all are undone; doing them up holds the part again. A test of the shipped parts data finds those screws.
- AC7 (R7): A core test shows taking out and fitting each part refused with the power on, with a reason, and allowed with it off. In engine, the refusal is shown on screen for the card.
- AC8 (R8): In engine, a part in the hand view turns on X, Y and Z with the mouse, and the part's turn is kept when it is dropped back into its slot.
- AC9 (R9): A core test takes the cage out with its disk in it, and refits it; a second test takes the disk out of the cage first (its screws out), then the cage, and refits both. Both leave the disk fitted in the cage when done.
- AC10 (R10): In engine, a removed card, drive, cage, power supply, motherboard and case each appear in the parts bin; with several parts removed, all are in the bin at once.
- AC11 (R11): A core test finds the CPU, memory and fan refused for take-out, with a reason, and still on their parent.
- AC12 (R12): A core test of the machine with the power supply removed, then with the motherboard removed, finds it dead; with a drive removed, then with the controller card removed, finds the start-up line for that part missing and the others unchanged.
- AC13 (R13): A core test hands back a machine with each part missing, in turn, and finds it not accepted with the "left undone" reply for that part; and with each part in its slot but not held (its screws undone), in turn, finds it not accepted with the "left undone" reply for that part; with all parts fitted it is accepted.
- AC14 (R14): A core test, and review of the diff, find that no new record of a part's place or screw state exists outside the 0032 owners: a part's place and held state are read from the case and the motherboard.
- AC15 (R15): The first job played start to finish with the mouse (`make test-job`) ends in payment within its time limit, and the frame rate measured with `make fps` is 60 or better in the machine view.
- AC16 (R1, R2): A test of the saved shape of a part (not a save file, saving a game is M7) finds its id and faults round-trip without change.
- AC17 (R16): A core test of the bin's list finds one row per part, named by kind and the place it came from, and one counted row for loose screws; in engine, the panel shows those rows.
- AC18 (R17): In engine, with the mouse, a part is taken from the bin's list into the hand view, turned, carried to the machine and dropped on a slot of its kind, and is fitted there; dropped on a slot of another kind or a blocked one, it is refused with its reason and stays in hand. A core test finds no call path that fits a part without the player's drop.
- AC19 (R18): A core test starts with an empty desk and every part in the bin, fits the case to the desk, then the rest in a valid order, and ends with a machine that passes the machine check and boots; fitting any other part before the case is refused with a reason.
- AC20 (R19, R20): A core test of each hint at levels 1 to 10 finds it given only at or above its own level; at level 1 none is given and refusal reasons still are. In engine, at level 10 the held part's slots light up and the bin's list is sorted and greyed, and hovering an empty slot filters it.
- AC21 (R20): A core test reads the settings file into the career settings record, defaults to 10 when no level is given, and refuses a level outside 1 to 10 with a message naming the key; the record written and read back is unchanged.
- AC22 (R21): A job file that starts taken apart loads with the desk empty and every part of its machine in the bin, and the in-engine test of AC19's rebuild starts from it.

## Open questions

None open.

## Product owner decisions

Kieron, 20 Dec 2026, in the PO terminal. Answers to the intent's questions were picked from options; the parts-bin and hint design is his typed words:
1. **What holds a part:** this change adds the real screws on the power supply, cage, drives and motherboard, plus "take that off first"; screw states and clips come with the fixings change. (R5, R6)
2. **CPU, memory and fan** stay on their parent. (R11)
3. **Cage and disk** come out in either order. (R9)
4. **Where a removed part goes:** "they go into a parts bin (maybe a bigger one than now, but in essence they go into the parts bin), we need to allow multiple thinngs in the bin and a way of choosing them". (R10, R16)
5. **A part missing:** as the hardware would; hand back gives the "left undone" replies. AC13 also covers a part in its slot with its screws undone (the review's finding on R13). (R12, R13)
6. **The bin and rebuilding:** "the bin is treated like a box of parts, so we show a list of the things and the player can take something out and look at it in hand, it needs to support the usecase of 'ive taken everything out of the machine, including even the case, and i need to reassemble the whole thing from the bin'". (R4, R16 to R18, R21)
7. **No automatic fitting:** "you have to choose where to fit it - its part of the puzzle of the game"; "highlight is fine but it doesnt jsut auto slot it into the right place". (R17, R19)
8. **Hints:** "keep both as hints, they are good ideas for beginners"; "make it a setting not just on/off, make it a gradient ... my feeling is 1-10 and we add the bands over the top with a config"; "10 is most help, default 10 for the time being"; the level lives in a settings file for now (picked from options), and "hint level is in theory linked to this player rather than per-install", then "player chooses 'new game / hard level' we should store the hint level in there": the career. (R19, R20)

## Policy concerns

None. Checked `sdlc-security-policy`: the change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Cables, screw states, heat-sink clips, new tools, ordering parts, and tools used on a part on the bench (M4).
- Which way a slot faces, until a part needs it.
- Saving a game (M7); AC16 only checks that a part's id and faults can be written and read back.
- Taking out the CPU, memory and fan (R11).
- Named hint bands (easy, novice, expert) over the 1 to 10 level: a later milestone (Kieron, 20 Dec 2026: "lets leave easy/novice/expert/etc for a later milestone").
- A settings screen for the hint level (R20 reads it from a file).
