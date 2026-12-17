# Parts

A machine part is a folder, and the game builds a machine by putting parts into the slots of other parts. This page says how to add a part or a library of parts. `docs/model-data.md` has the format of `part.json` and the named points; `docs/shop-data.md` has the job's file; `docs/pc-architecture.md` has the part model the game is heading for.

## Where parts live

```text
assets/parts/<library>/<kind>/<model>/
  build.py     draws the model in Blender
  part.json    the facts, read by the game
  model.glb    exported by tools/build_parts.sh and committed, with its .import file and textures
```

A part's id is `<library>/<kind>/<model>` (`base/power-supply/abc1`). Each of the three names is lower-case letters and digits with single hyphens. The game's own library is `base`. Today's parts are `base/case/at-desktop` (its folder also holds `cover.glb`), `base/motherboard/mb386`, `base/power-supply/abc1`, `base/fan/f80`, `base/hard-disk/hd40` and `base/graphics-card/vga16`.

A prop (bench, monitor, parts box, power cable, screw) is not a part: it lives in `assets/props/<name>/` with a `build.py` and `model.glb` and no `part.json`.

No `.blend` is committed. The Python is the source, and the exported `.glb` files stay committed so that building and testing never need Blender.

## Adding a part

1. **Make the folder** `assets/parts/<library>/<kind>/<model>/`. Copy a part of the same kind (`base/fan/f80` for a fan) and change it.
2. **Draw it in `build.py`** with `tools/models/shared.py`, at real-world size, with generic designs: no brand and no text from a real product. The origin and the turn matter, because the part is placed at its slot's point (see *Which way a slot faces* below). Label the part's root node with a `label` extra: it marks where the player's hover name goes, and a part without one is an error.
3. **Write `part.json`**: `name` (the hover name), `fits` (the kind of slot it goes in), `price` if the shop sells it, `slots` if other parts go into it, and the facts its kind requires (a fan `volumeDb`, a case `noiseReductionDb`, a hard disk `megabytes`, a graphics card `cardKind`). A kind the game does not know has only the common facts, so a new kind (memory, a CPU) needs no code. Every key and its rules are in `docs/model-data.md`, *Parts*; a missing or unknown key is an error that starts with the part's id.
4. **Export it** with `heavy tools/build_parts.sh <library folder>`, which writes `model.glb` next to `build.py`. Godot's import writes the `.import` file when the project is opened; commit both.
5. **Check it** with `heavy make models-check`, which rebuilds every `build.py` and compares each `.glb` byte for byte with the committed one.
6. **Use it** by naming its id in a job's `machine.build` or `stock`: no change to code under `src/` (`docs/shop-data.md`). Changing only the part a slot holds is a change to the job's data.

`make blend` (through `heavy`) draws every part and prop of the shipped library into `build/models.blend`, one collection each, to look at them together in Blender. It is never committed.

## Adding a library

A library is a folder of `<library>/<kind>/<model>` parts beside `assets/parts`. Add its folder to the project setting `pc_shop/shop/parts_paths`, an array of folders that defaults to `res://assets/parts` alone, and name its parts by id in a job. The game reads the setting each time a scene loads. A part id that is in two of the folders is an error that names both, so two libraries cannot shadow each other.

The tests' own library is `tests/Game/Fixtures/parts/test/` (a second motherboard, power supply, fan and hard disk); it is never exported with the game. `make models-check` checks both it and the shipped library.

## Names the player sees

A part's hover name is the `name` in its `part.json`, not a label in its model. A prop has no `part.json`, so it shows the `label` of its model. The case keeps the labels of its bits (the power switch, the vents), because it is not hovered as one piece.

## Slot types

A slot is a named point in a part's model (`slot.<name>`) with a kind of slot in its data. A part goes into a slot when its `fits` says the same kind (`PcShop.Core.SlotFit`); a slot refuses any other kind, with a reason. These are names that libraries rely on, so a new library uses them as they are:

| Slot type | Taken by | Offered by |
|---|---|---|
| `motherboard` | the motherboard | the case (`slot.motherboard`) |
| `power-supply` | the power supply | the case (`slot.power_supply`) |
| `drive-5.25` | a 5.25-inch drive, such as `base/hard-disk/hd40` | the case (`slot.bay_525_upper`, `slot.bay_525_lower`) |
| `drive-3.5` | a 3.5-inch drive | the case (`slot.bay_35`) |
| `isa` | an ISA card, such as the graphics card | the motherboard (`slot.isa.1`) |
| `fan` | the power supply's fan | the power supply (`slot.fan`) |

A case fits nowhere: it is the thing the others are fitted into.

## Which way a slot faces

A slot's point is where the fitted part's origin goes, with the point's own turn. Its up axis (+Z in Blender, +Y in Godot) points the way the part comes out: up for the motherboard, power supply and ISA slots, out of the front for the drive bays, and out of the side for the power supply's fan. Draw the part so that its own up axis points the same way, with its origin where the point goes, and it stands in the slot with no further turn.

## Power

Nothing in the game acts on power figures yet. A part's draw or supply on each rail (+5V, +12V, -5V, -12V) is stored in `part.json` as `power`, each figure with its source recorded beside it, and a test checks each against a range typical for the period. They are not in the shipped parts yet; change 0019's last milestone adds them. The parts validator (the next change) will check the power drawn against the power supplied, with part sizes against a standard size for each slot type, slots that overlap or face each other, and the real size of stacked parts.
