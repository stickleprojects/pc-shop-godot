# Intent: A machine that can check itself

<!-- Stage 1 (Plan). Drafted by Claude (PO) from a discussion with the originator, accepted by the
product owner. Merging this file triggers spec generation. -->

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0022-machine-validator

## Problem

Since 0019, a machine is a tree of parts: a case holds a motherboard, which holds a card. A slot refuses a part of the wrong kind, but nothing checks that the machine makes sense as a whole:

- **Nothing checks for room.** The hard disk's cage reaches down through the lower drive bay, so a second drive there would pass through it. Someone had to notice that by eye.
- **Nothing checks the slots themselves.** Kieron's example is a case with nine slots that all face each other. Each is fine alone, and together they can't be used.
- **Nothing adds up the power.** 0019 writes down what each part draws and what the supply gives, but nothing compares them.

The real inside (0026) adds the CPU, memory, a floppy drive and another card. Mistakes like these become more likely, and harder to see.

## Proposed outcome

1. **A machine can be asked whether it is put together properly.** It answers with a list of problems. An empty list means that the machine is valid.
2. **Each part checks itself and asks the parts fitted in it to do the same.** The case asks the motherboard, the motherboard asks its card, and so on down the tree. The thing checked is a set of parts put together, not every part in a library.
3. **Each problem names the part and says what is wrong,** in words that tell whoever made the part or the job what to fix.
4. **These problems are found:**
   - a part that is bigger than the standard size for its type of slot;
   - slots of one part that overlap, or that face each other so that they can't be used;
   - fitted parts that run into each other, including parts stacked on other parts (a chip with its heat sink) and parts on different branches of the tree (a long card and the drive cage);
   - on each power rail, parts that together draw more than the supply gives.
5. **Power is added up for the whole machine.** Each part answers with its own draw plus that of the parts in it. The total is compared with the supply at the level that holds both, because the drives take their power from the supply and not from the motherboard.
6. **A part stores only lasting facts. Everything else is worked out when asked.** A dead chip stays dead until it is replaced, so that is stored on its part. Not enough power, or no room, goes away when its cause does, so it is never stored. The part is told its conditions, such as the power it gets, and decides for itself what is wrong. Fit a bigger supply and ask again, and the problem is simply not in the list.
7. **Valid doesn't mean working.** A machine with a dead graphics card is put together properly, so it is valid. Finding faults stays with the power-on checks and, in M4, the measuring tools.
8. **One command checks the machines of the jobs we ship,** and any problem is an error. It is part of `make check`, so CI runs it. It can also check a job and parts from a folder outside the game, for the add-on libraries planned for later.
9. **New kinds of problem can be added later without reworking this.** The next one known is two cards set to the same IRQ (Kieron, 17 Dec 2026): neither card is faulty, the clash is only there while both are fitted, and changing one card's setting clears it. It comes with M5 (Configuration puzzles), which has IRQ and DMA conflicts in its scope and gives cards their IRQ settings.

## Affected users and systems

- **Players:** no visible change. The game refuses nothing new.
- **Kieron and Claude sessions:** a mistake in a part or a job is named before anyone plays it.
- **Core (`src/Core`):** the check itself, on the tree of parts, tested in xUnit.
- **Data:** the standard size for each type of slot.
- **Parts:** their sizes, measured from the models.
- **Tools:** the command, and `make check`.
- **Documents:** `docs/pc-architecture.md` gains the rule in outcome 6. The README, `docs/model-data.md` and `CLAUDE.md` gain the command.
- **Later changes that use it:** the real inside (its new parts are checked), refitting (why a part can't go in) and M4 (the same way of asking a part, given its power).

## Constraints

- **Built after 0019 (part folders) and before 0026 (the real inside).** 0019's last milestone adds the power figures that this needs.
- **Parts are compared as simple boxes,** with a small allowance for parts that touch, and for the depth a part is meant to sit in its slot. An L-shaped part counts as a full box.
- **One known exception: the hard disk with its cage,** which reaches through the lower bay. It is listed with its reason, and shown each time the check runs. 0026 splits the cage from the disk and must remove the exception.
- **The sizes checked are the models' own,** so a size written by hand can't hide a mistake. CI has no Blender, so they come from the committed `.glb` files.
- **No workflow change.** `make check` already runs in CI.
- **The rules are in Core,** so that the game can use them later without a second copy (coding standards, 0005).
- **A part that is in no machine isn't checked.** An add-on library brings a sample machine that uses its parts.
- **Left out, for later changes:** showing any of this to the player, and refusing a part that has no room (refitting); what too little power does to a running machine, and a job that is overloaded on purpose (M4); IRQ and DMA clashes, and a job that has one on purpose (M5); highlighting a part that has a problem (0025 gives the means); loading add-on libraries in the game.

## Open questions

None. Kieron settled these on 17 Dec 2026:

- **What is checked:** a set of parts put together, with each part asking the parts in it.
- **What is stored:** only lasting facts, on the part. The rest is worked out each time.
- **The rest of the approach:** power added up for the whole machine, a list of problems as the answer, simple boxes, the cage as a known exception, an error for a shipped job that fails, and `make check`.
