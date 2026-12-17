# Spec: A machine that can check itself

Intent: ./intent.md

## Summary

A machine, a tree of parts (case, motherboard, card and so on), can be asked whether it is put together properly. It answers with a list of problems, empty when valid. Each part checks itself and asks the parts fitted in it to do the same. Each problem names the part and says what is wrong. The check finds oversize parts, slots that overlap or face each other, fitted parts that collide, and power rails that are overdrawn. Power is added up for the whole machine and compared with the supply at the level holding both supply and drives. Only lasting facts are stored on a part; everything else is worked out when asked. One command checks the machines of the shipped jobs (and optionally a job and parts from an outside folder) and is part of `make check`. The rules live in `src/Core`, tested in xUnit. Sizes come from the committed `.glb` models.

## Requirements

- R1. A machine can be asked whether it is put together properly, and answers with a list of problems; an empty list means it is valid.
- R2. Each part checks itself and asks the parts fitted in it to do the same, down the whole tree. Only the parts put together in a machine are checked; a part in no machine is not.
- R3. Each problem names the part and says what is wrong, in words that tell whoever made the part or the job what to fix.
- R4. A part that is bigger than the standard size for its type of slot is reported. The standard size for each type of slot is data.
- R5. Slots of one part that overlap, or that face each other so that they cannot be used, are reported.
- R6. Fitted parts that run into each other are reported, including a part stacked on another part (a chip and its heat sink) and parts on different branches of the tree (a long card and the drive cage). Parts are compared as simple boxes (an L-shaped part counts as a full box), with an allowance for parts that touch and for the depth a part is meant to sit in its slot.
- R7. On each power rail, parts that together draw more than the supply gives are reported. Each part answers with its own draw plus that of the parts in it, and the total is compared with the supply at the level that holds both the supply and the drives (drives take power from the supply, not from the motherboard).
- R8. A part stores only lasting facts (such as a dead chip). Problems that depend on conditions (power, room) are never stored: the part is told its conditions and works out its problems when asked, so that fitting a bigger supply and asking again leaves the problem out of the list.
- R9. Valid does not mean working: a machine with a dead graphics card but put together properly is valid.
- R10. The hard disk with its cage, which reaches down through the empty lower drive bay, is a known exception to the size check (R4), and to no other check. It is listed with its reason and shown each time the check runs.
- R11. Part sizes checked are the models' own, read from the committed `.glb` files, not written by hand.
- R12. One command checks the machines of the jobs we ship, and any problem is an error (non-zero exit). It is part of `make check`. It can also check a job and parts from a folder outside the game.
- R13. A new kind of problem can be added without changing the existing checks or the part types that do not take part in it.
- R14. The rules are in `src/Core`, using only Godot's value types, so the game can use them without a second copy.
- R15. The README, `docs/model-data.md` and `CLAUDE.md` describe the command, and `docs/pc-architecture.md` states the rule of R8.

## Acceptance criteria

- AC1 (R1): A core test asks a well-formed machine (case, motherboard, card, supply, drive) for its problems and gets an empty list; a machine with one deliberate problem gets a non-empty list.
- AC2 (R2): A core test with a problem placed three levels down (a card on a motherboard in a case) finds it when the case is asked, and a part with a problem that is in no machine is not reported.
- AC3 (R3): A core test checks that each problem produced by AC4 to AC9 carries the name of the part and a message that says what is wrong, and the message names the thing to change (the part, the slot or rail, and the size or amount found against the limit allowed), checked against the expected text for each kind of problem.
- AC4 (R4): A core test with a part larger than its slot type's standard size reports it, and a part exactly at the size reports nothing. The standard sizes are read from a data file, tested by changing the data.
- AC5 (R5): Core tests show that two overlapping slots of one part are reported, that two slots facing each other so that they cannot be used are reported (including a case of nine mutually facing slots), and that a correctly laid out part reports nothing.
- AC6 (R6): Core tests show that colliding boxes are reported for a stacked part, for parts on different branches, and that boxes which only touch, or overlap by no more than the sit-in-slot depth, are not; and a part placed in the empty corner of the box of an L-shaped part is reported as a collision.
- AC7 (R7): Core tests show that a machine drawing more than its supply gives on a rail is reported on that rail; that a machine within the supply is not; that draw is the part's own plus that of the parts in it; and that drives are summed against the supply, not the motherboard.
- AC8 (R8): A core test asks a machine with an overdrawn supply, fits a bigger supply, asks again, and the power problem is gone, with no stored problem state on the parts. A dead chip stays stored on its part until the part is replaced, and is never in the list.
- AC9 (R9): A core test shows that a machine with a dead graphics card but otherwise properly put together returns an empty list.
- AC10 (R10): A core test shows the hard disk with its cage, fitted in the upper bay, is not reported as too big, and the command's output lists the exception with its reason; a second drive in the lower bay is still reported as running into it.
- AC11 (R11): A core test, with no Blender, reads the sizes from the committed `.glb` files and they equal the sizes the checks use; no size is written by hand in the part data.
- AC12 (R12): Running the command on the shipped jobs exits 0 and prints the exception of AC10; running it on a job with a deliberate problem exits non-zero and prints the problem; running it on a job and parts in a folder outside the game checks them; and `make check` runs it.
- AC13 (R13): A core test adds a new kind of problem (a test-only check) without editing the existing checks, the new problem appears in the list, and the part types that do not take part (for example the case) are not changed in that test.
- AC14 (R14): The build passes the analyzer rule PCS0005 and `GodotAllowlistTests`, and the check is in `src/Core` with `make coverage` exiting 0 (90% lines, 80% branches), and no rule of the check is written outside `src/Core`.
- AC15 (R15): A core test or `make check-docs` finds the command in the README, `docs/model-data.md` and `CLAUDE.md`, and the rule of R8 in `docs/pc-architecture.md`.

## Policy concerns

None. `sdlc-security-policy` is a placeholder; the change handles no user data, credentials or network, and the command reads only local files and folders given to it.

## Out of scope

Per the intent, left for later changes:

- Showing any of this to the player, and refusing a part that has no room (refitting).
- What too little power does to a running machine, and a job that is overloaded on purpose (M4).
- IRQ and DMA clashes, and a job that has one on purpose (M5). The next known kind of problem is two cards on the same IRQ; this change only has to make adding it possible (R13).
- Highlighting a part that has a problem (0025 gives the means).
- Loading add-on libraries in the game.
- Any workflow change.
- Splitting the cage from the hard disk (0026), which must remove the exception of R10.

## Open questions

None. The intent records that Kieron settled them on 17 Dec 2026.
