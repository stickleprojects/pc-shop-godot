# Plan: A folder for each part

Spec: ./spec.md

## Approach

All the models come from one 1,450-line script and one binary `models.blend`, so changes to different parts clash. The motherboard, power supply, fan and hard disk are drawn as pieces of the case, and their facts sit in the first job's file. This change gives each part its own folder and data file, and builds the machine through named slots. The next M3 changes (the real inside, refitting) build on it. Apart from one new hover name, the player sees no difference.

**Folders.** A machine part lives in `assets/parts/<library>/<kind>/<model>/`, and its id is `<library>/<kind>/<model>`. The game's own library is `base`. Things that aren't parts (bench, monitor, parts box, power cable, screw) get the same treatment without a data file, in `assets/props/<name>/`. `assets/models/` goes.

```text
assets/parts/base/power-supply/abc1/
  build.py     draws the model
  part.json    the facts
  model.glb    exported and committed, with its .import file and textures
```

Shipped parts, all in `base`: `case/at-desktop` (which also holds `cover.glb`), `motherboard/mb386`, `power-supply/abc1`, `fan/f80`, `hard-disk/hd40`, `graphics-card/vga16`.

**Part data** (example figures, not final):

```json
{ "name": "Power supply", "fits": "power-supply",
  "slots": [{ "point": "slot.fan", "takes": "fan" }],
  "power": { "supplies": { "+5V": { "amps": 20, "source": "..." } } } }
```

- `name` is what the player sees on hover ("Motherboard"). Model names, and the stats a player would compare when choosing a part, are left for later (Kieron, 17 Dec 2026).
- `price`, `fits`, `slots` and `power` are optional. `power` holds `draws` or `supplies`. The rails are +5V, +12V, -5V and -12V.
- A known kind has required facts: fan `volumeDb`, case `noiseReductionDb`, hard disk `megabytes`, graphics card `cardKind`. A kind the game doesn't know has only the common facts, so memory or a CPU can be added later without code.

**Job data.** The job names each part in its slot. Faults stay in the job, because they describe this customer's card and not the model.

```json
"machine": { "name": "386 AT", "year": 1989, "startUpSeconds": 1,
  "build": { "part": "base/case/at-desktop", "slots": {
    "slot.motherboard": { "part": "base/motherboard/mb386", "slots": {
      "slot.isa.1": { "part": "base/graphics-card/vga16", "faults": ["dead-card"] } } },
    "slot.power_supply": { "part": "base/power-supply/abc1", "slots": { "slot.fan": { "part": "base/fan/f80" } } },
    "slot.bay_525_upper": { "part": "base/hard-disk/hd40" } } } },
"stock": "base/graphics-card/vga16"
```

The job above is the first job in full, and it names only the slots that are filled. **How many slots a part has is that part's own data:** the code never assumes a number, so another case can list one bay or ten. This case's full list, in its `part.json`:

```json
"slots": [
  { "point": "slot.motherboard",   "takes": "motherboard" },
  { "point": "slot.power_supply",  "takes": "power-supply" },
  { "point": "slot.bay_525_upper",     "takes": "drive-5.25" },
  { "point": "slot.bay_525_lower",     "takes": "drive-5.25" },
  { "point": "slot.bay_35",      "takes": "drive-3.5" } ]
```

Today's hard disk model includes its 5.25-inch mounting cage, so it fits `drive-5.25`. The cage's sides reach down through the lower bay, so a second drive there would overlap it. Nothing checks for room yet (out of scope in the spec), and no job fills that bay.

**Core** reads and checks all of this and decides what fits where. It reuses `ShopJson` and `ModelDataResult`, and the existing `FanModel`, `CaseModel`, `HardDisk` and `Card` records. A slot accepts a part when its `takes` equals the part's `fits`. **Game** has one new class that walks the tree, loads each `model.glb` and puts it at its slot's point.

**Ready for separate libraries (Kieron, 17 Dec 2026).** Later, libraries such as 90s parts will be released on their own and loaded as plugins holding data and models only, with no code. This change prepares for that in two ways: the library name in every id, so two libraries can't clash, and a model build and checks that run on any library folder. Finding, loading, packaging and releasing libraries, a format version, and checking a part's size against its slot are left to later changes.

**Don't block reloading parts at runtime (Kieron, 17 Dec 2026).** Parts are embedded in the game for this change, and no reload is built. So that one can be added without rework:
- Part files and models are opened in one place each (`ShopLoader` for the data, `MachineAssembly` for the models), so a later change can read them from disk instead.
- Nothing about a part is kept in a static field. Each time the main scene starts, it reads the parts again and builds the machine from them.
- Other code gets a part's node from the assembly, never by a fixed path, so a rebuilt machine is picked up.

**Which way a slot faces.** A slot point's own up axis (+Z in Blender, +Y in Godot) points the way the fitted part comes out: up for the motherboard, power supply and ISA slots, out of the front for the drive bays, and out of the side for the power supply's fan. Each part is drawn to match. `docs/parts.md` states the rule.

**The parts validator comes next, as its own change (Kieron, 17 Dec 2026).** It will check part sizes against a standard size for each slot type, slots that overlap or face each other, the real size of stacked parts (a chip with its heatsink), and the power drawn against the power supplied. It comes before any new parts or libraries. This change only fixes the direction rule, because changing it later would mean redoing every model. Known already: the hard disk's cage reaches through the lower bay, so it will probably have to move into the case then.

**Build or adopt:** the data is checked by the existing `ShopJson` reader rather than a JSON Schema library, because it already gives errors that name the key, and the rules between files (slots, missing parts) would still need code.

## Steps

**Order (Kieron, 17 Dec 2026):** parts move into folders a few at a time, the hard disk first, so steps 2 to 6 are done part by part and the game works after each milestone. The build does not wait for 0021-test-speed; its impact is looked at when this change is ready (see Risks).

1. **Baseline, before anything moves.** Save four software-rendered frames from today's main as `tests/Game/Frames/Baselines/*.png`: the start view, cover off, cover off and turned, and from behind. Add `UnchangedLookFramesTest`, which compares them within a tolerance. Keep a copy of today's `.glb` files outside the repo for steps 2 and 3.
2. **Split the Python; change no model.** Move the shared code (`Builder`, materials, common colours, AT-standard sizes such as the C14 outline) to `tools/models/`, and each model's code, textures and own colours to its folder's `build.py`.
   - `make models [PART=<id>]` exports the `.glb` files, `make blend` writes `build/models.blend`, and `make models-check` rebuilds from the Python and compares bytes. The scripts behind them take any library folder (`LIBRARY=<folder>`; by default all of ours, the test library included).
   - Delete `make_models_blend.py`, `export_gltf.py` and `models.blend`, and ignore `*.blend`.
   - Move the `.glb`, `.import` and texture files, and update the paths in `src/Game`, `scenes/main.tscn` and the tests. Add the new Python to `ruff check`.
   - **Gate:** every moved `.glb` is byte-identical to today's.
3. **Split the case model.** The motherboard (with its ISA slot), power supply, fan and hard disk (with its cage) become models with their own origins.
   - Slot points: the case gets `slot.motherboard`, `slot.power_supply`, and one slot for each of its three drive bays: `slot.bay_525_upper` (upper 5.25-inch, where today's disk is), `slot.bay_525_lower` (lower 5.25-inch, empty) and `slot.bay_35` (3.5-inch, empty). The power supply gets `slot.fan`. `slot.isa.1` moves to the motherboard.
   - Today's case model already has four named points, left over for later use, which no code reads. They are removed, and the new slot points take over from them. The `slot.` prefix tells slots from other named points, which the check of model against data needs, and each bay's slot is named after the bay cover in front of it (Kieron, 17 Dec 2026). These are not just renames: the old points sit on the outside of the case, and a slot point sits where the fitted part's origin goes.

     | Old point in today's case model (removed) | New slot point | On |
     |---|---|---|
     | `bay_upper` | `slot.bay_525_upper` | case |
     | `bay_lower` | `slot.bay_525_lower` | case |
     | `floppy` | `slot.bay_35` | case |
     | `psu_fan` (on the back panel) | `slot.fan` (on the side of the power supply, where its fan is drawn) | power supply |
     | `slot.isa.1` (in use; name kept) | `slot.isa.1` | moves from the case to the motherboard |
     | none | `slot.motherboard`, `slot.power_supply` | case |

   - The motherboard gets the label "Motherboard".
   - **Gate:** a throwaway script shows that the assembled triangles match today's case in place and material, to 0.01 mm.
4. **Core: parts.** New files in `src/Core`: `Part`, `PartSlot`, `PartKinds` (required facts by kind), `PartPower`, `PartCatalogue` (reads a part by id through a function it is given, and refuses ids that aren't `<library>/<kind>/<model>`), `SlotFit` (the rule, with its reason) and `SlotPoints` (model points against data slots). Every error starts with the part's id.
5. **Core: the job.** `ShopData.Parse(json, catalogue)` reads `machine.build` and `stock` into a tree of fitted parts, and takes the `PowerSupply`, drives, `Card`, `FanModel` and `CaseModel` from it.
   - Errors: an unknown part, an unknown slot, a part that doesn't fit, a missing power supply, fan, card or drive, a stocked part with no price, a stocked card that isn't the fitted model (there is one card model for now), and each old-format key.
   - Rewrite `data/first_job.json` and convert the 63 invalid fixtures and the valid ones with a throwaway script, keeping what each one tests. Part fixtures go in `tests/Core/Fixtures/parts/`.
6. **Game: assembly.** New `MachineAssembly.cs` places every part, the case and graphics card included, through one method that asks `SlotFit` and `SlotPoints`.
   - `ShopLoader` reads parts from the folders in a new setting, `pc_shop/shop/parts_paths` (default `res://assets/parts`), so tests can add a library. An id found in two of the folders is an error that names it.
   - `Bench` and `BenchProps` take the case, cover, card and card slot from the assembly, not from fixed paths and names. The case leaves `main.tscn`.
   - `CardView`, `CardCarry` and the bracket screw keep their behaviour.
7. **Swap test.** Add a second library, `tests/Game/Fixtures/parts/test/`, with four parts, built by the same tool, each visibly different and with different facts, and a job that names them.
8. **Power figures.** Take each from a period manual or datasheet and record the source in `part.json`. The test holds a range and its source for each kind and rail. Starting points: the IBM AT Technical Reference (supply), [Conner's CP3044 manual](https://files.retropc.se/drivers_1/HD/CONNER/ATID/CP3044.html) (disk, about 0.7 A on +12V at spin-up), and scanned board, card and fan datasheets. If no source turns up for a figure, stop and ask Kieron rather than invent one.
9. **Export and documents.** `check_zip.sh` also requires every shipped part's `part.json` and model in `PcShop.pck`. Update `docs/model-data.md`, `docs/shop-data.md`, `docs/pc-architecture.md`, a new `docs/parts.md` (how to add a part or a library, and the slot types as names that libraries rely on), the README, `CLAUDE.md`, `assets/LICENSE.md`, and `scope_test.sh` (it reads the card's price from the job).

`build.md` holds the milestones. Until every part has moved, the job file names the moved parts and keeps the facts of the others.

## Verification

- **Definition of done:** Any code, UI, Command or CLI, Data or schema

During the build, run only the suites named here, filtered. Run `make lint` before a push, and the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `PartFoldersTests` (xUnit) walks `assets/parts` | every folder is `<library>/<kind>/<model>` with `build.py`, `part.json` and `model.glb`; all six kinds are there |
| AC2 (R2) | `PartFoldersTests` | every part loads with a name and its kind's facts; the stocked card has a price; `fits` and power per rail are read |
| AC3 (R2) | `FirstJobPartsTests`: today's values written out in the test (2.5 dB, 4.5 dB, 40 MB, £45) | equal |
| AC4 (R3) | `FirstJobPartsTests`: the job has no part-fact key at any depth; a second job with the same parts loads | pass |
| AC5 (R4) | `MachineAssemblyTest` (in engine): each of the four comes from its own `.glb`, and the case's model holds none of them | pass |
| AC6 (R4) | `PartSwapTest` (in engine, with the step 7 job): the four test parts are in their slots; the mouse over each shows its name; the fan's level is the new fan's; the start-up text shows the new disk's size and the disk LED flickers | pass, with no `src/` change in the commit that adds the parts |
| AC7 (R5) | `PartFoldersTests`: slots by name and kind for the case (all three drive bays, one for each bay cover on its front), power supply and motherboard; every part but the case says what it fits | pass |
| AC8 (R5) | `MachineAssemblyTest`: each data slot is a point in the loaded model, and the parts stand where they did (positions from today's model written out) | within 1 mm |
| AC9 (R6) | `SlotFitTests`: all five parts against every slot kind, both drive sizes included; a case with one bay and a case with ten both load | accepted only by their own; each refusal gives its reason |
| AC10 (R6) | `MachineAssemblyTest`: all five parts are recorded as placed by the one method, which refuses the card at all three drive bays. `CardFitTest`: a card dropped on the empty 3.5-inch bay with the mouse isn't fitted and goes where a missed drop goes today | pass |
| AC11 (R7) | `tools/tests/part_folders_test.sh` | no `.blend` in `git ls-files`, `.gitignore` covers it, the old script is gone. Every folder with a `build.py` under `assets/parts` and `assets/props` has its `.glb` files (the case's `cover.glb` included), each with its `.import` file, in `git ls-files`; the test fails on a copy where one is untracked |
| AC12 (R7) | `heavy make blend`, then `models_check_test.sh` opens the file and lists its models; `heavy make models-check` (laptop) | every part and prop is listed; every `.glb` matches; a changed or missing one is named, with exit 1 |
| AC13 (R8) | `part_folders_test.sh`: in a temporary clone, two branches change the Python, data and `.glb` of two different parts, then merge | no conflict; no model file outside its own part's folder |
| AC14 (R9) | `FullLoopTest`, `HoverTest`, `InsidePartsTest`, `FanSoundTest`, `PowerLightsTest` | pass; only paths, parents and the board's new name change in them |
| AC15 (R9) | `UnchangedLookFramesTest`; `make fps` on the laptop, after asking Kieron | within tolerance of step 1's frames; 60 fps or better |
| AC16 (R10) | `PartCatalogueTests` with invalid fixtures: each fact missing, of the wrong type and out of range; an unknown key, rail and bad id | each error names the part and the fact |
| AC17 (R10) | `SlotPointsTests`: both directions, and every shipped model's slots read from its `.glb` | each error names the part and the slot |
| AC18 (R10) | `ShopDataTests`: a part in the wrong slot, a part that doesn't exist, and a slot that doesn't exist | each error names the part, and the slot where there is one |
| AC19 (R11) | `PartPowerTests`: every figure has a source and is in its range; a search of `src/` finds the figures read only by the part classes | pass |
| AC20 (R11) | `PartFoldersTests`: no name or id is on the list of real brands and models | pass |
| AC21 (R12) | `release_files_test.py`: neither preset leaves out `assets/parts`. On the laptop: export both, run `check_zip.sh` on each, and run `smoke.sh` on the Linux one under xvfb | pass; the ready line shows the first job loaded |
| Reload not blocked | `PartSwapTest`: in one run, load the main scene, point the settings at the test library and its job, and load the scene again | the second scene has the new models, names and facts, with nothing left from the first |
| Slot direction | `SlotPointsTests`: each shipped slot's up axis, read from its `.glb`, points the way the rule says (written out in the test); a fixture with a slot turned the wrong way fails | pass |
| Any library | `LibraryChecks`, the shared code behind `PartFoldersTests` and `SlotPointsTests`, runs on `base` and on the `test` library, and fails on a broken library fixture. `models_check_test.sh` runs the models check on the `test` library alone | pass; the error names the library's part |
| Motherboard name | `HoverTest`: the bare board shows "Motherboard", and only the board is highlighted, not the slot or card on it | pass |
| Data row | Fixtures for valid and invalid parts and jobs; each old-format key is refused by name | pass |
| Documents | The commands in the changed documents are run; `DocumentedPartsTests` covers the new keys | pass |

## Risks

- **The look could shift slightly.** The geometry gate in step 3 and the baseline frames guard it. GitHub's Mesa version may draw a few pixels differently from the laptop's; the tolerance has to allow that and still catch a missing or moved part, which the test proves by hiding one.
- **About 60 fixtures change shape.** One could end up failing for a different reason, so each test still checks its exact error.
- **Generic node names.** Hover, sound and lights must not depend on names such as `power_supply`. The test parts use different node names, so `PartSwapTest` catches it.
- **Bug 0020 is open** on `Outlines.cs` and the outline shader, which this change doesn't touch. Whichever merges second takes main in.
- **New hover name:** "Motherboard" is the one visible change, against R9's "as before". Decided by Kieron Wray, 17 Dec 2026, to meet AC6.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"; the in-engine part took 7 min 38 s in CI on 16 Dec 2026). Decision: yes. Test speed becomes its own change (0021-test-speed), and this build no longer waits for it (Kieron, 17 Dec 2026: "we will reassess any impact of 0021 once we are ready"): start tests closer to what they check, try a faster game clock in tests, and do issue #86. Kieron Wray, 17 Dec 2026.
- The renderer ADR stays due before the real inside of the machine, as decided for 0018. This change adds no new geometry to speak of.

## Descopes

- Descope: `make models-check` and the `.blend` check run on the laptop before the PR, not in CI, because the CI runners have no Blender; CI still checks the committed `.glb` files, their slots and frames. Approved: Kieron Wray, 17 Dec 2026.
- Descope: the frame rate is measured with `make fps` on the laptop before the PR, not in CI, because GitHub's runners have no GPU. Approved: Kieron Wray, 17 Dec 2026.
- Descope: the exported game is built and checked on the laptop before the PR and by the Release workflow, not on every PR in CI, because `make check` has no export templates; CI still tests the export settings. Approved: Kieron Wray, 17 Dec 2026.
- Descope: no migration for job data in the old format because the only job file ships inside the game; old data is refused with an error that names the key, and tests cover it. Approved: Kieron Wray, 17 Dec 2026.
