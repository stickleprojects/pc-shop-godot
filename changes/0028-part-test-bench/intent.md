# Intent: A test bench for single parts

<!-- Stage 1 (Plan). Drafted by Claude from a discussion between the originator and the PO session, accepted by the
product owner. Merging this file triggers spec generation. -->

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0023-part-test-bench

## Problem

Today the only way for Kieron to see that a part is right is to play the game. A full playthrough for every PR costs him too much time, and most of what he looks at is about one part: is it the right size, does it fit, what does it plug into, is it recognisable?

Claude sessions can't show him that either. The tests check rules, not what a part looks like beside its slot. The picture check planned in 0026 (AC27) takes pictures of a part, but only as a step inside that change.

## Proposed outcome

1. **A report for one part, made by one command, opening no window.** It is made for each PR that changes a part, and posted on the PR. It is tried on the hard disk first. It holds:
   - pictures of the part alone, and in place in a pretend PC, from several angles;
   - its size against the size of its slot;
   - what it plugs into and what plugs into it;
   - the power it draws;
   - how it answers each stage of the start-up checks.

   Each thing that can be checked is marked pass or fail: the size against the slot, the slots and what they take, and the other rules of 0027. The rest is shown as facts. The report itself doesn't fail a PR (0027's check and the tests do), but a session fixes any fail before asking for review.
2. **A window to pick the part up and turn it by hand,** for when Kieron wants to look for himself. It stays in this change, as a later milestone after the report is in use.
3. **Kieron plays the game only when several changes are rolled together,** to judge how it feels. A single part's PR no longer asks for a playthrough.
4. The multimeter joins the bench in M4, where the roadmap already has it. It is not part of this change.

## Affected users and systems

- **Kieron:** reads a report and its pictures on the PR instead of playing.
- **Claude sessions:** a command that checks one part, and the report to post.
- **Parts:** read as they are, from their folders (0019) and `.glb` files. Nothing in a part changes.
- **Tools and Makefile:** the command, and a rule for PRs that change a part.
- **Documents:** README and `CLAUDE.md` gain the command.
- **Reused, not rebuilt:** the size and slot rules and `tools/MachineCheck` (0027), the close view (0018: `HandView`, `HandHold`), the picture script that takes any part id (0026, AC27), and the facts and power figures in each part's `part.json` (0019).

## Constraints

- **Built after 0027 merges,** because it uses its rules. It reads 0026's picture script and does not edit it.
- **The report is not "healthy or not".** `docs/pc-architecture.md` says the model has no overall healthy state. The report shows how the part answers each start-up stage. Only the graphics card can have a fault today, so for other parts this says little until more faults exist.
- **It does not show that parts work together as a PC.** `tests/Game/FirstJob` (`make test-job`) covers the first job. The bench shows one part, and the feel of the whole machine is still judged by playing.
- **No window for the report, no sound,** and it is run on the laptop, not in CI (real rendering needs the heavy-run rules). Pictures come from the same renderer as the frame tests, so they are comparable between PRs.
- **No new rules for parts.** Where the bench finds a problem, it reports 0027's problem; it doesn't invent its own.
- **Not the same as diagnosing a card in the game** (M4, "a card on the desk"): that is a player's tool use in the game, with the PC moved aside. The bench is for us, outside play, and has no tool bar. They may share the picture of a part laid flat later.
- **Not the same as a diagnostics feed for automation** (an open idea): that reads a running game. The bench builds its own small scene.
- Plain MVP: milestone 1 is the report for the hard disk, end to end. Other parts, then the window (a later milestone of this change), and more checks follow as increments.

## Open questions

1. **Where does the report go?** Recommended: small PNGs and the report committed under `changes/<slug>/`, so Kieron can see them in the PR's Files tab on his phone (GitHub has no way to upload images to a comment). The spec settles the details.
2. **Does the report fail a PR?** Recommended: no. It marks pass or fail for what can be checked, but failing a PR stays with 0027's check and the tests; a session fixes any fail first.
3. **Must a PR carry a report?** Recommended: yes, when it adds or changes a part's model, size, slots or power, as a line in the PR checklist at first, a check later if it gets forgotten.
4. **Which parts after the hard disk?** Recommended: the graphics card next (it is the one that can fault), then each new part from 0026 as it is built.
5. **What does the window let him do?** Recommended: turn the part, step through the start-up checks and see the answers, nothing else. A later milestone of this change, after the report.
