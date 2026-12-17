# Intent: The real inside of the machine

<!-- Stage 1 (Plan). Drafted by Claude (PO) from the roadmap and Kieron's recorded decisions, to be
corrected by the originator and accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3

## Problem

With the cover off, the 386 AT is mostly empty, and what is there doesn't all read as what it is:

- **The motherboard is a bare green plate** with one ISA socket. There is no CPU, no memory and no other slot, although the start-up text counts 4096 KB of memory.
- **The hard disk and the cage that holds it are one part.** Pointing at the cage says "Hard disk". Neither could later be taken out without the other.
- **There is one drive and one card.** M3 asks for drives and cards, and its later steps need more to work on, such as a floppy cable that can go on the wrong way round.
- **The power supply is a plain pale box** from the usual view. Only its fan and its mains inlet, on the side and the back, say what it is.

M3's next steps (taking parts out and refitting them, cables, then fixings and tools) all work on parts that have to be there first.

## Proposed outcome

With the cover off, the player sees the inside of a working late-1980s AT machine, and can name everything in it by pointing.

1. **The motherboard, the power supply, the drive cage, each drive and each card are separate parts.** This is M3's first exit criterion. Each has its own folder, and the job's tree of parts puts it in the machine through a slot.
2. **The hard disk and the drive cage are two parts.** Pointing at the cage says "Drive cage", and pointing at the disk says "Hard disk". The disk sits in the cage, and looks as firmly held as it does now.
3. **The motherboard looks like one.** It has a CPU, memory modules, and the sockets they sit in, as [adjustment 0015](../../docs/roadmap/adjustments/0015-part-folders.md) says. It also has a row of ISA slots, the first with the graphics card in it, and enough chips and connectors to read as a board and not a plate.
4. **The CPU and each memory module are parts too,** fitted through the board's sockets and named on hover. The memory the start-up text counts is the memory that is fitted, so the figure is no longer written separately in the job.
5. **Each part is recognisable at 640×480 without its label,** from the views a player normally uses with the cover off. The power supply is improved where it needs it.
6. **The new parts are for looking at.** None can be taken out yet. The graphics card comes out, goes back and can be looked at closely, as it does now.
7. **The first job plays as it does now,** from accepting the ticket to being paid: the same fault, symptoms, steps, criteria and pay. The card, its slot and its bracket screw stay as easy to see and reach.

## Affected users and systems

- **Players:** a fuller machine with more to point at. Nothing new to do yet.
- **Parts (`assets/parts/base/`):** new folders for the drive cage, the CPU and the memory, and for any drive or card agreed below. Changed models for the hard disk, the motherboard and the power supply, and perhaps the case.
- **Data (`data/first_job.json`, `part.json` files):** a fuller tree of parts, and the memory's size as a fact of the part.
- **Core (`src/Core`):** facts for the new kinds of part, and the memory total. The CPU and memory stages of the power-on checks still always pass.
- **Godot layer (`src/Game`):** placing the new parts, and their names on hover.
- **Tests:** those that expect "Hard disk" over the cage, one ISA slot, or today's picture of the inside. The reference frames that show the inside are recorded again.
- **Documents:** the README, `docs/model-data.md`, `docs/shop-data.md` and `docs/pc-architecture.md`.

## Constraints

- **Built after 0019 (part folders),** which is still being built and on whose slots and job tree this rests. A later milestone of 0019 may make the hover name come from `part.json`. This change uses whichever source 0019 leaves, and adds no second one.
- **Built after the parts validator,** which has no intent yet. Kieron, 17 Dec 2026: the validator "comes before any new parts or libraries" (0019's plan). It checks sizes, overlaps and room, which matter most when this many parts go in. See question 1.
- **The renderer decision comes first.** 0019's plan says that the ADR on switching from the Compatibility renderer is due before this change, because this is the first with much more geometry. It is Kieron's decision, and this intent assumes no switch.
- **60 fps or better on a desktop GPU** with the cover off and every part in (M3's exit criterion).
- **Our own generic designs,** drawn by each part's `build.py`, at real-world scale, with no brands.
- **Realistic for a 386 AT of 1989,** with the source of each size and power figure recorded. The power figures are written down, and nothing acts on them until M4.
- **The slots and sockets are ready for refitting.** The cage carries its drives, the board its CPU, memory and cards, so that the next change can take them out in a sensible order.
- **Room for highlights.** 0025 (general highlights, M4) gives each part an outline and a tint. Each part here keeps its own meshes and its own label, so that 0025 needs nothing redone. Until 0025, parts close together may share some yellow edges on hover (bug 0020).
- **Left out, for M3's next changes:** taking out, holding and refitting any part but the graphics card; lighting up the slots a part fits; all cables inside the case; heat sinks, screw states and new tools; the small job that needs a new part.
- **Left out, for later milestones:** new faults, and anything that measures or uses power (M4); jumpers, and choosing memory (M5); a second machine (M6).

## Open questions

For Kieron to settle before this merges. Each has a recommendation, and nothing above assumes the answer.

1. **Does the parts validator still come first?** It was agreed on 17 Dec 2026, but it isn't on the roadmap and has no intent, so this change would wait for it. *Recommended: yes, as a small change of its own between 0019 and this one. This intent can be specified and planned meanwhile.*
2. **Which drives does the first machine have?** *Recommended: the hard disk and one 3.5-inch floppy drive, in the bay that has a blank cover now. M3's cables step needs a floppy drive for its reversible cable. It changes the front of the case, and the start-up text would gain a line for it. The two 5.25-inch bays keep their blank covers.*
3. **Which cards does it have?** *Recommended: the graphics card and a drive controller card, which a 386 AT needs for its drives (`docs/pc-architecture.md` lists one) and which the drive cables will plug into. The other ISA slots stay empty. The controller is named on hover but can't be pulled yet, unlike the graphics card beside it.*
4. **What happens when the player tries to take out a part that can't come out yet?** *Recommended: nothing, as with the power supply and the hard disk today. Refusals that show a reason come with refitting.*
