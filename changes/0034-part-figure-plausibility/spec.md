# Spec: a part's figures are checked for plausibility wherever parts are checked

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

A rule in `src/Core` takes one part and the recorded typical ranges and says which of the part's power figures lie outside the typical range for its kind, direction and rail. The ranges and their sources move from `tests/Core/typical_power.json` into `data/`. An out-of-range figure is a note (never an error) wherever the rule runs: in the machine check, which can now also run the per-part rules over every part in the `--parts` folders and not only the parts of a job's machine, and in the part bench's report. `make check` fails on such a note for the shipped library only. The bench's tests use the same loader of parts and models as the bench command and window; the picture checks cover every committed bench report; and the tests that search source text by hand-kept file lists are replaced by a check that cannot miss a new file, or removed where nothing needs them. The player sees no change.

Order: 0028 (PR #184) merges first for the bench parts (the shared loader, the report's note, the picture checks, the bench's source-text test) and for its edit of `typical_power.json`; 0031 moves these files after this change. The rule, its data and the machine check's mode do not depend on 0028.

## Requirements

- R1. A rule in `src/Core`, callable by any caller (the machine check, the bench, later the game), takes a part and the recorded ranges and returns each figure of the part that falls outside the typical range for the part's kind, direction (draws or supplies) and rail.
- R2. The typical ranges, each with its source, live in `data/` (moved from `tests/Core/typical_power.json`), in one file read by the rule and by the tests.
- R3. An out-of-range figure is reported as a note for any part, never as an error: the machine check exits 0 for it, and a part author's own library gets the note.
- R4. When no range is recorded for a part's kind, direction or rail, the rule reports a note saying so. (Assumes the recommendation to open question 2; see Open questions.)
- R5. `make check` fails when a note of R3 or R4 is raised for any part of the shipped library, and does not fail for a part of any other library.
- R6. The machine check, when given `--parts` folders, can run the per-part rules (including R1) over every part in those folders, not only over the parts in a job's machine.
- R7. The bench report shows the note of R3 and R4 for the part, marked as a note and not as a failure.
- R8. The bench's tests load parts and models with the loader the bench command and window use, one loader shared by the command, the window and the tests; no test builds its own loader or its own report.
- R9. The picture checks (each PNG exists, is of at least a minimum size, is not blank) run over every committed bench report, not only the hard disk's.
- R10. The checks that search source text by hand-kept file lists are replaced by a check that cannot miss a new file (an analyzer rule where one fits), or removed where nothing needs them.
- R11. Nothing checked today is lost: 0028 AC3, AC4, AC9 and AC12, and 0019 AC19 (every figure has a source and lies in its typical range; nothing in `src/` reads the figures to change play) stay proved.

## Acceptance criteria

- AC1 (R1): An xUnit test gives the rule a part with one draw below, one above and one inside the recorded range, and a supply outside its range: it returns exactly the outside figures, each naming the part, direction, rail, the figure and the range; a part with every figure inside gives none, and a part without power figures gives none.
- AC2 (R1): An xUnit test shows the rule reads only its arguments (the part and the ranges), so a caller other than the machine check can ask it: the rule is called directly with parts and ranges built in the test, with no folder, job or machine.
- AC3 (R2): `data/` holds the ranges file, each range with a non-empty source; `tests/Core/typical_power.json` no longer exists; an xUnit test shows the rule, `PartPowerTests` and `make check` read the same file in `data/`, and that every range has a source.
- AC4 (R3): Running `MachineCheck` on a library with a part whose figure is outside the typical range prints the note and exits 0; a job file or machine with a real error still exits 1.
- AC5 (R3): An xUnit test shows an out-of-range figure is a note and never an error for a part of a third-party library (a fixture library outside `parts/`), in the machine check's result.
- AC6 (R4): An xUnit test with a part whose kind, and another whose rail, has no recorded range gets a note that says no range is recorded for that kind or rail; neither is an error.
- AC7 (R5): With a shipped part whose figure is outside its range (a fixture), the `make check` step for the shipped library exits non-zero and prints the note; with a part of another library outside its range, the same step exits 0.
- AC8 (R5): With a shipped part for which no range is recorded (a fixture), the `make check` step exits non-zero (R4's note); `make check` exits 0 on the real shipped library.
- AC9 (R6): Running `MachineCheck --rules ... --parts FOLDER` with no `--job` (or with a job whose machine does not use a given part) prints the per-part notes and errors for every part under FOLDER, including a part no job uses; the existing `--job` mode still prints what it printed before.
- AC10 (R6): An xUnit test of the command's argument handling shows `--parts` with no `--job` is accepted, a missing `--rules` is refused with exit 2, and the usage text states the mode.
- AC11 (R7): A core test shows the bench report for a part with an out-of-range figure carries the note, marked as a note and not a fail, and for a part without one carries none; the report's marks still equal the problems of 0027's rules for the same part and machine (0028 AC9).
- AC12 (R7): The committed bench report of the hard disk (or each committed report) shows the note when the part has one, checked by a test that reads the markdown.
- AC13 (R8): An xUnit or in-engine test shows the bench command, the bench window and the bench's tests all call the one loader of parts and models (a test of the loader is called by the command's entry point and by the test support, not a copy); a search finds no second implementation of loading parts or building the report in `tests/`.
- AC14 (R8): The bench command run on the committed fixtures prints the same report the test checks (the test runs the loader the command runs, so a change to the command's loading fails the test).
- AC15 (R9): A test finds every committed bench report folder under `changes/` and checks every PNG in each: it exists, is under the size limit of 0028 AC12 and over a minimum size, and is not blank; a new committed report with a blank or missing PNG fails it; the hard disk's report still passes.
- AC16 (R10): No test in `tests/` holds a hand-kept list of source files to search; the source-text checks are an analyzer rule (or a check that walks the folders itself), shown by a test that adds a new file with the forbidden pattern in a new location and sees the check fail with no list edited.
- AC17 (R10): Each source-text check that is removed has its reason in the change's PR body, and the review rules (`docs/review-rules.md`) or the analyzer README name the check that replaces it where one does.
- AC18 (R11): `make check` exits 0, and the tests for 0028 AC3 (pictures of the part alone and in place from at least three angles), AC4 (same renderer and tolerance), AC9 (marks equal 0027's problems; the bench holds no check of its own) and AC12 (small PNGs, resolving links) and 0019 AC19 (a source for every figure, every figure in its range, nothing in `src/` reads the figures to change play) still pass and still fail when their subject is broken.
- AC19 (R1, R3): `docs/` and the README describe the rule, the ranges file in `data/`, the note, and the machine check's `--parts` mode (the README's *The machine check* and the part-authoring documents), checked by the documentation tests the repo already has.

## Open questions

For the product owner (not resolved here):

1. **Heat.** Kieron's example was "a 100w psu and a big case and 17 nvidia 128tb graphics cards without any heat extraction". Power overdraw is already an error; nothing models heat, and no spec mentions it. Is heat wanted, and where? Intent recommendation: not in this change; record it as an idea for M4 or later. This spec has no requirement for heat.
2. **No range recorded** for a part's kind or rail (likely for a third party's new kind): say nothing, or a note? Intent recommendation: a note saying so, which therefore still fails `make check` for a shipped part, as today. R4, AC6 and AC8 assume that recommendation; they change if the answer differs.

## Policy concerns

None found. The security policy is a placeholder; the change reads local part files and writes no user data, credentials or network access. The README and CLAUDE.md say "Only Kieron changes or runs workflows"; this change touches no workflow file (`make check` is a Makefile target).

## Out of scope

- Heat, airflow or any model of a machine's cooling (open question 1).
- Changing any figure of any shipped part, or the play: nothing in `src/` reads the figures to change play (0019 AC19).
- Making an out-of-range figure an error, or having `make check` fail on a part outside the shipped library.
- Anything that depends on 0031's moving of these files; it follows this change.
- Checking at run time: the rule states what a believable part is; a shipped machine that breaks it is still allowed (Kieron, 20 Dec 2026).
