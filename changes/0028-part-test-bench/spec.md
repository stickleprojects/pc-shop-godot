# Spec: A test bench for single parts

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

One command makes a report for one part, with no window and no sound. The report holds pictures of the part alone and in place in a pretend PC from several angles, its size against its slot, what it plugs into and what plugs into it, the power it draws, and how it answers each stage of the start-up checks. Each checkable item is marked pass or fail, using 0027's rules and not new ones; the rest is shown as facts. The report is committed under `changes/<slug>/` so it can be read in the PR's Files tab. Milestone 1 is the report for the hard disk, end to end; other parts follow as increments. A later milestone adds a window to turn a part by hand and step through the start-up checks. A PR that adds or changes a part's model, size, slots or power carries a report, and no longer asks Kieron for a playthrough. The multimeter is not part of this change.

## Requirements

- R1. One command, given a part id, makes the report for that part, opens no window and plays no sound, and exits 0 when the report was made, whatever the pass or fail marks in it.
- R2. The report holds pictures of the part alone and of the part in place in a pretend PC, each from several angles, taken by the renderer of the frame tests. The pictures of the part in place come from 0026's picture script, which is used and not edited; the pictures of the part alone come from the bench's own small scene.
- R3. The report shows the part's size against the size of its slot.
- R4. The report lists what the part plugs into and what plugs into it, as the slots of the part and the parts it takes. Cables are not listed: the parts' data has none, and they come with the cables change of M3.
- R5. The report shows the power the part draws, read from the part's `part.json`.
- R6. The report shows how the part answers each stage of the start-up checks, and says nothing of the part being "healthy" or "not healthy" as a whole.
- R7. Each item that can be checked (the size against the slot, the slots and what they take, and the other rules of 0027) is marked pass or fail, from the problems 0027's rules report for the part; the bench has no rules of its own. A note of 0027 (never a problem) is shown as a note with 0027's message, and is never a fail. The rest of the report is facts, with no mark.
- R8. The part is read as it is, from its folder (0019) and its committed `.glb`; nothing in a part is changed by the bench.
- R9. The report is made for the hard disk in milestone 1, and the command takes the id of any other part that has the same folder layout, so that the graphics card and the parts of 0026 follow without a change to the command.
- R10. The report is a markdown file with small PNG pictures, committed under `changes/<slug>/`, so that they can be seen in the PR's Files tab.
- R11. A PR that adds or changes a part's model, size, slots or power carries a report for that part, as a line in the PR checklist; and a PR for a single part does not ask for a playthrough.
- R12. A fail in the report does not fail a PR or `make check`; the check and the tests of 0027 do. A session fixes any fail before it asks for review (see Acceptance criteria, Untestable).
- R13. The command runs on the laptop through the heavy-run rules, and is not part of CI or of `make check`.
- R14. (Later milestone.) A window opens one part, lets the player turn it by hand and step through the start-up checks and see the answers, and does nothing else.
- R15. The README and `CLAUDE.md` describe the command, the report and the PR checklist line, and the README says the window is a later milestone until it is built, and how to open it after that.
- R16. The build starts after both 0027 (the rules) and 0026 (the picture script) have merged. By then the hard disk sits in the drive cage's slot, not in a case bay.

## Acceptance criteria

- AC1 (R1): Running the command for the hard disk exits 0 and writes the report, with no window opened and no audio device used (run under `xvfb-run`, as `make frames` does, because the report needs real rendering, and under the heavy-run rules); running it for a part id that does not exist exits non-zero and names the id.
- AC2 (R1): Running the command on a part whose 0027 rules report a problem still exits 0 and writes the report, with the failing item marked fail.
- AC3 (R2): The report for the hard disk holds at least one picture of the part alone and one of it in place in a pretend PC, each from at least three angles, as PNG files that exist and are not blank; a test checks the files, the part alone is drawn in the bench's own scene, and the picture script is unchanged (`git diff` of it is empty).
- AC4 (R2): The pictures are taken with the frame tests' renderer, and two runs on the same machine give the same PNGs within the tolerance the frame suites use.
- AC5 (R3): A core test shows that the report's size and slot figures equal the sizes read from the `.glb` and the slot data, for a part that fits and for one that is too wide; the hard disk's report shows its width against the opening of the slot it is fitted in (the drive cage's), each with its figure.
- AC6 (R4): A core test shows that the report lists the slots of the part with what each takes, and what the part plugs into, for the hard disk (it plugs into the slot it is fitted in, the drive cage's) and for a part that has fitted parts in it.
- AC7 (R5): A core test shows that the report's power draw equals the figure in the part's `part.json`, and that a part that draws nothing shows 0.
- AC8 (R6): A core test shows that the report has one answer for each start-up stage in the same order as the start-up checks, for the hard disk and for a graphics card with a fault, and that the text of the report never says the part, or the machine, is healthy or not healthy as a whole.
- AC9 (R7): A core test shows that the marks of the report equal the problems of 0027's rules for the same part and machine: a part with a deliberate problem gives a fail that carries 0027's message, a part without one gives only pass, a note of 0027 is shown as a note and not as a fail, and the facts (pictures, power, start-up answers) carry no mark. The bench holds no check of its own (an analyzer or review check finds no size, slot or power rule outside the call to 0027's rules).
- AC10 (R8): A test runs the command and shows that the part's folder, its `part.json` and its `.glb` are byte for byte the same afterwards.
- AC11 (R9): The command run for the hard disk makes the report of AC3 to AC9; and run for the test library's second part (a part in `tests/Game/Fixtures/parts`, or a graphics card) it makes a report without a change to the command.
- AC12 (R10): The hard disk's report is a markdown file with its PNG pictures under `changes/<slug>/`, each PNG within a size that stays small (under 200 KB, to be set by the plan), and a link in the markdown to each picture that resolves to an existing file.
- AC13 (R11): `.github/pull_request_template.md` (a new file: `main` has none) has a line asking for the report when a part's model, size, slots or power changes, a line asking that the committed report holds no fail mark, and a line saying that a single part's PR needs no playthrough; checked by a core test or `make check-docs`.
- AC14 (R12): Running `make check` (or the check of 0027) on a part with a bench fail is decided by 0027's check and the tests alone: a test shows that the command's exit code, and the files that `make check` reads, do not change with the pass or fail marks.
- Untestable (R12): "A session fixes any fail before it asks for review", because it is a working rule for the author, held by the PR checklist line (AC13) and the review, not by a test.
- Untestable (R16): the order of the builds, because it is a rule for planning and building, held by the plan and the merge order of the PRs, not by a test.
- AC15 (R13): `make check` and the CI workflows do not call the command (a test searches the Makefile's `check` chain and the workflows for it), and the README says to run it through `~/.local/bin/heavy`.
- AC16 (R14): Inside the engine, the window opens the hard disk, turning it with the mouse changes the part's turn, stepping through the start-up checks shows one answer per stage, and the window has no tool bar or other control (this is for the later milestone and is not tested before it).
- AC17 (R15): A core test or `make check-docs` finds the command, the report folder and the PR checklist line in the README and in `CLAUDE.md`, and the window described as a later milestone in the README until it is built, and how to open it after that.

## Policy concerns

None. The security policy is a placeholder and nothing here handles user data, credentials, network access or new dependencies. The intent's open questions (where the report goes, whether it fails a PR, whether a PR must carry one, which parts follow, and what the window does) were settled by the merge of PR #126, and this spec follows them (R10, R12, R11, R9, R14).

## Open questions

Settled by Kieron's merge of #126, since this spec follows the intent's recommendations:

1. Report committed as small PNGs and markdown under `changes/<slug>/` (R10).
2. The report never fails a PR (R12).
3. A PR must carry a report, as a checklist line at first (R11).
4. The graphics card follows the hard disk, then the parts of 0026 (R9).
5. The window only turns the part and steps through the start-up checks (R14).

The size limit of AC12 and the number of angles in AC3 are to be fixed by the plan.

## Out of scope

- The multimeter on the bench (M4).
- Cables in the report, until the cables change of M3.
- New rules for parts: the bench reports 0027's problems only.
- Showing that parts work together as a PC (`make test-job` and playing cover that).
- Diagnosing a card on the desk in the game (M4), and a diagnostics feed for automation.
- Editing 0026's picture script, or changing any part.
- A report in CI, and a check that fails a PR for a missing report.
