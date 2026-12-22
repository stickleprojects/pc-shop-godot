# Model data

The game reads positions, limits and names from the models, not from code. Each model is drawn by the
`build.py` in its own folder and exported to its `model.glb` (committed) by `tools/build_parts.sh`: a part in `src/Game/assets/parts/<library>/<kind>/<model>/`
(0019: the hard disk, power supply, fan, motherboard, graphics card and case) and a prop in `src/Game/assets/props/<name>/` (the bench, monitor, parts box,
power cable and screw). They share the drawing code in `tools/models/shared.py`. No `.blend` is committed: `make blend` draws all of them into
`build/models.blend`, to look at together.
`docs/parts.md` says how to add a part or a library. `PcShop.Core.Parts.ModelData` validates the values below; each parser returns
a value or an error that names the key.

## Parts

A machine part that has been moved into its own folder lives in `src/Game/assets/parts/<library>/<kind>/<model>/`, and its id is
`<library>/<kind>/<model>` (`base/hard-disk/hd40`, `base/drive-cage/cage525`, `base/floppy-drive/fd35`, `base/power-supply/abc1`, `base/fan/f80`, `base/motherboard/mb386`, `base/cpu/c386`, `base/memory/simm1m`, `base/graphics-card/vga16`, `base/drive-controller/dc16`, `base/case/at-desktop`; each name is lower-case letters and digits with single hyphens). The game's own library is
`base`. The folder holds:

| File | What |
|---|---|
| `build.py` | Draws the model in Blender (`blender -b --factory-startup --python build.py -- OUT_DIR` writes `OUT_DIR/model.glb`). It uses `tools/models/shared.py`, whose `add_empty` makes a named point (the part's own slots). |
| `part.json` | The part's facts (below). |
| `model.glb` | The exported model, committed, with its `.import` file. A case's folder also holds `cover.glb`, the cover, which its `build.py` draws too. |

`part.json` is read by `PcShop.Core.Parts.PartCatalogue`, which refuses a missing or unknown key, with an error that starts with the part's id
(`base/hard-disk/hd40: 'megabytes' must be more than 0`):

| Key | Value | Meaning |
|---|---|---|
| `name` | non-empty text | What the player sees when the part is hovered (`Hard disk`). Parts take their hover name from here, not from the model (see *Hover names* below). |
| `fits` | non-empty text | The kind of slot the part goes in (`drive-5.25`). A slot takes a part when the slot's kind and this are the same (`PcShop.Core.Parts.SlotFit`). Required for every part but a case, which is the thing the others are fitted into and fits nowhere (the desk takes it, by the chassis's own rule: change 0036). |
| `price` | whole number, more than 0, optional | What the part costs in pounds when the shop sells it: the graphics card's is the stock panel's price. |
| `screws` | whole number of 1 or more, optional | How many screws hold the part in the machine (change 0036): the cage, the hard disk and the floppy drive each have 2, the power supply 4 and the motherboard 6. The chassis gives the part that many screws, in, at its place; the part is held until all are out and held again when they are done up. A part without it has none. The model needs that many points (below), except the power supply and the motherboard, whose screws are not drawn yet. |
| `inTheWay` | list of kinds of slot, optional | The kinds of slot whose parts must be out before this part can be taken out (change 0036): the parts that hold it down by being in its way. The motherboard lists `isa`, `drive-5.25`, `drive-3.5` and `power-supply` (every other part, for now; 0038, cables, refines it). The chassis refuses the take-out with a reason while a part is fitted in a slot of any listed kind. |
| `slots` | list of at least one `{ "point", "takes" }`, optional | The part's own slots, where other parts go in it. `point` is the slot's name, starts with `slot.` and is the name of a point in the part's model (`slot.fan`); a name is used once. `takes` is the kind of slot it is: a part goes in when its `fits` says the same. Most parts have none. |
| `pieces` | list of at least one `{ "node", "name", "removable", "slots" }`, optional | The parts this part holds in its own folder (`PcShop.Core.Parts.PartPiece`): a labelled node of its own model that is a part of its own, such as a motherboard's ISA slot. `node` is the node's name in `model.glb`; `name` is what the player sees under the pointer (`ISA slot`); `removable` is required, and only `false` is accepted for now (`true` is an error that says it is not supported yet); `slots` is at least one `{ "point", "takes" }`, read like the part's own, and those slots are the piece's, not the part's: a point is in `slots` or in one piece, never two lists. A piece has no `fits`, price, folder or id of its own (in messages its id is `<part id>#<node>`, `base/motherboard/mb386#isa_slot`), and no box or place in the data: its box and place are the node's, read from the model, and the part's own box is its model without its pieces (`docs/parts.md`, *A piece held in its parent's folder*). A node the model lacks, a name used twice and an unknown key are errors that start with the part's id and name the key. |
| `megabytes` | whole number, more than 0 | A hard disk only (the kind `hard-disk` in the id): how much it holds. The start-up text shows it. |
| `kilobytes` | whole number, more than 0 | A memory module (the kind `memory`) or a floppy drive (the kind `floppy-drive`): how much it holds, in kilobytes. The start-up text's memory count is the sum of the modules' `kilobytes`, and each floppy drive's line shows its own. |
| `noiseReductionDb` | number, 0 or more | A case only (the kind `case`): how many decibels quieter the fan is with the cover on than with it off. |
| `cardKind` | text, `vga` | A graphics card only (the kind `graphics-card`): which kind of card it is. A kind the game does not know is an error. |
| `volumeDb` | number, 0 or more | A fan only (the kind `fan`): how loud it is with the case's cover off, in decibels relative to `src/Game/assets/sounds/fan.wav` as it is (`0` plays the file unchanged, `2.5` is 2.5 dB louder). With the cover on, the case's noise reduction is taken off it (`PcShop.Core.Audio.FanLevel`). |
| `connectors` | list of at least one `{ "id", "label", "spareLabel", "kind", "point", "role", "rails" }`, optional | Where cables plug in to the part (change 0038; `PcShop.Core.Cables.ConnectorSpec`). `id` is the connector's name on the part, used once; `label` is what the pointer reads on the connector, the part and what plugs in there (`Floppy drive: power`); `spareLabel` (optional) is what it reads instead while the machine has no cable for it (`Spare drive power`); `kind` is the kind of plug it takes (`p8`, `p9`, `drive-power` for the supply's outlets, `drive-power-molex` for a hard disk, `drive-power-berg` for a floppy drive, `floppy-ribbon`, `disk-ribbon`: a plug goes only in a connector of its own kind, and every kind has a cable type in `data/cables.json`); `point` starts with `connector.` and is the name of a point in the part's model (a named empty added in the `build.py`, like a slot's), checked in both directions as slots are; the point's up axis points the way the cable leaves. `role` is `source` for a connector that feeds its cable (the supply's outlets, the controller card's headers) and `sink` (the default) for one that takes what the cable carries; `rails` (optional) names the power rails the connector carries into the part. |
| `power` | object, optional | What the part draws or supplies on each rail (`PcShop.Core.Parts.PartPower`). It holds `draws` (what the part takes from each rail it uses), `supplies` (the most it can give on each rail), or both; at least one. Each holds one or more rails, named `+5V`, `+12V`, `-5V` or `-12V` (any other name is an error), and each rail is `{ "amps", "source" }`: `amps` a number more than 0, in amperes, and `source` a non-empty text naming the period manual or data sheet the figure comes from, where in it, and what the figure is there (typical, peak or maximum). The game stores and checks the figures; in play only the names of the rails a card draws are read (`Part.DrawnRails`: the board feeds a card with them, change 0038), never the amperes (`PartPowerTests` searches `src/` for who reads them). |

A part of a kind the game does not know has only `name`, `fits`, perhaps `price`, `slots` and `power`. The shipped figures are the power supply's limit on each rail (`base/power-supply/abc1`, the IBM PC AT's), the hard disk's draw (`base/hard-disk/hd40`, Conner CP3044's: +12V at spin-up, +5V) and the graphics card's +5V (`base/graphics-card/vga16`, Paradise VGA Plus's); the motherboard and the fan have none yet (`docs/parts.md`, *Power*). Each figure lies within the range `src/Game/data/typical_power.json` records as typical for the period, for that kind of part, direction and rail, with the source of the range beside it (`kinds.<kind>.<draws|supplies>.<rail>` with `min`, `max` and `source`; read by `PcShop.Core.Config.PowerRangesConfig` from the folder of the machine rules). A figure outside its range, or with none recorded, is a note of the machine check, never an error. A part's slots are read from its `part.json`, checked against the slot points in its model in both directions (`PcShop.Core.Parts.SlotPoints`), and filled by the same one method at every depth (`PcShop.Game.Chassis.MachineAssembly`): the power supply goes in the case's `slot.power_supply`, and the fan in the power supply's own `slot.fan`. The case's slots are in its own `part.json` like any part's. The case's folder also holds `cover.glb`, drawn by the case's `build.py` (a case is the one part with a second model: the game looks for `cover.glb` beside `model.glb`).

**Which way a slot faces.** A slot's point is where the fitted part's origin goes, with the point's own turn: its up axis (+Z in Blender, +Y in
Godot) points the way the part comes out. For a drive bay that is out of the front of the case, so a part for it is drawn with its up axis out of
its front. The part is parented to the point, so it stands at the point's whole transform.

**The power supply** (`base/power-supply/abc1`, label "Power supply"): a steel box 0.172 x 0.1405 x 0.085 m, with its C14 mains inlet (the shroud and three pins, see 0017 below) on its back; its origin is the middle of the box and its up axis points up, as the case's `slot.power_supply` does. It fits `power-supply` and has one slot, `slot.fan`, a point in its model at the middle of its right side face whose up axis points out of the side. Its back face is against the case's back panel, and the shroud reaches out through the panel's hole. Every power supply model also has a point `point.mains`, at the middle of the inlet's outer face: the plugged mains cable is put there.

**The fan** (`base/fan/f80`, label "Power supply fan", `volumeDb` 2.5): a still grille, two crossed blade bars and a hub, 0.068 m across, drawn flat on the power supply's side face; its origin is the middle of the grille and its up axis points out of the power supply's side, as `slot.fan` does. It fits `fan`. It is look-only: the game plays the fan's sound, at the level the fan's `volumeDb` and the case give.

**The drive cage** (`base/drive-cage/cage525`, label "Drive cage"): a plain steel mounting frame 0.150 x 0.104 x 0.152 m (width, height, depth) that fills the case's upper 5.25-inch bay and holds one 3.5-inch drive; its origin is the middle of its bay and its up axis points out of the front. It fits `drive-5.25` and has one slot, `slot.drive_35` (`drive-3.5`), a point in its model where the disk's origin goes. It is a container in `src/Game/data/machine_rules.json`: the machine check does not compare its box with the disk in it.

**The hard disk** (`base/hard-disk/hd40`, label "Hard disk", `megabytes` 40): a 3.5-inch steel disk, 0.101 x 0.152 x 0.035 m, with its label strip and gold connector end, standing in the cage's `slot.drive_35`; its origin is the middle of the disk and its up axis points out of the front. It fits `drive-3.5`.

**The floppy drive** (`base/floppy-drive/fd35`, label "Floppy drive", `kilobytes` 1440): a 3.5-inch drive 0.1016 m (4 in) wide with a bezel that stands in front of the case's front plane, a disk slot, an eject button and an activity light; its origin is the middle of its body and its up axis points out of the front. It fits `drive-3.5` and stands in the case's `slot.bay_35`.

**The CPU** (`base/cpu/c386`, label "CPU"): a square black flat pack with leads on four sides, 0.031 m across with its corner bumpers, standing in the board's CPU socket; it fits `cpu-socket`.

**The memory module** (`base/memory/simm1m`, label "Memory module", `kilobytes` 1024): a 30-pin SIMM, 0.0889 x 0.0127 m, standing upright in one of the board's four memory sockets; it fits `memory-30pin`. The memory total in the start-up text is the sum of the modules' `kilobytes` (4096 KB with four).

**The drive controller card** (`base/drive-controller/dc16`, label "Drive controller card"): a short ISA card with a controller chip and two pin headers, standing on edge in an ISA slot; it fits `isa`. Its bracket has the `screw.bracket` point (0.080 m up, as the graphics card's), so the bench draws its screw and the card is taken out with the screwdriver (change 0036).

**The motherboard** (`base/motherboard/mb386`, label "Motherboard"): a green plate 0.44 x 0.36 x 0.004 m; everything that stands on it is a piece of its own (`pieces` in its `part.json`, each a labelled node of its model, so the board's own box is the plate alone): the row of six ISA sockets (`isa_slot`, "ISA slot", holding `slot.isa.1` to `slot.isa.6`), the CPU socket (`cpu_socket`, `slot.cpu`, takes `cpu-socket`), the row of four memory sockets (`memory_sockets`, `slot.memory.1` to `slot.memory.4`, take `memory-30pin`), and ten pieces with no slots (ROM chips, support chips, crystal, capacitors, battery, keyboard connector, power connectors, speaker header); its origin is the middle of the plate and its up axis points up, as the case's `slot.motherboard` does. It fits `motherboard`. The bare board shows "Motherboard" on hover, and only the plate is highlighted, not the pieces or the parts in them.

**The graphics card** (`base/graphics-card/vga16`, label "VGA card", price 45, `cardKind` `vga`): the ISA VGA card, with its bracket, memory chips and the maker sticker; its origin is the middle of its board's lower edge and its up axis points up, as the motherboard's `slot.isa.1` does. It fits `isa` and has no slots of its own: `screw.bracket` is a point on its bracket, not a slot (a slot name starts with `slot.`).

**The case** (`base/case/at-desktop`): its `part.json` has `noiseReductionDb` 4.5 and five slots: `slot.motherboard` (`motherboard`), `slot.power_supply` (`power-supply`), `slot.bay_525_upper` and `slot.bay_525_lower` (`drive-5.25`) and `slot.bay_35` (`drive-3.5`); each is a point in its model. The power supply stands 22.5 mm above the board's plate, on its standoffs, over the board's tallest part. It has no `fits`.

**Hover names.** The rule has two halves. A *part* takes the name the player sees from its `part.json`'s `name` (`PcShop.Core.Parts.HoverName`, applied by `PcShop.Game.Chassis.MachineAssembly`): the model only says where the name goes, because its own root node carries a `label` extra, and that label is replaced by the part's name. A part whose model has no label on its root cannot show a name, and that is an error. A *prop* (bench, monitor, parts box, power cable, screw) has no `part.json` and keeps the `label` of its model, as listed under Extras. The case is the exception among parts: it is not hovered as one piece, so its model keeps the labels of its bits (the power switch, the vents). Giving a part a new name is a change to its `part.json` alone.

**Where parts are read from.** The project setting `pc_shop/shop/parts_paths` is an array of folders, each holding `<library>/<kind>/<model>` folders; it defaults to `res://assets/parts` alone (`PcShop.Game.Jobs.ShopLoader.PartsPaths`), and is read each time a scene loads. A part's folder is the one that has its `part.json` (`PcShop.Core.Parts.PartFolders`); a part found in two folders is an error that names both, so two libraries cannot shadow each other. The tools and the tests load parts and models with one loader that finds folders the same way (`PcShop.Core.Parts.PartLibrary`). Tests add a library beside the shipped one by setting it before the scene loads. The test library is `tests/InEngine/Fixtures/parts/test/`, with a second motherboard, power supply, fan and hard disk (`mb-blue`, `psu-red`, `fan-gold`, `hd-120`) that differ in what the swap test looks at (colour, size, loudness, megabytes) and in the names of their nodes; the shipped game never reads it. `docs/parts.md` says how to add a part or a library.

Blender custom properties export as glTF extras, and Godot imports them as the node's `extras`
metadata. Godot allows no dots in node names, so `screw.M3.01` in Blender is the node `screw_M3_01`
in Godot (`ModelNames`). Extras keys keep their dots.

## Cables

`src/Game/data/cables.json` has the types of cable (`PcShop.Core.Config.CablesConfig`): `cables`, a list of at least one `{ "id", "name", "plugKind", "plugs", "width", "thickness" }`, each with an optional `colour` (`#rrggbb`), an optional `plugWidth` (how wide the plug block is drawn, in metres; left out, worked out from `width`) and an optional `farPlugKinds`: the kinds of the plugs after the source end, one each (the shipped drive lead has `["drive-power-molex", "drive-power-berg"]`: a Molex plug for the hard disk, a Berg plug for the floppy; left out, every plug is of `plugKind`). `id` is used once (a second cable of a type in a machine is `<id>.2`); `name` is what the player sees under the pointer; `plugKind` is the kind of connector every plug fits; `plugs` is 2 or 3: the source end, then one plug for each drive the cable serves (a lead of 3 serves two drives, one through the plug partway along it); `width` and `thickness` are in metres (the shipped power leads 4 mm and 3 mm, the ribbons 9 mm by 1 mm, their plug blocks 23.4 mm wide). Shipped: `p8`, `p9`, `drive-power` (3 plugs), `floppy-ribbon` and `disk-ribbon`. A missing or unknown key, a repeated id or a `plugs` outside 2 to 3 is an error that names the key. A type may have `"fixedSource": true` (optional, default false): its source plug is fixed to the part it comes from and never comes out; the shipped power leads have it.

`src/Game/data/cable_settings.json` switches cables by the career's hint level (`PcShop.Core.Config.CableSettings`; the level is `hintLevel` in `career_settings.json`, change 0036): `hintThreshold` (1 to 10; cables only below it; shipped 5) and `routing` (`straight` or `curved`, the curved pair arriving in change 0038's last milestone). At or above the threshold the machine has no cables and a fitted part counts as connected. A threshold outside 1 to 10, a missing or unknown key (`hintLevel` is the career's now, and is refused here) or a routing the game does not know is an error that names the key.

**Where a plug points (milestone 3).** A connector point's local +Y (Godot; +Z in Blender) is the way a plug leaves it: the cable's route starts along that direction. The motherboard's P8 and P9 points are in the inner side of the two power blocks and face the board's middle (`INTO_THE_BOARD` in the board's `build.py`), because the blocks stand under the power supply, so a plug pointing up would meet its underside. The cable's own look (colour by plug kind, width and thickness from `cables.json`) is drawn by the game, not by a model.

## Machine rules

`src/Game/data/machine_rules.json` holds the numbers the machine check works from (`make check-machines`, README, *The machine check*; read by `PcShop.Core.Checks.MachineRules`). Sizes of parts are not in it: they are read from each part's `model.glb`. A missing, mistyped or unknown key is an error that names the key (`'slotTypes.drive-3.5.opening.width' must be more than 0`), and all sizes are in metres.

| Key | Value | Meaning |
|---|---|---|
| `touchAllowance` | number, more than 0 | How far two boxes may overlap and still only touch (the models' drawing and rounding error); also the thickness given to a flat side of a slot's opening. |
| `containers` | list of kinds, may be empty | The kinds of part (`Part.Kind`) that hold other parts (`case`): such a part's box is not compared with what is fitted in it. |
| `slotTypes` | object, at least one slot type | One entry for each type of slot a part can `fit` (`drive-5.25`, `isa`, ...), below. |

Each `slotTypes.<type>` has:

| Key | Value | Meaning |
|---|---|---|
| `opening` | object of measurements, may be `{}` (required) | The sizes of the slot's opening that a part may not exceed. A measurement it leaves out is free: a drive bay fixes `width` and leaves the height and depth free. A part wider than it, or a part with slots of its own that is smaller than the opening of the type each takes, is an error. |
| `standard` | object `{ "sizes", "source", "starts" }`, optional | The standard size of a part for this type. A part larger than it that still fits, or a slot with no room for a part of that size, is a note, never an error. |
| `standard.sizes` | object of measurements, at least one | The standard size in each measurement it names. |
| `standard.source` | non-empty text | Where the size comes from (a URL and what it says): every standard size names its source. |
| `standard.starts` | object, optional | Where the standard room starts along a measurement, in metres from the slot point (negative before it); a measurement left out is centred on the point. An ISA card stands up from its slot (`reach` starts at 0) and its bracket end is 0.127 m behind the point. Each key needs a size in `sizes`. |
| `labels` | object of measurement to text, optional | What a message calls a measurement for this type, where the default would mislead. |
| `sitIn` | number, more than 0, optional | How far a part fitted in a slot of this type may overlap the part it is fitted in: the depth it is meant to sit in the slot (the ISA slot's 0.005 m). Left out, 0. |

The measurements are named by the slot's own axes (the axes of the slot point, which a fitted part's model shares): `width` across the slot, `reach` the way the slot points (how deep a drive goes into its bay, how high a card stands) and `length` along the third axis. Messages call them `width`, `depth` and `height` by default (a drive bay's reading), and `labels` changes that for a type: the power supply reads `reach` as `height` and `length` as `depth`, and an ISA card `reach` as `height` and `length` as `length`. Shipped: the motherboard, fan and ISA slots have an empty opening (the type is the check), the drive bays fix the `width` (0.150 m and 0.1016 m), and the standard sizes are the 5.25-inch and 3.5-inch drive, the power supply (Wikipedia, *Power supply unit (computer)*) and the 8-bit ISA card (a hobbyist ISA guide, `geekscomputer.blogspot.com`: Wikipedia gives no size for it; AT-class cards come 4.8 in high as well). The motherboard and fan have no standard size yet.

A part's size comes from its model, so a part with a `pieces` entry has its own box (its model without the pieces' nodes) and a box for each piece (see `pieces` above). A piece's node is checked against the model when the part is read by the machine check command; a node the model lacks is an error naming `pieces[n].node`.

## Extras

| Key | On | Value | Meaning |
|---|---|---|---|
| `view.closed` | `case_at_desktop` | five numbers | Eye minimum, maximum and start elevation in degrees (0 <= min <= start <= max <= 90), then zoom-out and zoom-in distance in metres (0 < zoom-in < zoom-out). Today `[0, 60, 22, 1.60, 0.62]`. |
| `label` | every hoverable part | non-empty text | The name shown while the part is hovered. |
| `cover.travel` | `cover` | positive number | Metres the cover slides back along its rails (away from the bezel) to come off. Today `0.42`. |
| `hand.view` | a loose part's root (0018) | three finite numbers | Marks the part viewable in the hand view (no key, not viewable); its value is the turn in degrees about X, Y and Z at which it comes up. `vga_card` carries it (`[0, -90, 0]`, the chip side to the player); so do the hard disk, the drive cage, the floppy drive, the power supply, the motherboard and the case (`[0, 0, 0]`, as they stand in the case; change 0036). |
| `label.close` | a named child of a viewable part (0018) | non-empty text | A name shown only in the hand view, so hovering on the bench still says "VGA card" for the whole card. |

Labelled parts (a child mesh of the case unless noted): Blank 5.25-inch cover (`bay_525_upper`,
`bay_525_lower`), Power LED (`power_led`), Hard disk LED (`hard_disk_led`), `key_lock`, `power_switch`, `reset_button`,
`turbo_button`, `front_vents`, Power supply vents (`psu_vents`),
Rating sticker (`psu_sticker`), Keyboard socket (`keyboard_socket`), Expansion slot covers
(`slot_covers`), Card bracket connectors (`card_connectors`); and the roots `cover` ("Cover") and
`screw_m3` ("Screw"). The case body, the bench and the backdrop carry no label.

Added for 0017 (a power supply and a hard disk you can see), in `case_at_desktop.glb`, all look-only dressing, made (since 0019 the power supply, its fan and the hard disk each by its own `build.py`) with no new texture and no lettering: `power_supply` ("Power supply", since 0019 its own model, see Parts above, no longer part of `case_at_desktop.glb`), a steel box at the back right against the back
panel; `power_supply_fan` ("Power supply fan", its own model too, fitted in the power supply's `slot.fan`, so still its descendant), a still grille, blades and hub on the box's right side face (the one that looks at the cover's right wall; the fan sounds as before); `hard_disk` ("Hard disk", since 0019 its own model, see Parts above, no longer part of `case_at_desktop.glb`), a steel
disk (now its own model, `hd40`, with the 5.25-inch cage drawn in `src/Game/assets/parts/base/hard-disk/hd40/build.py`; 3.5-inch, 0.100 m wide) held in a plain 5.25-inch cage (two side plates, each with a lip along its top edge and three plain screw heads on its outer face and on the lip, a rail on each side between plate and disk, and a plate under the disk, so it reads as a mounting frame for a smaller drive; 0.150 m wide, the same width and x as the bay covers on the front, so x from 0.055 to 0.205 m) at the front right, high enough to show over the bezel. Both stay right of x = 0.055 m, clear of the card and its
bracket, and under the cover's inner top (0.156 m). The cover's right wall has a round opening (30 mm radius) in front of the fan, so the fan shows through it with the cover on (the cover is the only side wall; the base has none). The power supply's back face is against the back panel (y = 0.2025 m) and carries a C14-style mains inlet (our own simple drawing: a shroud with its two lower corners chamfered, 34 x 24 mm, and three male pins) centred at x = 0.105 m; the back panel has a hole of the same outline, 3 mm larger all round, opposite it, so the empty inlet shows from behind (the inlet is part of `power_supply`). The mains cable is its own model, `power_cable` ("Power cable", `src/Game/assets/props/power-cable/model.glb`, clicked with the hand to plug it in and out, 0032), a loose prop on the bench: a C13 plug (the same outline), a flexible dark run and a UK three-pin plug (BS 1363 shape, three rectangular pins), lying on the bench at `place.power_cable`, front left of the case and in view at the start (the flexible run is wound into a round coil of two loops, with a straight tail at each end, so the plugs stick out of it). It is shown while the cable is out; it is not part of the case, so it does not turn with the case; it lies outside the case's turning circle (0.34 m), inside the bench's front edge, and clear of the monitor and the parts box. Plugged in (0032) it is `plugged.glb` (`power_cable_plugged`, "Power cable") instead: the C13 plug with its origin at the inlet's `point.mains`, the cable sagging to the bench and running off through it; it turns with the case. The three drive bay covers are now flat plates without the dark slot, labelled as blank covers.

Added for 0006 (the first customer), all in the same files:

- On the motherboard (0019: its own part, `base/motherboard/mb386`): `isa_slot` ("ISA slot"), the one slot on the board. On the case: `badge_386` ("386 AT badge"), a pixel-lettered plate on the front. The game's machine name matches the badge.
  `power_switch` is now a big red rocker (the same node and label).
- `vga_card` ("VGA card", the graphics card part's model, `src/Game/assets/parts/base/graphics-card/vga16/model.glb`): a green board with a large black graphics chip, six black memory
  chips, a crystal can, four capacitors, silkscreen lines, gold edge-connector fingers and a maker sticker (the invented
  maker name ZELTRA, no real brand), and a bracket plate at the back with a video connector and a flange. Named child
  meshes: `gpu_chip`, `edge_fingers`, `maker_sticker`, and `scorch`, a burnt patch on the graphics chip that the game
  shows on the dead card only (Kieron, 15 Dec 2026: "keep it burnt for now"), a child of `gpu_chip`: a ragged, off-centre brown ring with a darker ring and a black crater, and dark cracks across the chip (flat layers, a few hundredths of a millimetre apart, so no outline is drawn between them); its child `scorch_soot` is soot on the board round the chip, in three flat steps, darkest nearest the chip (16 Dec 2026, Kieron: "yes, build the one with cracks and soot"), and hides with it; the working card is clean; `memory_chip_1` to `memory_chip_6`, one mesh for each memory chip; `video_connector`; and `card_bracket`, the bracket plate with its connector, a mesh of its own so the hover outline can box it apart from the board. The bracket fills the third slot cover's opening and sits 2 mm proud of it, so it shows with the
  cover on. Its origin is the middle of the board's lower edge, which stands in the slot.
  For the hand view (0018) the card carries `hand.view` and, on its details, `label.close`: `gpu_chip` "Graphics chip", `memory_chip_1` to `memory_chip_6` "Memory chip", `edge_fingers` "Gold contacts", `card_bracket` "Bracket", `video_connector` "Video connector" and `maker_sticker` "Maker's sticker". The burnt patch and its soot have no name of their own, so pointing at either names the graphics chip they belong to, and no name says "burnt" or "dead".
- `monitor` ("Monitor", its own model and `.glb`): a small colour monitor facing -Y whose origin is the middle of its foot.
  Its child mesh `screen` ("Screen") is a flat one-quad face with a UV map over the whole face, for a live texture.
  Its other child mesh `monitor_light` ("Monitor light") is the lamp below the screen, its own mesh so the game can light it (0012).

Added for 0008 (the parts box):

- `parts_box` ("Parts box", its own model and `.glb`): an open box with no lid, 0.17 m wide, 0.27 m long front to back and
  0.06 m high outside, walls 8 mm, floor 6 mm. Its origin is the middle of the floor's underside. It uses only the bench's
  own ramps (`case_dark` sides, `bench` rim). Its child mesh `parts_box_floor` has no label: it is the floor's top,
  0.154 x 0.254 m inside the walls, and the game reads the inside's footprint from it.
- `parts_box_label` (added for 0014, no label of its own, so hovering it names the box): the PARTS lettering, a pale plate
  0.150 x 0.048 m and 2 mm proud on the box's front wall (the side facing the eye), textured with `tex_parts_label`:
  dark letters we drew as pen strokes, our own work and no font. It is part of the box's bounds.

## Named points (empties)

| Node (Blender name) | On | Meaning |
|---|---|---|
| `screw.fix.01` to `screw.fix.04` | the power supply | Where the four screws that hold the supply sit: on its top face near the corners, backing out upwards. In the part's own frame. |
| `screw.fix.01` to `screw.fix.06` | the motherboard | Where the six screws that hold the board sit: on the plate's edges where nothing stands, backing out upwards. In the part's own frame. |
| `screw.fix.01`, `screw.fix.02` | the drive cage and the floppy drive | Where the two screws that hold the part sit (a screw model goes there, backing out along the point's +Y axis, as `screw.bracket` does): on the cage's side plates and the floppy drive's lid. In the part's own frame. |
| `screw.disk.01`, `screw.disk.02` | the drive cage | Where the two screws that hold the disk in the cage sit, on the cage's lip; they belong to the disk's place, not the cage's. |
| `screw.M3.01` to `screw.M3.05` | `case_at_desktop` | Where each screw sits (the screw model's origin goes there). |
| `slot.bay_525_lower` | `case_at_desktop` | The slot for a second 5.25-inch drive (`drive-5.25`, declared in the case's `part.json`), empty in the first job. Where the fitted part's origin goes: under the upper bay's, its up axis out of the front like the upper bay's. (The old `bay_lower` is gone.) |
| `slot.bay_35` | `case_at_desktop` | The slot for a 3.5-inch drive (`drive-3.5`), empty in the first job: behind the blank 3.5-inch cover on the front left, its up axis out of the front. (The old `floppy` is gone.) |
| `slot.motherboard` | `case_at_desktop` | The slot for the motherboard (`motherboard`, declared in the case's `part.json`). Where the fitted part's origin goes: the middle of the board's plate, on the base. Not turned: its up axis is up. |
| `slot.bay_525_upper` | `case_at_desktop` | The slot for a 5.25-inch drive, the upper bay (`drive-5.25`, declared in the case's `part.json`). Where the fitted part's origin goes: the middle of the hard disk, behind the bezel. Its up axis points out of the front of the case (see Which way a slot faces), so the point is turned a quarter turn about x. The game finds it by this name (in Godot, `slot_bay_525_upper`), and `PcShop.Core.Parts.SlotPoints` checks that every slot the data declares is a point in the model. |
| `slot.power_supply` | `case_at_desktop` | The slot for the power supply (`power-supply`, declared in the case's `part.json`). Where the fitted part's origin goes: the middle of the power supply's box, at the back right against the back panel. Not turned: its up axis is the case's. |
| `point.mains` | `power_supply` (in each power supply's own model) | Where the plugged mains cable goes: the middle of the inlet's outer face (the plugged cable's origin). Not a slot: no part goes in it. |
| `slot.fan` | `power_supply` (in the power supply's own model, `src/Game/assets/parts/base/power-supply/abc1/model.glb`) | The slot for the power supply's fan (`fan`, declared in the power supply's `part.json`). Where the fan's origin goes: the middle of the power supply's right side face, turned a quarter turn about y so that its up axis points out of the side (+x in the case's frame), towards the cover's wall with its round opening. |
| `slot.isa.1` | `motherboard` (in the motherboard's own model, `src/Game/assets/parts/base/motherboard/mb386/model.glb`) | Where the VGA card's origin goes when it is seated, a few millimetres below the top of the ISA slot so the card's lower edge stands inside it (the card is aligned with the slot's front-to-back axis). The slot is a pale socket, so it shows against the board and in the card's shadow. |
| `screw.bracket` | `vga_card` and the drive controller card (in the card's own model, e.g. `src/Game/assets/parts/base/graphics-card/vga16/model.glb`) | Where the bracket screw sits, on the bracket's outer face under the cover's lip (the screw model's origin goes there, like `screw.M3.01`). Its position is in the card's own frame, so it follows the card. |
| `place.monitor` | `bench` | Where the monitor's origin goes: behind the case and a little to its left, clear of it at any yaw and away from the cover's background place on the right, so the eye at the start view sees the whole screen above the case. The empty is turned a little to face the eye and scaled up (`MONITOR_SCALE` in `src/Game/assets/props/bench/build.py`), so the POST text is at least 8 px tall at 640x480; the game puts the monitor at the point's whole transform. |
| `place.parts_box` | `bench` | Where the parts box's origin goes: to the right of and behind the rest card, its long side front to back, with its nearest point 0.69 m from the turntable's axis (clear of the cover's slide-off sweep, 0.68 m) and its far edge inside the bench top. |
| `place.loose_card` | `bench` | The bench's one rest place (a card taken out of the machine goes to the parts box, so this holds only the bought card): where a loose card's origin goes to rest on the bench, lying flat (the empty's rotation turns the card on its side, chips and the bracket flange up), at the front right, clear of the case at any yaw and of the cover's place. |
| `case_origin` | `bench` | Where the case stands. |
| `place.cover_background` | `bench` | Where the cover's origin goes, and how it is turned (the empty's rotation), when it rests in the background: standing on its back edge and leaning against the wall behind the bench, ribbed top towards the eye, to the right of the case and clear of it however the case is turned, in view at the whole-bench zoom. The cover is put there off the turntable, so turning the case leaves it still. Where it comes back to is not a point: it is the cover's slide-off place on the rails' line (`cover.travel`), at the case's yaw. |

The bench top is at z = 0 in Blender; the case stands on it. `backdrop` is a child mesh of `bench`: a plain wall 4.0 m
wide and 2.4 m tall (z from -0.8 to 1.6) whose front face is 0.85 m behind the case's axis (`BACKDROP_FRONT` in
`src/Game/assets/props/bench/build.py`). That distance clears the cover's slide-off place at any yaw: the cover's far corner is
0.68 m from the axis (`cover.travel` of 0.42 plus the case's back panel), so there is 0.17 m to spare, and the
cover's whole trip to the background stays in front of the wall. The bench top runs back to the wall, so the cover
in the background stands on it, 1 cm short of the wall. The wall is big enough that, at the whole-bench zoom and
any elevation, the frame never shows past its edges. Move the wall and the tests
(`CoverTest`, `CameraTest`) say whether the cover or the view still fits.

## Textures

Small pixel textures (vents, slot-cover ribs, the cover's ribs, the screw head's cross, the power
supply's rating sticker, which is our own generic design with no brand, the "386 AT" badge's lettering and the parts
box's "PARTS" lettering) are painted in
the `build.py` of each model and packed into the `.glb` files, sampled nearest-neighbour. The "PARTS" lettering is the exception: it is drawn finer and
filtered smoothly, because it is seen small and at a slant, where pixel letters look jagged.
