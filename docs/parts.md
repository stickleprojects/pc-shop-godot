# Parts

A machine part is a folder, and the game builds a machine by putting parts into the slots of other parts. This page says how to add a part or a library of parts. `docs/model-data.md` has the format of `part.json` and the named points; `docs/shop-data.md` has the job's file; `docs/pc-architecture.md` has the part model the game is heading for.

## Where parts live

```text
src/Game/assets/parts/<library>/<kind>/<model>/
  build.py     draws the model in Blender
  part.json    the facts, read by the game
  model.glb    exported by tools/build_parts.sh and committed, with its .import file and textures
```

A part's id is `<library>/<kind>/<model>` (`base/power-supply/abc1`). Each of the three names is lower-case letters and digits with single hyphens. The game's own library is `base`. Today's parts are `base/case/at-desktop` (its folder also holds `cover.glb`), `base/motherboard/mb386`, `base/power-supply/abc1`, `base/fan/f80`, `base/hard-disk/hd40` and `base/graphics-card/vga16`.

A prop (bench, monitor, parts box, power cable, screw) is not a part: it lives in `src/Game/assets/props/<name>/` with a `build.py` and `model.glb` and no `part.json`.

No `.blend` is committed. The Python is the source, and the exported `.glb` files stay committed so that building and testing never need Blender.

## Adding a part

1. **Make the folder** `src/Game/assets/parts/<library>/<kind>/<model>/`. Copy a part of the same kind (`base/fan/f80` for a fan) and change it.
2. **Draw it in `build.py`** with `tools/models/shared.py`, at real-world size, with generic designs: no brand and no text from a real product. The origin and the turn matter, because the part is placed at its slot's point (see *Which way a slot faces* below). Label the part's root node with a `label` extra: it marks where the player's hover name goes, and a part without one is an error.
3. **Write `part.json`**: `name` (the hover name), `fits` (the kind of slot it goes in), `price` if the shop sells it, `slots` if other parts go into it, `pieces` if the part holds a part of its own in its folder (*A piece held in its parent's folder* below), and the facts its kind requires (a fan `volumeDb`, a case `noiseReductionDb`, a hard disk `megabytes`, a graphics card `cardKind`). A kind the game does not know has only the common facts, so a new kind (memory, a CPU) needs no code. Every key and its rules are in `docs/model-data.md`, *Parts*; a missing or unknown key is an error that starts with the part's id.
4. **Export it** with `heavy tools/build_parts.sh <library folder>`, which writes `model.glb` next to `build.py`. Godot's import writes the `.import` file when the project is opened; commit both.
5. **Check it** with `heavy make models-check`, which rebuilds every `build.py` and compares each `.glb` byte for byte with the committed one.
6. **Use it** by naming its id in a job's `machine.build` or `stock`: no change to code under `src/` (`docs/shop-data.md`). Changing only the part a slot holds is a change to the job's data.

`make blend` (through `heavy`) draws every part and prop of the shipped library into `build/models.blend`, one collection each, to look at them together in Blender. It is never committed.

## A piece held in its parent's folder

Some things are a part of their own but are made in their parent's model, such as the ISA slot on the motherboard: the slot is where a card stands, and it is a box of its own, 8 mm tall, over a plate 4 mm thick. A part lists such a thing under `pieces` in its `part.json` (`docs/model-data.md`, *Parts*), and the check treats it as a part of the tree with no id of its own:

- `node` is the labelled node of the part's own `model.glb` that is the piece (the motherboard's `isa_slot`), and the piece's `slots` are the slots that node has: the card goes in the piece's slot (`slot.isa.1`), not in the plate's. A point is in `slots` or in a piece, never both.
- No box and no place is written in the data: the piece's box and place are those of its node in the model, and the part's own box is its model without its pieces (the motherboard's is its plate alone). Each piece is a box of its own, so a supply standing at the plate's level is not run into by the socket's height, and a card in the socket is held by the piece.
- `removable` must be given and must be `false`: a piece cannot be taken out of its parent yet, and `true` is an error that says it is not supported. The key is there so that pieces can grow into parts that can be taken out and replaced later.

## Adding a library

A library is a folder of `<library>/<kind>/<model>` parts beside `src/Game/assets/parts`. Add its folder to the project setting `pc_shop/shop/parts_paths`, an array of folders that defaults to `res://assets/parts` alone, and name its parts by id in a job. The game reads the setting each time a scene loads. A part id that is in two of the folders is an error that names both, so two libraries cannot shadow each other.

The tests' own library is `tests/InEngine/Fixtures/parts/test/` (a second motherboard, power supply, fan and hard disk); it is never exported with the game. `make models-check` checks both it and the shipped library.

## Names the player sees

A part's hover name is the `name` in its `part.json`, not a label in its model. A prop has no `part.json`, so it shows the `label` of its model. The case keeps the labels of its bits (the power switch, the vents), because it is not hovered as one piece.

## Slot types

A slot is a named point in a part's model (`slot.<name>`) with a kind of slot in its data. A part goes into a slot when its `fits` says the same kind (`PcShop.Core.Parts.SlotFit`); a slot refuses any other kind, with a reason. These are names that libraries rely on, so a new library uses them as they are:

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

Nothing in the game acts on power figures yet: the game stores and checks them (`PcShop.Core.Parts.PartPower`, `PartPowerTests`). A part's draw or supply on each rail (`+5V`, `+12V`, `-5V`, `-12V`) is its `power` in `part.json` (format: `docs/model-data.md`), and every figure carries its `source` in the file: a real period manual or data sheet, the place in it and what the figure is there. A figure with no trustworthy source is left out, never guessed. Part names, brands and model numbers stay our own inventions; only the amperes come from the references.

Loading refuses a figure with no source, and `PartPowerTests` checks that every figure lies within the range `src/Game/data/typical_power.json` holds as typical for the period for that kind of part, direction and rail, with the source of the range beside it, and that the shipped machine draws no more than its power supply gives. A new kind of part, or a rail a kind has not used before, needs an entry there with its source.

The machine check applies the same ranges to every part (`TypicalPowerRule`, over `PcShop.Core.Checks.TypicalPower`), for a part of any library: a figure outside its range, or on a kind, direction or rail with no recorded range, is printed as a **note**, never an error; only the shipped library (`--shipped-parts`, `make check-machines`) fails on it. Every part in the folders given to the check is asked, whether or not a job uses it (README, *The machine check*). It is a plausibility note on one part, not a power model: what the parts draw against what the supply gives is `PowerRule`'s.

The shipped figures:

| Part | Rail | Figure | Source |
|---|---|---|---|
| `base/power-supply/abc1` | +5V, +12V, -5V, -12V (supplies) | 19.8 A, 7.3 A, 0.3 A, 0.3 A | IBM PC AT (5170) Technical Reference, power supply: the maximum of each line, as quoted at minuszerodegrees.net (`5170_psu_line_ratings.htm`). The page is a quotation of the reference, not a scan of it. |
| `base/hard-disk/hd40` | +12V (draws) | 0.7 A | Conner CP3044 Product Manual, Rev. II, October 1990, section 3.5: the average over spin-up (idle 0.1 A, up to 0.9 A for 500 microseconds). |
| `base/hard-disk/hd40` | +5V (draws) | 0.18 A | The same, at spin-up (idle 0.16 A). |
| `base/graphics-card/vga16` | +5V (draws) | 0.75 A | Paradise VGA Plus Card Specifications, 1988 (document 09880314), Electrical: nominal current demand. |
| `base/motherboard/mb386`, `base/fan/f80` | | none | No period source found for a 386 board's draw or a fan's; left out until one is (a fan's draw is part of its supply's load anyway). |

The parts validator (the next change) will check the power drawn against the power supplied, with part sizes against a standard size for each slot type, slots that overlap or face each other, and the real size of stacked parts.
