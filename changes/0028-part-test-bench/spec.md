# Spec: A test bench for single parts

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

One command makes a report for one part, with no window and no sound. The report holds pictures of the part alone and in place in a pretend PC from several angles, its size against its slot, what it plugs into and what plugs into it, the power it draws, and how it answers each stage of the start-up checks. Each checkable item is marked pass or fail, using 0027's rules and not new ones; the rest is shown as facts. The report is committed under `changes/<slug>/` so it can be read in the PR's Files tab. Milestone 1 is the report for the hard disk, end to end; other parts follow as increments. A later milestone adds a window to turn a part by hand and step through the start-up checks. A PR that adds or changes a part's model, size, slots or power carries a report, and no longer asks Kieron for a playthrough. The multimeter is not part of this change.

## Requirements

- R1. One command, given a part id, makes the report for that part, opens no window and plays no sound, and exits 0 when the report was made, whatever the pass or fail marks in it.
- R2. The report holds pictures of the part alone and of the part in place in a pretend PC, each from several angles, taken by the renderer of the frame tests and by 0026's picture script, which is used and not edited.
- R3. The report shows the part's size against the size of its slot.
- R4. The report lists what the part plugs into and what plugs into it, as the slots of the part and the parts it takes.
- R5. The report shows the power the part draws, read from the part's `part.json`.
- R6. The report shows how the part answers each stage of the start-up checks, and says nothing of the part being "healthy" or "not healthy" as a whole.
- R7. Each item that can be checked (the size against the slot, the slots and what they take, and the other rules of 0027) is marked pass or fail, from the problems 0027's rules report for the part; the bench has no rules of its own. The rest of the report is facts, with no mark.
- R8. The part is read as it is, from its folder (0019) and its committed `.glb`; nothing in a part is changed by the bench.
- R9. The report is made for the hard disk in milestone 1, and the command takes the id of any other part that has the same folder layout, so that the graphics card and the parts of 0026 follow without a change to the command.
- R10. The report is a markdown file with small PNG pictures, committed under `changes/<slug>/`, so that they can be seen in the PR's Files tab.
- R11. A PR that adds or changes a part's model, size, slots or power carries a report for that part, as a line in the PR checklist; and a PR for a single part does not ask for a playthrough.
- R12. A fail in the report does not fail a PR or `make check`; the check and the tests of 0027 do. A session fixes any fail before it asks for review.
- R13. The command runs on the laptop through the heavy-run rules, and is not part of CI or of `make check`.
- R14. (Later milestone.) A window opens one part, lets the player turn it by hand and step through the start-up checks and see the answers, and does nothing else.
- R15. The README and `CLAUDE.md` describe the command, the report and the PR checklist line, and the README says the window is a later milestone.

## Acceptance criteria

- AC1 (R1): Running the command for the hard disk exits 0 and writes the report, with no window opened and no audio device used (run headless, under the heavy-run rules); running it for a part id that does not exist exits non-zero and names the id.
- AC2 (R1): Running the command on a part whose 0027 rules report a problem still exits 0 and writes the report, with the failing item marked fail.
- AC3 (R2): The report for the hard disk holds at least one picture of the part alone and one of it in place in a pretend PC, each from at least three angles, as PNG files that exist and are not blank; a test checks the files and the picture script is unchanged (`git diff` of it is empty).
- AC4 (R2): The pictures are taken with the frame tests' renderer, and two runs on the same machine give the same PNGs within the tolerance the frame suites use.
- AC5 (R3): A core test shows that the report's size and slot figures equal the sizes read from the `.glb` and the slot data, for a part that fits and for one that is too wide; the hard disk's report shows its width against its bay's opening, each with its figure.
- AC6 (R4): A core test shows that the report lists the slots of the part with what each takes, and what the part plugs into, for the hard disk (it plugs into a bay and takes a data and a power cable) and for a part that has fitted parts in it.
- AC7 (R5): A core test shows that the report's power draw equals the figure in the part's `part.json`, and that a part that draws nothing shows 0.
- AC8 (R6): A core test shows that the report has one answer for each start-up stage in the same order as the start-up checks, for the hard disk and for a graphics card with a fault, and that the text of the report never says the part, or the machine, is healthy or not healthy as a whole.
- AC9 (R7): A core test shows that the marks of the report equal the problems of 0027's rules for the same part and machine: a part with a deliberate problem gives a fail that carries 0027's message, a part without one gives only pass, and the facts (pictures, power, start-up answers) carry no mark. The bench holds no check of its own (an analyzer or review check finds no size, slot or power rule outside the call to 0027's rules).
- AC10 (R8): A test runs the command and shows that the part's folder, its `part.json` and its `.glb` are byte for byte the same afterwards.
- AC11 (R9): The command run for the hard disk makes the report of AC3 to AC9; and run for the test library's second part (a part in `tests/Game/Fixtures/parts`, or a graphics card) it makes a report without a change to the command.
- AC12 (R10): The hard disk's report is a markdown file with its PNG pictures under `changes/<slug>/`, each PNG within a size that stays small (under 200 KB, to be set by the plan), and a link in the markdown to each picture that resolves to an existing file.
- AC13 (R11): `.github/pull_request_template.md` (or the PR checklist file of the repository) has a line asking for the report when a part's model, size, slots or power changes, and a line saying that a single part's PR needs no playthrough; checked by a core test or `make check-docs`.
- AC14 (R12): Running `make check` (or the check of 0027) on a part with a bench fail is decided by 0027's check and the tests alone: a test shows that the command's exit code, and the files that `make check` reads, do not change with the pass or fail marks.
- AC15 (R13): `make check` and the CI workflows do not call the command (a test searches the Makefile's `check` chain and the workflows for it), and the README says to run it through `~/.local/bin/heavy`.
- AC16 (R14): Inside the engine, the window opens the hard disk, turning it with the mouse changes the part's turn, stepping through the start-up checks shows one answer per stage, and the window has no tool bar or other control (this is for the later milestone and is not tested before it).
- AC17 (R15): A core test or `make check-docs` finds the command, the report folder and the PR checklist line in the README and in `CLAUDE.md`, and the window described as a later milestone in the README.

## Policy concerns

None. The security policy is a placeholder and nothing here handles user data, credentials, network access or new dependencies. The intent's open questions (where the report goes, whether it fails a PR, whether a PR must carry one, which parts follow, and what the window does) have recommended answers that this spec follows (R10, R12, R11, R9, R14). They are listed below for the product owner to confirm.

## Open questions

For the product owner to confirm, since this spec follows the intent's recommendations:

1. Report committed as small PNGs and markdown under `changes/<slug>/` (R10).
2. The report never fails a PR (R12).
3. A PR must carry a report, as a checklist line at first (R11).
4. The graphics card follows the hard disk, then the parts of 0026 (R9).
5. The window only turns the part and steps through the start-up checks (R14).

The size limit of AC12 and the number of angles in AC3 are to be fixed by the plan.

## Out of scope

- The multimeter on the bench (M4).
- New rules for parts: the bench reports 0027's problems only.
- Showing that parts work together as a PC (`make test-job` and playing cover that).
- Diagnosing a card on the desk in the game (M4), and a diagnostics feed for automation.
- Editing 0026's picture script, or changing any part.
- A report in CI, and a check that fails a PR for a missing report.
