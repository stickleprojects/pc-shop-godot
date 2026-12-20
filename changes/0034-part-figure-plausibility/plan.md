# Plan: a part's figures are checked for plausibility wherever parts are checked (0034)

Spec: ./spec.md

## Context

Whether a part's power figures are believable is checked only by a unit test of the shipped library (`tests/Core/PartPowerTests.cs`), so a part author is told nothing. Some bench tests also load parts their own way, so they prove a copy. The rule moves into the product (machine check, bench), one loader serves command, window and tests, and the source-text checks can no longer miss a new file. The player sees no change. 0028 (#184) and 0031 are merged.

## Approach

- **Ranges:** move `tests/Core/typical_power.json` to `src/Game/data/typical_power.json`, unchanged. `src/Core/Config/PowerRangesConfig.cs` is the typed record (`System.Text.Json`, `required`, `UnmappedMemberHandling.Disallow`), with the step that checks it (min ≤ max, non-blank source) and maps it to `src/Core/Checks/TypicalPower.cs`. The tools read it from the folder of `--rules`, so no new flag and AC9's command line works.
- **Rule:** `TypicalPower.Outside(Part)` returns each outlier (part, direction, rail, figure, range), or which of kind, direction or rail has no range. It reads only its arguments. `TypicalPowerRule : IMachineRule` turns them into `Severity.Note` findings. `MachineConditions.Standard(rules, models, ranges)` takes the ranges as a required argument and includes it.
- **Per-part rules:** `MachineConditions.PerPart(...)` = `OpeningRule`, `SlotLayoutRule`, `TypicalPowerRule`. `CollisionRule`, `RoomNoteRule`, `SizeNoteRule` and `PowerRule` need a machine or a holder; asked of a lone motherboard, `RoomNoteRule` would note that its slots stick out of "the case".
- **Sweep:** `src/Core/Checks/PartSweep.cs` asks the per-part rules of every part id under the parts folders (as a root with nothing fitted) and reports only parts with findings. It runs after the jobs, or alone with no `--job`. So job report blocks print as before, and a clean library adds nothing.
- **Shipped only fails:** new flag `--shipped-parts FOLDER` is a `--parts` folder whose typical-power notes make the exit code 1. Other folders' notes stay notes. `make check-machines` uses it for `src/Game/assets/parts`.
- **One loader:** `src/Core/Parts/PartLibrary.cs` (given two read functions: text and bytes of a part's file; `FromFolders`; `Catalogue`, `Model`, `Ids`). Folder lookup is the game's `PartFolders.Find` (`src/Core/Parts/PartFolders.cs`), not a second rule: an id in two parts folders is an error naming both, where the tools took the first folder until now. It replaces the copies in both tools, the bench window (reading `res://` through `ShopLoader.FolderOf`), `PartBenchRepo`, `TestParts` and `LibraryChecks`. `tools/PartBench/src/PartBenchData.cs` parses rules, ranges and job and builds the report; command, window and tests all call it.
- **Bench report:** `PartReport` gets the item "Power figures against the typical range for its kind". A part no slot takes still shows its typical-power note (filtered from the one `.Problems(` call), since a third party's new kind is the likeliest unfitted part.
- **Arguments:** both tools move to System.CommandLine (ADR 0006: move what you touch; `changes/0035-adopt-before-build/impact.md` names 0034). Exit codes stay: 2 for bad arguments, with the usage text.
- **Source-text checks:** they keep being tests that walk the folders, through one helper `tests/Core/SourceWalk.cs` (all `.cs` under `src/` and `tools/*/src`, no `bin`/`obj`), each taking a root so a temp tree can prove a new file is caught. Forbidden concrete fault names come from reflection over `CardFault` subclasses, not a list.

**Build or adopt:** `System.Text.Json` for the ranges; System.CommandLine 3.0.1 (latest stable, MIT, targets netstandard2.0, pinned in the two tool projects only) for arguments. Written ourselves: the range rule and sweep (game rules), `PartLibrary` (our folder layout over `PartFolders.Find` and `PartCatalogue`; replaces the loader copies), the source walk (a Roslyn analyzer is more code than three short tests, and the fault and figure checks need exemptions by file either way).
Tech lead: adopt System.Text.Json and System.CommandLine 3.0.1; write the rule, sweep and `SourceWalk`; `PartLibrary` reuses `PartFolders.Find` and also replaces the copy in `MachineRulesTests`, 20 Dec 2026.

## Steps

Milestone 1 works end to end: the note appears in the machine check and `make check` fails on it for shipped parts.

1. **Rule and data.** Move the JSON; add `PowerRangesConfig`, `TypicalPower`, `TypicalPowerRule`; add the ranges argument to `Standard` and its callers. `PartPowerTests` uses the rule and the data file instead of its own records. Tests: `tests/Core/TypicalPowerTests.cs`, `PowerRangesConfigTests.cs`. Update `docs/model-data.md`, `docs/parts.md`, the Config README and `docs/project-structure.md` if its rows need it.
2. **Loader.** `PartLibrary` with tests (including an id in two folders); `TestParts`, `LibraryChecks`, `MachineRulesTests` (its own `part.json` loop, lines 25-40), `PartCatalogueTests` (where it only lists shipped parts), MachineCheck use it. README: replace the "comes from the first `--parts` folder" sentence. `MachineAssemblyTest.cs` reads part text through `ShopLoader` (make `ReadPart` public).
3. **Arguments, own commit.** System.CommandLine in `tools/MachineCheck` and `tools/PartBench`; `Run(args, output, error)` with `InternalsVisibleTo`. Update the `usage:` greps in `tools/tests/machine_check_test.sh` and `part_bench` tests.
4. **Sweep and strict folder.** `PartSweep`, `PerPart`, `--shipped-parts`, `--job` optional, Makefile `check-machines`. New `tools/MachineCheck/tests/PcShop.MachineCheck.Tests.csproj` (in-process runs with temp libraries), added to `PcShop.sln` and the Makefile's `test-core` and `coverage` lists with the 90/80 floor. In `machine_check_test.sh`, give each fixture part its own folder, so the sweep of one case does not see another's broken part. README *The machine check*; `DocumentedMachineCheckTests` rows for `--shipped-parts` and `typical_power.json`.
5. **Bench.** `PartBenchData`; the report item and unfitted note; `Program`, `PartBenchWindow`, `PartBenchRepo` use it. Regenerate the committed hard disk `report.md` with the bench command (its pictures are unchanged).
6. **Checks.** Picture checks over every `changes/*/reports/*/report.md` folder and every PNG in it: a PNG, over the minimum size (more than 2000 bytes, the existing `BlankPictureBytes` in `PartBenchPictureFilesTests`, which is how a blank one is caught), under 200 KB (`LargestPicture`, 0028 AC12). `SourceWalk`; move `CardFaultTests`, `PartPowerTests`, `DocumentedMachineCheckTests` (which misses `src/Controller` and `Presentation` today) and `PartBenchHasNoRulesTests` (top folder only today) onto it; `NoLiteralsTests` takes a root. Update `docs/review-rules.md` to name them.

## Verification

- **Definition of done:** Any code, Command or CLI, Data or schema

All `dotnet test` lines take `--filter FullyQualifiedName~<class>`. Local runs go through `~/.local/bin/heavy`, after a PO approves the list.

| Criterion / clause | Command | Expected |
|---|---|---|
| AC1, AC2 (R1) | `TypicalPowerTests` (core) | exactly the outliers, each with part, direction, rail, figure, range; inside/none cases empty; same figure judged by its own kind, direction and rail; called with in-memory parts and ranges only |
| AC3 (R2) | `PowerRangesConfigTests`, `PartPowerTests` | every range in `src/Game/data/typical_power.json` has a source; invalid fixtures (blank source, min > max, unknown key, missing key) are refused naming the fault; old file gone; `check-machines` passes `--rules` from that folder |
| Untestable (R2) | review against ADR 0006 | typed records, no hand parsing |
| AC4, AC5 (R3) | MachineCheck tests | outlier in a third-party library: note printed, result has no error, exit 0; a real error still exits 1; an id in two folders exits 2 naming both |
| AC6 (R4) | `TypicalPowerTests` | missing kind, rail and direction each give a note saying which; severity Note |
| AC7, AC8 (R5) | MachineCheck tests; `make check-machines` | `--shipped-parts` with an outlier or no range: exit 1, note printed; the same part under `--parts`: exit 0; real shipped library: exit 0 |
| AC9 (R6) | MachineCheck tests; `tools/tests/machine_check_test.sh` | no `--job`: notes and errors for every part, incl. an unused one; with `--job`: job blocks as before, plus the unused part's findings |
| AC10 (R6) | MachineCheck tests | `--parts` without `--job` accepted; no `--rules` exit 2; usage states the mode; malformed rules or ranges file exit 2 |
| AC11 (R7) | `PartReportTests` | NOTE (not FAIL) for outlier and for no range, fitted and unfitted; none otherwise; fitted marks equal the machine's problems |
| AC12 (R7) | `PartReportTests` over committed reports | each committed `report.md` equals the report built now, so a note shows when there is one |
| AC13 (R8) | `PartReportTests`, `make test-game FILTER=PartBenchWindowTest`; `grep -rn '"part.json"\|PartReport.Of(' tests tools/*/tests` | window's name and answers equal `PartBenchData`'s; no second loader or report builder |
| AC14 (R8) | `PartBenchToolTests` | command's output equals the text built by the same loader |
| AC15 (R9) | `PartBenchPictureFilesTests` | every report folder's PNGs exist, are PNGs, over the minimum size (more than 2000 bytes, so not blank) and under 200 KB; a temp report with a missing PNG, or one under the minimum size (blank), is reported |
| AC16 (R10) | `CardFaultTests`, `PartPowerTests`, `DocumentedMachineCheckTests`, `PartBenchHasNoRulesTests`, `NoLiteralsTests` | a new file with the forbidden pattern in a new temp location is reported, with nothing edited |
| AC17 (R10) | PR body, `docs/review-rules.md` | each removed check has a reason (none planned); replacements named |
| AC18 (R11) | `make check-pr` in CI, `make models-check` not needed (no model changes) | exit 0; 0028 AC3, AC4, AC9, AC12 and 0019 AC19 tests pass, their bite tests included |
| AC19 (R1, R3) | `DocumentedMachineCheckTests`, `make validate` | README, `docs/model-data.md`, `docs/parts.md` describe the rule, file, note and `--parts` mode |

Definition of done: *Any code*: the rows above, `make lint`, `make coverage`. *Command or CLI*: MachineCheck and PartBench run as a user would, with exit codes including failures (AC4, AC7, AC10). *Data or schema*: the config record is the schema; valid and invalid fixtures (AC3); the file's shape does not change, so no migration.

## Risks

- **Duplicate ids change behaviour:** MachineCheck and PartBench refuse (exit 2) a part id found in two `--parts` folders, as the game does; until now the first folder won. An author can no longer override a shipped part by id (Kieron, 20 Dec 2026).
- **AC9 and "prints what it printed before":** read as "job blocks unchanged; the sweep appends findings only". A broken part nobody's job uses, in a folder given to `--job` mode, now fails that run. That is what R6 asks.
- **Lone-part errors on shipped parts:** `OpeningRule` and `SlotLayoutRule` now also run on parts no shipped job fits. A finding there is a real one; report it, don't silence it.
- **System.CommandLine** changes usage and parse-error wording, and is a new package (rule 12 checks verified at build).
- **Exemptions remain** in the source walks (`*Fault*.cs`, `Card.cs`, `ShopData.cs`; the classes that hold power figures). They are exemptions, not lists of files to search: a new file is checked unless someone adds it.
- **`MachineRules.cs` stays hand-read.** `impact.md` recommends converting it in 0034; 0034 does not edit it. Engineer: leave it (Kieron, 20 Dec 2026).

## Descopes

None.
