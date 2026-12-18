# Plan: A stricter check that a part is recognisable

Spec: ./spec.md

## Approach

The check becomes a written protocol plus data that tests read, so it can be audited from what is committed.

- **One document, one table.** `docs/recognisable-parts.md` holds the protocol (steps, bar, negative control, failed parts, who runs it, the answer rules of AC1) and one table with a row per part: part id (node name in the first job), its README path, accepted synonyms, forbidden near-synonyms, and the control part (or "not possible" and why). The table is committed before the first agent runs and is the single source the tests read.
- **Check folders.** Each re-check lives in `changes/0030-recognisable-parts/checks/<part_id>/`: `view_N.png`, `mapping.txt` (with a reason per view), `prompt.md`, `answer.md` (the agent's reply word for word, then one line per view: `view_N: best=<text>; sure|unsure`), `control/` (same files, plus `control.md` naming the control part or "not possible: <reason>") and `result.md` (views, views naming the right kind, any confident other kind, whether the mark covered a neighbour, control outcome, verdict). The doc names these paths. Future changes use `changes/<slug>/checks/<part_id>/`.
- **Views follow features.** `tools/part_views.json` lists, per part id, four views (turn, tilt, zoom steps, reason, features shown) replacing the four hard-coded view arrays in `PartPicturesTest`. The README of each part gets a "Recognisable features" list: each feature with `view_N` or "not visible to the player". Core tests read both files.
- **The mark is the exact tint only.** `PartPicturesTest` switches the edge outline off and puts the game's own tint on `PartPicker.OwnMeshes(part)` (the tint material is made public as `PartPicker.NewTint()`; no behaviour change). Cage and disk therefore mark separately. A control run marks the control part the same way (`PART_PICTURES_MARK=<id>`, third argument of the script, written to `OUT_DIR/control`).
- **Mark check by diff.** A new frame test renders one view per part with and without the tint, and the same view with the control part marked (AC10), and records for each pair whether the two marked regions overlap (AC9), takes the changed pixels as the marked region and asserts they lie inside the screen projection of the part's own meshes. The same test marks cage and disk and asserts the regions differ and each mesh set excludes the other's.
- **Fresh agents.** Per part, one fresh `sonnet` agent is given only the committed `prompt.md` and the four picture paths, and a second the control pictures with the same prompt. Answers are copied word for word. No library is built by hand here; xUnit, GdUnit4Net and the existing frame helpers are used.
- **Order.** Drive cage and hard disk first, then the other six; `changes/0030-recognisable-parts/notes.md` lists parts in the order checked, with each result, any pair that cannot pass, and any failed part.

## Steps

Commit after each step, small and green.

1. **The protocol and its core tests.** Write `docs/recognisable-parts.md` (protocol, answer rules, synonyms and control table for the 8 parts). Add `tests/Core/RecognisablePartsTests.cs` with a loader for the table, check folders and `tools/part_views.json`: the doc statements and synonym rules (AC1), artefacts present (AC2), prompts neutral and identical apart from picture-file lines (AC3, AC4), README features against `mapping.txt` or "not visible" (AC5, AC5b), reasons, the hard disk's rear view, rear or "no features there" (AC6, AC6b), views inside the case's view limits through `OrbitView` and the case's `ModelData.ParseView` limits, with no clamp on the turn (AC7), control folders and `control.md` (AC10), the inseparable-pair statements (AC9), and each `result.md` recomputed from `answer.md` and the table (AC11, AC12, AC13 order from `notes.md`, AC14 notes entry). The checks that read check folders (AC2 to AC6b folder parts, AC9 to AC14) are added in step 3, each with the first folder it can run on, so every commit builds and passes; step 1 holds only the checks that read the document, the views file and the READMEs.
2. **The picture script and the frame test.** `tools/part_views.json` with four per-feature views for each part (the disk gets a rear view). `PartPicturesTest` reads it, marks with the tint only, writes the reason into `mapping.txt`, and writes control pictures. `tools/part_pictures.sh` takes the optional control id. A tools test checks the script and `.runsettings.frames` keep xvfb and `--audio-driver Dummy` (AC17). New `tests/Game/Frames/PartMarkFramesTest.cs` (AC8, AC8b). Add its entry and measurement to `tests/time_limits.json` if `make frames` needs it. README feature lists for the 8 parts.
3. **The re-check.** Per part, cage and disk first: run `tools/part_pictures.sh` through `~/.local/bin/heavy` (own and control pictures), commit the prompt, run the two fresh agents, commit answers word for word, write `result.md`, add the entry to `notes.md`, post the result on the PR as a comment. A part that fails is reported, not redrawn.
4. **Close.** Run the checks below, mark the PR, confirm 0028's spec reading in `notes.md` (AC19).

## Verification

- **Definition of done:** Any code, UI, Command or CLI, Data or schema

Local runs (told to Kieron before they start, each through `~/.local/bin/heavy` after the `cpu-quiet` check where heavy):

| Criterion | Command | Expected |
|---|---|---|
| AC1, AC2, AC3, AC4, AC5, AC5b, AC6, AC6b, AC7, AC10, AC11, AC12, AC13, AC14 (notes entry) | `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~RecognisablePartsTests` | all pass; run again after step 3 with the folders filled |
| AC1 (`make validate`) | `make validate` | exit 0 |
| AC8, AC8b, AC10 (pictures) | `xvfb-run -a -s "-screen 0 2048x1536x24" dotnet test PcShop.csproj -c Debug --no-build --settings .runsettings.frames --filter FullyQualifiedName~PartMarkFramesTest`, through `heavy` (real rendering, Dummy audio; `make test-game` is headless and excludes the Frames suite, so it is not used) | pass: the marked pixels sit inside the part's own meshes; disk and cage regions differ; for each part with a control, the changed pixels of its own view and of its control view differ |
| AC9 | `RecognisablePartsTests` (core): every pair whose marks overlap has the statement in each of its folders' `result.md` and `cannot pass` in `notes.md`; a pair is not claimed inseparable unless `PartMarkFramesTest` found its regions overlapping (it records the overlap per pair in `reports/`, and the test reads the committed `result.md` against it) | pass; fails if an overlapping pair lacks the statement, or one is claimed without overlap |
| AC15 | `tools/part_pictures.sh hard_disk <dir>` through `heavy` | exit 0; four 640x480 `view_N.png`, `mapping.txt`, `control/` pictures |
| AC16 | `make frames` once, at the end, through `heavy` | pass; `PartPicturesTest` ends at once without `PART_PICTURES_ID`; inside the `tests/time_limits.json` limit |
| AC17 | tools test (`make test-tools`) | script and `.runsettings.frames` keep `xvfb-run` and `--audio-driver Dummy` |
| AC12b | `gh pr view N --json comments` | one result comment per part, 8 in all |
| AC14 | `git diff origin/main --stat -- assets/parts` | no `build.py` or `.glb` changed |
| AC18 | `git diff origin/main --stat -- src/Game` | only `PartPicker.NewTint` made public; `make test-job` is proved by CI's required `check` on the build PR (it runs the full `make check` because `src/Game` changes) |
| AC19 | `notes.md` | records that 0028 starts from this change's `tools/part_pictures.sh`; this PR merges before 0028's build |

Clause coverage: each requirement clause (R1 doc contents; R2 neutral prompt and verbatim answers; R3 features, views, reasons, limits, "not visible" not counted; R4 own meshes only and "cannot pass"; R5 control and its fail rule; R6 bar; R7 all 8, order, results; R8 no `PART_PICTURES_ID` ends at once, no window, no sound; R9 no change to play) is tested by the row naming it above.

## Risks

- A fresh agent's answers vary between runs. The protocol fixes the prompt, model (`sonnet`) and synonyms before any run; a part is judged on its one committed run. A re-run is a new committed run, never a replacement.
- The tint hides parts that sit behind other parts; the views are chosen so each marked part has visible tinted pixels, and the frame test fails on an empty mark.
- The frame test adds rendering time to `make frames`; one view per part keeps it small, and a limit entry is added with its measurement if needed.
- Several parts may fail (the 0026 disk pictures showed no connector). That is the result, not a defect: they are reported, not redrawn.
- No architecture decision needed: (no ADR) the plan builds nothing a library provides; ADR 0001 (C# for game code) is not touched.

## Descopes

- Descope: AC17's "opens no visible window and plays no sound" is checked by configuration (the script and `.runsettings.frames` keep `xvfb-run` and `--audio-driver Dummy`), not by measuring that nothing was heard, because a test cannot measure silence on the laptop without a private PulseAudio rig. Approved: Kieron, 2026-12-18.
