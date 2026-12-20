# Impact: what we built by hand

Repo at `5526d41` (main, 20 Dec 2026); line counts are `wc -l`. Nothing here was run or migrated; savings are not estimated. "Move when touched" means the change that next works in that area moves it, including 0031's moves. The order (the PO relayed Kieron's agreement, 20 Dec): this change first, then the restructure, whose moves carry each area onto the libraries. A library swap is its own commit, apart from the plain move. "Core?" means the package needs an ADR amendment first (ADR 0006, *Decided*).

## Worth moving

| What, where | Lines | Instead | Cost and risk | Value | Recommendation |
|---|---|---|---|---|---|
| Strict JSON reader `src/Core/ShopJson.cs`, and the key-by-key mapping in `ShopData.cs` (486), `MachineRules.cs` (195), `PartCatalogue.cs` (139), `PartKinds.cs` (66), `AudioSequence.cs` (67), `PartPower.cs` (59) | 195 + mapping | `System.Text.Json` typed records with `required` and `JsonUnmappedMemberHandling.Disallow` (BCL, so no Core question). Value checks (positive, not blank, known rail, cross-file) stay ours | **High.** 117 fixtures in `tests/Core/Fixtures/shop/invalid`, asserted to name the key (`ShopDataTests.cs:495`); library messages are worded differently and may name it less well. Not tried yet | **High.** Every new data file or key adds hand mapping | **Move when touched**, smallest reader first, to learn what happens to the messages. New readers are typed from now |
| Test model readers and writers: `tests/Core/GlbModel.cs` (244; its transforms at 196-219 copy `GlbBounds.cs:190-228`), `BoxGlb.cs` (112), `TinyGlb.cs` (52, JSON built by string, `:37`), glTF headers read again in `NoLiteralsTests.cs:57` and `GlbBoundsTests.cs:222` | 400+ | SharpGLTF, test projects only | Medium. No Core question. `GlbBoundsTests.cs:219` is a deliberately independent read (0027 AC11) and must stay independent | Medium-high: several readers and writers become one library | **Move when 0031 moves these tests** |
| glTF reader `src/Core/GlbBounds.cs` | 235 | SharpGLTF.Core (**Core?**) | Medium. Keep its refusals (it rejects `matrix`); load cost unknown | Medium. It works, and reads only boxes and node places | **Keep for now**; move when a change needs more from a model |
| WAV reader `src/Core/WavFile.cs`, used by `tools/tone_check` and tests, not the game | 103 | NAudio.Core `WaveFileReader`, in the tool (not checked on Linux) | Low. Refusals to keep | Low-medium: also takes tool code out of Core | **Move when 0031 moves it** out of Core |
| Argument loop `tools/MachineCheck/Program.cs:36-70`; `tools/PartBench/Program.cs` on #184 (not checked line by line) | ~35 each | System.CommandLine | Low; usage text changes | Medium: two tools, more flags coming | **Move when touched** (0034 touches both) |
| PNG writers `tools/make_cursors.py:112-126`, `make_palette_lut.py:56-68` | ~15 each | Pillow (already used by `make_font.py`) | Low; output bytes change, so assets are regenerated and checked | Low | **Move when touched** |
| Hand `sys.argv` in `tools/make_beep.py`, `make_fan.py`, `make_palette*.py`, `make_font.py`, `time_limits.py`, `test_times.py`, `orphan_check.py`, `coverage_table.py` | small | `argparse` | Low | Low | **Move when touched** |

## Stored shape: config records (ADR 0006)

The first row above is also the chance to give each file's shape a type. None exists today.

| Config record | Read today by | Maps to | When |
|---|---|---|---|
| `MachineConfig`: name, year, start-up seconds, and the tree of part id, slot, children, faults | `ShopData.cs:169-175` (`ReadBuild`) | `MachineInfo`, `MachineParts`, `FittedPart` (`FittedPart.cs:12`) | First change to edit how a machine is read; 0032 adds to the job file, so check there |
| `JobConfig`: the rest of a job file, holding a `MachineConfig` | `ShopData.cs:160-196` | `ShopData` | With `MachineConfig`, or after |
| `PartConfig` (`part.json`) | `PartCatalogue.cs`, `PartKinds.cs`, `PartPower.cs` | `Part` and its kinds | When touched; a third party's format, so keys do not change |
| `MachineRulesConfig`, `AudioSequenceConfig` | `MachineRules.cs`, `AudioSequence.cs` | the same names | 0034 for the rules (below) |

All go in `src/Core/Config/` (`PcShop.Core.Config`). Against 0031 (`docs/project-structure.md` on `build/0031-project-layout`): its areas have no config namespace, and `NamespaceTests` fails a listed namespace with no folder, so the row arrives with the first record. As its moves reach the readers, the readers go to `Core`'s areas and become typed; the records are new code and go in `Config`. The file formats do not change. A save game would reuse `MachineConfig` (ADR 0006, *Decided*).

## Copies of our own logic (no library; ADR 0006 step 2)

| What | Recommendation |
|---|---|
| `tests/Core/MachineRulesTests.cs:25-40` re-applies the slot-type rule over every `part.json` | Ask the production rule; with 0034 |
| `tests/Core/typical_power.json` read only by `PartPowerTests.cs` | 0034 (#191) moves the rule into production |
| 0028's own part loading (`tests/Core/PartBenchRepo.cs`, on #184) | 0034 (#191) already covers it |
| `tools/part_views.json` read by `tests/Core/RecognisablePartsTests.cs:242` and `tests/Game/Support/PartViewsFile.cs` | One reader, when 0031 moves the game tests |
| `RepoRoot()` in five test files; id-to-path `Replace` in about a dozen places in `tests/Core` | One shared test helper, when 0031 splits the tests |
| `ToneCheck.cs:156-165` repeats the loop in `Loudness.cs:32-38` | Tidy when touched |

## Kept, with the reason

| What | Reason |
|---|---|
| `RayBox.cs` | Godot's C# `Aabb` has no ray test (ADR 0001, Amendment 1) |
| `CaseBounds.cs`, `HandHold.cs`, `OrbitView.cs`, `Pcm16.cs` | Already use `Aabb.Merge`, `Basis`, `Math` and `BinaryPrimitives`; what is left is game behaviour |
| `Loudness.cs`, `ToneCheck.cs`, `ToneEnvelope.cs`, `WhirrCheck.cs`, the sound synthesis in Core and `tools/make_*.py` | Small, and about our own sounds; a signal library would be more to learn than it saves |
| `Palette.cs` (`.gpl` reader) | No common library for the format found; 81 lines |
| `NoLiteralsTests.cs` beside PCS0001 | Different checks: it finds the models' own values, even as constants |
| `tools/coverage_table.py` regex over C# | Small; Roslyn would mean a .NET tool for it |
| `tools/board.py` pagination (`:196-209`, `:273-286`) | `gh` 2.46 here has no `--slurp` |
| Pixel loops in `tests/Game/Frames` | `Image.ComputeImageMetrics` gives max and mean error, not how many pixels differ |
| `tests/Game/Support/Wait.cs`, `tools/watch_pr.py` polling | Ours by rule (PCS0002, *Watching PRs*) |
| `EngineSpeedTests.cs:33-38` reading `time_limits.json` | Five lines, in another language from `time_limits.py` |

No CSV reading or writing was found on main or #184, so CsvHelper has no use today.

## For 0034

Its ranges are a new data file or new keys in `data/machine_rules.json`. Read them with typed `System.Text.Json`, not more `ShopJson`. Recommended: convert the whole of `MachineRules.cs`'s reading while there; it is that change's area and the trial the first row needs. If the new messages are worse, record that here and in ADR 0006. Its argument parsing is the System.CommandLine row.
