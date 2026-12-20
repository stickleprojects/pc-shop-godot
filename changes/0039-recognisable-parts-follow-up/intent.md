# Intent: Redraw the parts that failed the recognisable check

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M3
Came from: 0030-recognisable-parts (its failed parts; spec R7)
<!-- A tooling change (scripts, CI support, dev tools: nothing that changes how the product
behaves) whose code stays inside the repo's `Tooling paths:` line (CLAUDE.md) adds a line:
Kind: tooling
It then needs no spec: one PR carries this intent, its plan and the code (.sdlc/docs/tooling-path.md). -->
<!-- To bin this change, add a line: Withdrawn: <who>, <date>: <why> -->

## Problem

0030's check (`docs/recognisable-parts.md`) failed 5 of 8 parts: drive_cage, hard_disk, cpu, drive_controller_card and memory. M3's first exit criterion ("each recognisable at 640×480") stays open until they pass. A spike on 21 Dec (branch `spike/0030-stronger-mark`, not merged; pictures and answers in its `changes/0030-recognisable-parts/spike-mark/`) tried a stronger mark (magenta, 75%) on the check pictures. It fixed one part of five, and Kieron saw it in the game and rejected it ("purple is awful"). So the mark is not the main cause:

- **cpu:** the only one the stronger mark fixed. It is small, and its marked area was only 376 pixels; the agent could not find it. A closer or better-chosen view of the CPU, in the same amber, may do as much.
- **memory:** read as "expansion slot": the SIMM sockets look like bus slots. A model problem.
- **drive controller card:** read as "ISA expansion card" (the forbidden near-synonym) every time: nothing on it says what it does. A model problem.
- **drive cage and hard disk:** read as each other: the disk is seen through the cage, so the pair is ambiguous in these views (0030 found the same). That overlap is in the picture, not the mark.

## Proposed outcome

1. **The protocol stays as it is:** the amber tint, the prompt, views per feature, the synonym and forbidden lists, the bar (4 views, right kind in 3, never confidently another kind) and the negative control. Nothing in the game's look changes.
2. **The four parts are redrawn or better shown, one at a time,** until each passes the unchanged protocol on fresh agents, with pictures and answers committed:
   - memory: what tells a module from a slot (each folder's `build.py`, committed `.glb`);
   - the drive controller card: what makes it a drive controller;
   - the drive cage and hard disk: a shape or view in which each is told from the other;
   - the CPU: views per feature that show it at a size the amber tint can be seen (a view choice the protocol already allows), and a model change only if that is not enough.
3. **Closed when all five pass.** The change's notes list each part's result; M3's first exit criterion can be ticked once the other parts it names are also done.
4. **No clash with work in flight.** Only these part folders (`build.py`, `.glb`, README, check folder) and `tools/part_views.json` change. Slots, attachment points, sizes and ids stay, so 0036 (take out and refit) and 0038 (cables) are unaffected. Memory sits on the board: where 0032 step 3 (motherboard) touches the board's folder, it merges first or this rebases; memory's own folder is not shared.

## Affected users and systems

- Kieron, as product owner: the exit criterion closes without him judging pictures.
- Folders of memory (`simm1m`), drive controller (`dc16`), drive cage (`cage525`), hard disk (`hd40`), the CPU's views in `tools/part_views.json`, and their check folders. `make models-check` must still match byte for byte.
- Memory notes `hard-disk-cage-split-later` (disk and cage are already separate parts since 0026) and `ai-check-for-recognisable-parts`.

## Constraints

- Checks run on the laptop through `~/.local/bin/heavy`, Dummy audio driver; Blender through its MCP. No `.blend` committed.
- Models are our own work; each `build.py` makes its `.glb`.
- Frame reference images never come from a local GPU.
- The check's protocol does not change in this change.

## Open questions

1. **Cage and disk.** If no redraw tells the pair apart in the four views, what then? Suggested: come back to Kieron with the pictures before changing the protocol (for example hiding one of the pair for a picture).
