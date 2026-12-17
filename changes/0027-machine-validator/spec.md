# Spec: A machine that can check itself

Intent: ./intent.md

## Summary

A machine, a tree of parts (case, motherboard, card and so on), can be asked whether it is put together properly. It answers with a list of problems, empty when valid. Each part checks itself and asks the parts fitted in it to do the same. Each problem names the part and says what is wrong. The check finds parts that can't go in their slot, slots that overlap or face each other, fitted parts that collide, and power rails that are overdrawn. Power is added up for the whole machine and compared with the supply at the level holding both supply and drives. A part that is bigger than standard but fits, or a case that is tight, gets a note and not a problem. Only lasting facts are stored on a part; everything else is worked out when asked. One command checks the machines of the shipped jobs (and optionally a job and parts from an outside folder) and is part of `make check`. The rules live in `src/Core`, tested in xUnit. Sizes come from the committed `.glb` models.

## Requirements

- R1. A machine can be asked whether it is put together properly, and answers with a list of problems; an empty list means it is valid.
- R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not. A part may hold pieces in its parent's folder, checked like parts.
- R3. Each problem names the part and says what is wrong, in words that tell whoever made the part or the job what to fix.
- R4. A part that can't physically go in its slot is reported as a problem: it is the wrong type for the slot, or it is larger than the opening of the slot's type in a measurement that has to match. A part that is itself too small for a slot it says it has is reported too, such as a 1-inch cage that takes 5.25-inch drives. Each type of slot names, as data, the measurements that have to match. A 5.25-inch drive bay fixes the width, and leaves the height and the depth free. An ISA slot fixes only its connector, which the type covers, so a card's length is free. Whether a part runs into anything is R6's job.
- R5. Slots of one part whose openings overlap, or that face each other so that they cannot be used, are reported as problems.
- R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot. A part's box is its model without its pieces; each piece is a box of its own.
- R7. On each power rail, parts that together draw more than the supply gives are reported. Each part answers with its own draw plus that of the parts in it, and the total is compared with the supply at the level that holds both the supply and the drives (drives take power from the supply, not from the motherboard).
- R8. A part stores only lasting facts (such as a dead chip). Problems that depend on conditions (power, room) are never stored: the part is told its conditions and works out its problems when asked, so that fitting a bigger supply and asking again leaves the problem out of the list.
- R9. Valid does not mean working: a machine with a dead graphics card but put together properly is valid.
- R10. Some things are worth telling whoever made the part or the case, and are not wrong: a part that is larger than the standard size for its type of slot but fits (a double-length graphics card in a roomy case), and a part whose slot has no room for a standard-size part (a case too tight for a standard power supply), and a part that sticks out of the case. The answer gives these as notes, apart from the problems. Notes never make a machine invalid. The standard size for each type of slot is data. A part that sticks out of the case is only a note because parts are compared as simple boxes, which can't tell a hole in a wall from the wall, and some parts are meant to come out through one (the power supply's mains inlet, a card's bracket). The hard disk with its cage, which is as wide as its bay and reaches down through the empty lower one, gets such a note and needs no exception.
- R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand. A piece's box and place come from its node in the parent's model.
- R12. One command checks the machines of the jobs we ship, and any problem is an error (non-zero exit). Notes are printed and do not fail it. It is part of `make check`. It can also check a job and parts from a folder outside the game.
- R13. A new kind of problem can be added without changing the existing checks or the part types that do not take part in it.
- R14. The rules are in `src/Core`, using only Godot's value types, so the game can use them without a second copy.
- R15. The README, `docs/model-data.md` and `CLAUDE.md` describe the command, and `docs/pc-architecture.md` states the rule of R8.

## Acceptance criteria

- AC1 (R1): A core test asks a well-formed machine (case, motherboard, card, supply, drive) for its problems and gets an empty list; a machine with one deliberate problem gets a non-empty list.
- AC2 (R2): A core test with a problem placed three levels down (a card on a motherboard in a case) finds it when the case is asked, and a part with a problem that is in no machine is not reported.
- AC3 (R3): A core test checks that each problem produced by AC4 to AC9 carries the name of the part and a message that says what is wrong, and the message names the thing to change (the part, the slot or rail, and the size or amount found against the limit allowed), checked against the expected text for each kind of problem.
- AC4 (R4): Core tests show that a drive wider than its bay's opening is reported, with the width found and the width allowed; that a drive exactly as wide is not; that a drive taller or deeper than the bay, and a double-length ISA card, are not reported by this check; that a 1-inch cage with a 5.25-inch slot is reported; and that a part of the wrong type for its slot is reported. The measurements that have to match are read from a data file, tested by changing the data.
- AC5 (R5): Core tests show that two slots of one part whose openings overlap are reported, that two slots facing each other so that they cannot be used are reported (including a case of nine mutually facing slots), that two slots whose openings are apart but whose standard-size parts would overlap give a note and no problem, and that a correctly laid out part reports nothing.
- AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision. A double-length card that reaches the drive cage is reported, and the same card in a case with room for it is not. The board's plate does not collide with a supply standing over the slot's level; a card in the ISA slot is held by the piece.
- AC7 (R7): Core tests show that a machine drawing more than its supply gives on a rail is reported on that rail; that a machine within the supply is not; that draw is the part's own plus that of the parts in it; and that drives are summed against the supply, not the motherboard.
- AC8 (R8): A core test asks a machine with an overdrawn supply, fits a bigger supply, asks again, and the power problem is gone, with no stored problem state on the parts. A dead chip stays stored on its part until the part is replaced, and is never in the list.
- AC9 (R9): A core test shows that a machine with a dead graphics card but otherwise properly put together returns an empty list.
- AC10 (R10): Core tests show that a double-length card that fits gives a note and no problem; that a case whose power supply slot has no room for a standard one, because it would run into another fitted part or stick out of the case, gives a note and no problem; that a fitted part that sticks out of the case gives a note that says by how much, and no problem; that a machine with only notes is valid; that the standard size for each type of slot is read from a data file, so that changing the data changes which parts get a note; and that the hard disk with its cage, fitted in the upper bay, gives a note and no problem, while a second drive in the lower bay is reported as running into it.
- AC11 (R11): A core test, with no Blender, reads the sizes from the committed `.glb` files and they equal the sizes the checks use; no size is written by hand in the part data.
- AC12 (R12): Running the command on the shipped jobs exits 0 and prints the hard disk's note of AC10; running it on a job with a deliberate problem exits non-zero and prints the problem; running it on a job and parts in a folder outside the game checks them; and `make check` runs it.
- AC13 (R13): A core test adds a new kind of problem (a test-only check) without editing the existing checks, the new problem appears in the list, and the part types that do not take part (for example the case) are not changed in that test.
- AC14 (R14): The build passes the analyzer rule PCS0005 and `GodotAllowlistTests`, and the check is in `src/Core` with `make coverage` exiting 0 (90% lines, 80% branches), and no rule of the check is written outside `src/Core`.
- AC15 (R15): A core test or `make check-docs` finds the command in the README, `docs/model-data.md` and `CLAUDE.md`, and the rule of R8 in `docs/pc-architecture.md`.
- AC16 (R2, R6, R11): Core tests show that a part's `pieces` are read from its `part.json` (a piece's node, name and slots, with `removable` false) and its slots are in the part's list of slots too; and that the catalogue refuses, with the part's id and the key named, a piece whose node is missing from the part's model, a point named twice (in one piece, in two pieces, or in both `slots` and a piece), a `removable` that is true (the error says it is not supported yet) or missing, and an unknown key.

## Policy concerns

None. `sdlc-security-policy` is a placeholder; the change handles no user data, credentials or network, and the command reads only local files and folders given to it.

## Out of scope

Per the intent, left for later changes:

- Showing any of this to the player, and refusing a part that has no room (refitting).
- What too little power does to a running machine, and a job that is overloaded on purpose (M4).
- IRQ and DMA clashes, and a job that has one on purpose (M5). The next known kind of problem is two cards on the same IRQ; this change only has to make adding it possible (R13).
- Highlighting a part that has a problem (0025 gives the means).
- Loading add-on libraries in the game.
- An error when a part goes through a wall of the case. Nothing may go through a wall, though coming out through a hole is fine (Kieron, 17 Dec 2026). It needs the walls and their holes, not simple boxes, so it is deferred. Until then, whoever makes a part or a machine acts on R10's note, and during play the game's own collisions have to stop it, which comes with refitting.
- Any workflow change.
- Splitting the cage from the hard disk (0026).

## Open questions

None. The intent records that Kieron settled them on 17 Dec 2026.

**Changed after the intent was accepted (Kieron, 17 Dec 2026).** The intent reports any part that is bigger than the standard size for its slot, and lists the hard disk with its cage as a known exception. Kieron replaced both: a double-length graphics card is a real part and must not fail, and the standard sizes are about the room a case leaves. "The only real enforceable error is an isa card that wont fit an isa slot, or a 1" cage with 5.25" drives in it." He agreed that a tight case is only a note, and that a drive may be taller than its bay when the space next to it is empty. On parts that go through a wall of the case, he said: "we can defer this for now if its too large, and ensure we create valid pcs and rely on in-game colliders to prevent someone breaking this rule during play". R4, R5, R10 and their criteria say this, and they replace the intent where the two differ.
