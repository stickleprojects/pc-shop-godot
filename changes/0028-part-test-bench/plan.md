# Plan: A test bench for single parts

Spec: ./spec.md

## Approach

A plain core builds the report, a thin command writes it, and the pictures come from two places. The core (`src/Core`, xUnit) holds all logic; nothing in the bench is a rule of its own.

- **`PartReport` (core).** Given a part id, a `PartCatalogue`, 0027's `MachineConditions` and the first job's machine as the pretend PC, it builds one record: the part's size (from its `.glb`, `GlbBounds`) against its slot's opening, what it plugs into (the slot it is fitted in) and its own slots with what each takes (`Part.Slots`, `PartSlot.Takes`), the power it draws (`PartPower`), and one answer per `PostStage`, in `PowerOnChecks.Stages` order, from `Machine.AnswerAt` on a pretend `Machine` built around the part. **Marks** are never computed by the bench: each checkable item is marked from the `MachineProblem`s that `FittedPart.Problems(conditions)` returns for the part (Error = fail with 0027's message, Note = note, none = pass). A part that is in the job is looked up there; a part that is not (the test library's) is fitted into the first slot of the pretend case that takes its kind, by one small core helper.
- **`PartReportText` (core)** renders it as markdown: facts unmarked, checkable items `PASS` / `FAIL` / `NOTE`, links to the pictures, and no word of the part being healthy or not as a whole.
- **The command: `tools/part_bench.sh PART_ID [OUT_DIR]`.** It builds, runs the part-alone picture test under `xvfb-run` with `--audio-driver Dummy` (as `tools/part_pictures.sh` does), then runs `tools/PartBench` (a console project beside `tools/MachineCheck`, same style) that reads the part from its folder and writes `report.md`. Exit 0 whenever the report was written; non-zero, naming the id, for an unknown id. Default `OUT_DIR` is `changes/<slug>/reports/<part-id>/`. Parts are only read (R8).
- **Pictures of the part alone** come from a new frame test `PartBenchPicturesTest` in the bench's own small scene (the part on a neutral floor, the game's lighting, 640x480, four angles: front, left, right, above; set by this plan), env-driven like `PartPicturesTest`, ending at once without its variable so `make frames` is not slowed. PNGs under 200 KB each (the limit this plan sets for AC12); a test fails above it.
- **Pictures of the part in place** use `tools/part_pictures.sh` as 0030's build leaves it, in the **last milestone only**. Kieron's decision, PO terminal, 18 Dec 2026 ~16:30: "build the parts of 0028 that can be built without 0030". 0030 rewrites that script; spec AC3's "unchanged" therefore means unchanged from 0030's merged version (the reading 0030's merged spec AC19 gives: "the 0028 spec's statement that the picture script is unchanged is read as unchanged by 0028"), checked by `git diff <0030 merge>.. -- tools/part_pictures.sh` being empty. This plan and its build never touch `tools/part_pictures.sh` or `PartPicturesTest`.
- **The window (R14)** is a later milestone: a scene opened by `make bench PART=<id>` (needs Kieron's OK before any live window; its tests are headless in-engine).
- **Build or adopt:** no library is built by hand; markdown is plain text, PNGs come from Godot, xUnit and GdUnit4Net as everywhere else. No new dependency.

## Steps

MVP first: milestone 1 gives a real, committed report for the hard disk that can be read and tried. One PR per milestone, each green on its own, milestone M3.

1. **M1: the report, no pictures.** `src/Core/PartReport.cs`, `PartReportText.cs`; `tools/PartBench/` (+ csproj in the solution); `tools/part_bench.sh` (facts only at this point); core tests `PartReportTests` (AC5 to AC9, AC10 on the tool, AC14 exit code). Commit the hard disk's `report.md` under `changes/0028-part-test-bench/reports/base-hard-disk-hd40/`. Tries: R1, R3 to R10 (markdown), AC1 (exit codes), AC2, AC5 to AC10.
2. **M2: pictures of the part alone.** `PartBenchPicturesTest` (frame test), `tools/part_bench.sh` calls it, report links four PNGs; a core test checks files exist, are PNG, not blank, under 200 KB and linked (AC12, AC3 alone half); a frame check that two runs agree within the frame suites' tolerance (AC4). Re-commit the hard disk's report with pictures.
3. **M3: other parts, PR template, docs.** The command for the test library's second part and for the graphics card with a fault (AC11); `.github/pull_request_template.md` (new, three lines, AC13; a file under `.github/`, named in the PR body; not a workflow); README and `CLAUDE.md` text (AC15, AC17: command, report folder, checklist line, window as a later milestone); `make check` chain and workflows do not call the command (AC15).
4. **M4: the window (R14).** `make bench PART=<id>`: opens one part, turn by mouse, step through the start-up checks, no other control; in-engine GdUnit4Net test (AC16), headless. The README says how to open it. Any live window needs Kieron's OK first.
5. **M5: pictures in place, after 0030's build PR has merged.** Start only when it has. Merge main, call `tools/part_pictures.sh` (unchanged from 0030) from `tools/part_bench.sh` for the in-place half, link at least four angles in the report, re-commit the hard disk's report, and check AC3 (picture script unchanged since 0030's merge), AC4 and AC12 for these pictures. If 0030 merges earlier, this milestone may move up.

## Verification

- **Definition of done:** Any code, Command or CLI, Docs only, UI

Docs only covers the README, `CLAUDE.md` and the PR template; UI covers the window in M4.

Local runs go to a PO agent first, heavy ones through `~/.local/bin/heavy` after the `cpu-quiet` check.

| Criterion | Command | Expected |
|---|---|---|
| AC5 to AC9, AC14 (exit code) | `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PartReport` | pass; each fails if the figure, mark or answer order is wrong (too-wide part, part with a deliberate 0027 problem, a 0027 note, part with fitted parts, zero-power part, faulty card) |
| AC1, AC2, AC10, AC11 | the same filter on a test that runs `tools/PartBench` as a user would (hard disk, a bad id, a part with a problem, the second part), checking output files, exit code and that the part's folder is byte for byte unchanged | pass |
| AC1 (no window, no sound) | tools test (`make test-tools`): `tools/part_bench.sh` keeps `xvfb-run` and `--audio-driver Dummy` | pass |
| AC8 (no whole-part verdict) | a core test `PartReportWordingTests` renders the report for the hard disk and for a faulty card and fails on any whole-part verdict wording (healthy, not healthy, OK, all pass), proved to bite by a fixture text that contains one | pass; fails if the text gains a verdict |
| AC9 (no rules of its own) | a core test `PartBenchHasNoRulesTests` reads `src/Core/PartReport*.cs` and `tools/PartBench/*.cs` and fails on any comparison of a size, slot or power figure (a `<`, `>`, `<=`, `>=` or `==` on `GlbBounds` sizes, `PartSlot`, `PartPower` amps) outside the one call to `FittedPart.Problems`; it is proved to bite by a fixture file with such a comparison that it must flag. The review (`docs/review-rules.md`) is the second check | pass; fails if a rule is added to the bench |
| AC3 (alone), AC4, AC12 | core test over the committed hard disk report (files, PNG, not blank, at least three angles of each kind, under 200 KB, links resolve) and `PartBenchPicturesTest` through `heavy` with xvfb (two runs agree within the frame tolerance) | pass |
| AC3 (in place), AC4, AC12 (M5) | the same tests on the in-place pictures, and `git diff <0030 merge> -- tools/part_pictures.sh` | pass, diff empty |
| AC13, AC15, AC17 | `make check-docs` (core tests read the README, `CLAUDE.md`, the template, the Makefile `check` chain and the workflows) | pass |
| AC16 (M4) | `make test-game FILTER=PartBench`, headless | pass |
| everything, once before each PR | `make validate`, `make lint`; `make check-pr` is what CI runs | pass |

Clause coverage: R1 to R15 each have a row above; R11's "does not ask for a playthrough" and R12's "a fail does not fail a PR" are tested by the template test (AC13) and the exit-code test (AC14). R16 holds (0026 and 0027 are merged).

## Risks

- The "pretend PC" is the first job's machine, so a part the job does not hold is fitted by the small helper; if it cannot find a slot the report says so and still exits 0.
- Start-up answers exist for the card only (nothing else can fail yet); other parts show the stage as passing or "not this part's stage", never a whole-part verdict.
- 0030 may change `tools/part_pictures.sh`'s arguments before merging; M5 is written after it merges.
- AC1's silence is checked by the script's configuration (xvfb, Dummy audio), as the spec's own wording says, not by measuring sound; flagged for the PO in the PR.
- No architecture decision needed: (no ADR) ADR 0001 is untouched; nothing a library provides is built by hand.

## Descopes

None.
