# Spec: The real inside of the machine

Intent: ./intent.md

## Summary

With the cover off, the 386 AT shows the inside of a working late-1980s AT machine. The motherboard, power supply, drive cage, hard disk, floppy drive, graphics card, drive controller card, CPU and each memory module are separate parts, each with its own folder under `assets/parts/base/` and its own place in the job's tree of parts. The motherboard carries a CPU, memory modules in sockets, a row of ISA slots (the first holding the graphics card) and enough chips and connectors to read as a board. The hard disk is no longer one part with its cage. A 3.5-inch floppy drive replaces the blank cover on the front's 3.5-inch bay. The memory the start-up text counts is the memory fitted. Every part is recognisable at 640×480 without its label. Only the graphics card can be taken out, as today; the first job plays as it does now.

## Requirements

- R1. The motherboard, the power supply, the drive cage, the hard disk, the floppy drive, the graphics card, the drive controller card, the CPU and each memory module are separate parts. Each has its own folder under `assets/parts/base/`, and the job's tree of parts puts it in the machine through a slot.
- R2. The hard disk and the drive cage are two parts. Pointing at the cage names it "Drive cage" and pointing at the disk names it "Hard disk". The disk sits in the cage and looks as firmly held as it does today. The validator's note that the hard disk is larger than standard (0027, R10) goes, because the disk no longer includes the cage.
- R3. The motherboard has a CPU, memory modules and the sockets they sit in, a row of ISA slots with the graphics card in the first, and chips and connectors beyond those. The CPU and each memory module are parts fitted through the board's sockets and are named on hover.
- R4. The memory the start-up text counts is the sum of the memory modules fitted. The total is no longer written separately in the job, and the size of a module is a fact of its part. The CPU and memory stages of the power-on checks still always pass.
- R5. The machine has two drives, the hard disk and a 3.5-inch floppy drive, and two cards, the graphics card and a drive controller card. The floppy drive takes the place of the blank cover on the front's 3.5-inch bay and the case's front shows it. The two 5.25-inch bays keep their blank covers. The other ISA slots are empty. The start-up text has a line for the floppy drive.
- R6. Each part is recognisable at 640×480 without its label, from the views a player normally uses with the cover off. The power supply reads as one from those views.
- R7. The new parts cannot be taken out, the drive controller card included, and trying to does nothing, with no message, as with the power supply today. The graphics card still comes out, goes back and can be looked at closely.
- R8. The cage carries its drives, and the board carries its CPU, memory and cards, as slots that a later change can refit.
- R9. Each part keeps its own meshes and its own hover label, so that a later highlight change needs nothing redone.
- R10. The first job plays as it does now, from accepting the ticket to being paid: the same fault, symptoms, steps, criteria and pay. The graphics card, its slot and its bracket screw stay as easy to see and reach.
- R11. Each new or changed model is a generic design drawn by its part's `build.py` at real-world scale, with no brands. The source of each size and power figure is recorded beside the part, and nothing acts on the power figures.
- R12. With the cover off and every part in, the game runs at 60 frames per second or better on a desktop GPU.
- R13. The README, `docs/model-data.md`, `docs/shop-data.md` and `docs/pc-architecture.md` describe the fuller machine.

## Acceptance criteria

- AC1 (R1): Inside the engine, the first job's machine, built from `data/first_job.json`, contains the nine kinds of part (motherboard, power supply, drive cage, hard disk, floppy drive, graphics card, drive controller card, CPU, memory module), each at a slot of its parent in the tree of parts.
- AC2 (R1): For each of those kinds, a folder under `assets/parts/base/` holds its `part.json`, its `build.py` and its exported `.glb`; `make validate` exits 0.
- AC3 (R2): Inside the engine, hovering the cage's mesh gives the label "Drive cage" and hovering the disk's mesh gives "Hard disk".
- AC4 (R2): In the core, the tree has the hard disk as a child of the drive cage, and the disk's placement lies within the cage's bounds. A frame test of the cover-off view shows the disk seated in the cage with no gap.
- AC5 (R3): In the core, the motherboard's slots include one CPU socket, memory sockets filled by memory modules, and a row of at least 3 ISA slots, the first filled by the graphics card.
- AC6 (R3): Inside the engine, the CPU and a memory module are each a separate node under the board, and hovering each gives its own name.
- AC7 (R3): A frame test of the cover-off view shows the board with chips and connectors, not a bare plate: the board's model has more than its base plate and its sockets, checked by the part's mesh and by the recorded reference frame.
- AC8 (R4): In the core, the memory total the start-up text prints equals the sum of the fitted modules' size facts; changing a module's size in the data changes the total, and `data/first_job.json` has no separate memory figure.
- AC9 (R4): In the core, the CPU and memory stages of the power-on checks pass with the fuller tree, as they do today.
- AC10 (R5): In the core, the first job's tree has exactly two drives (the hard disk and a 3.5-inch floppy drive) and exactly two cards (the graphics card and the drive controller card).
- AC11 (R5): Inside the engine, the floppy drive is at the front's 3.5-inch bay with no blank cover there, the two 5.25-inch bays have their blank covers, and every ISA slot except the first and the controller card's is empty.
- AC12 (R5): In the core, the start-up text has a line for the floppy drive, and the text matches the recorded expected text for the first job.
- AC13 (R6): The frame suite records the cover-off views a player normally uses and the front view, with labels hidden, as reference frames at 640×480; each part is visible there as a distinct shape and colour region, checked by a pixel-region test that each part's expected screen region differs from its neighbours.
- AC14 (R6): The frame suite's reference for the power supply from the cover-off view shows features beyond a plain box (for example its fan grille or its label area), checked by the part's mesh having more than its box faces and by the reference frame.
- AC27 (R6, proposed): For each new or changed part, its folder's README lists the few features that make it recognisable (its stereotype, with a source), and `build.py` draws them. Pictures of the part in place in the machine (cover off, labels hidden, 640×480, from several angles a player can reach; the front view too for the floppy drive), under neutral file names, are shown to a fresh agent that has seen neither the plan nor the answer, which says what the marked part is and which features it sees. Per part there are 4 angles; it names the right kind (the part's hover name or a plain synonym) in at least 3 and never confidently names another part in any (the numbers are proposed). A miss means the model is improved and checked again with a fresh agent. It is run on the laptop, not in CI, and the pictures and answers are posted on the PR.
- AC15 (R7): Through the mouse, in the engine, trying to take out the drive controller card, the CPU, a memory module, the floppy drive, the hard disk, the drive cage, the motherboard and the power supply leaves the tree, the held item and the message line unchanged for each.
- AC16 (R7): Through the mouse, in the engine, the graphics card is taken out, held, looked at closely and put back, as in the existing card test.
- AC17 (R8): In the core, each drive is in a named slot of the cage or of the case, and the hard disk's is the cage's; the board's slots for the CPU, each memory module and each card are named slots of the board in the data.
- AC18 (R9): Inside the engine, each of the new parts has its own mesh nodes and its own hover label, and no mesh is shared by two parts.
- AC19 (R10): `tests/Game/FirstJob` plays the first job with the mouse from accepting the ticket to being paid, with the same fault, symptoms, steps, criteria and pay as before, within the `make_test_job` limit.
- AC20 (R10): Through the mouse, in the engine, the graphics card, its slot and its bracket screw are visible and clickable from the cover-off view, the screw within the same hit area it has today.
- AC21 (R11): `make models-check`, run on the laptop, finds that each new or changed part's `build.py` produces the committed `.glb`. The validator (0027) reports no problem for any of them, with the sizes read from the `.glb`, not from `part.json`. No brand name appears in any model, texture or part file.
- AC22 (R11): Each new part's folder records the source of its sizes and any power figure, and nothing in play (`src/Game`, the power-on checks) reads a power figure; only 0027's machine check does (a search of `src/Game` and of the power-on checks for the power field finds none).
- AC23 (R12): `make fps`, run by hand on a desktop GPU with the cover off and every part in, shows an average of 60 frames per second or better; it runs on the laptop, not in CI, and a session posts the numbers on the PR.
- AC24 (R13): `make check-docs` exits 0, and the README, `docs/model-data.md`, `docs/shop-data.md` and `docs/pc-architecture.md` name the new parts, the memory total and the floppy drive line; the core tests that check the documents pass.
- AC25 (R1, R3, R5, R10): `make check` exits 0 with the tests that expected "Hard disk" over the cage, one ISA slot, a blank 3.5-inch cover and today's start-up text updated, and the reference frames of the inside and the front recorded again in CI's software renderer.
- AC26 (R2): The validator command (0027) reports no problem for the first job's machine, and no note for the hard disk.
- Untestable (R12): "60 frames per second or better on a desktop GPU" can't be measured on CI's software renderer; it is run on the laptop's real GPU instead (AC23), not in CI.

## Policy concerns

None. The security policy skill is a placeholder, and this change handles no user data, credentials, network access or new external dependencies. Any sourced asset must be recorded with its source URL, author and licence beside it (`CLAUDE.md`); the intent asks for our own designs.

## Out of scope

- Taking out, holding and refitting any part but the graphics card, and refusals that show a reason (they come with refitting).
- Lighting up the slots a part fits.
- All cables inside the case.
- Heat sinks, screw states and new tools.
- The small job that needs a new part.
- New faults, and anything that measures or uses power (M4).
- Jumpers and choosing memory (M5).
- A second machine (M6).
- Switching from the Compatibility renderer, which is Kieron's separate decision (this change assumes no switch).
- Highlights, outlines and tints (0025); parts close together may share some yellow edges on hover until then (bug 0020).

## Open questions

None. Dependencies for the product owner to note: this change is built after 0019 (part folders), the parts validator (0027) and the renderer decision (the ADR on switching from the Compatibility renderer, which is Kieron's and comes first). If 0019 leaves the hover name coming from somewhere other than `part.json`, this change uses that source and adds no second one.
