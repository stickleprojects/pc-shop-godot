# Shop data

The first job's values are data, not code (R12, R16): `src/Game/data/first_job.json`. `PcShop.Core.Jobs.ShopData.Parse` reads it and is
the format's schema: every key below is checked, a missing key or a key not listed is an error, and each error names its key
by its path (`'money.pay' must be more than 0`). There is no migration from an older format: each old key is refused with an error that names it: `machine.case`, `machine.powerSupply`, `machine.drives`, `machine.card` and `machine.fan` (the machine is a tree of parts under `machine.build`), and the root keys `caseModels` (the case is a part), `fanModels` (a fan is a part, and its own file gives its volume) and `card` (`stock` names the part for sale). A part entry holds no part fact: a key it does not list is an error. The game reads the file
named by the project setting `pc_shop/shop/data_path` (default `res://data/first_job.json`); tests point it at a fixture. The parts it names are read from the folders in `pc_shop/shop/parts_paths` (default `res://assets/parts`; `docs/model-data.md`, *Where parts are read from*).

Invalid and valid examples are in `tests/Core/Fixtures/shop/`; the parts they name, and some parts with mistakes, are in `tests/Core/Fixtures/parts/`.

All money is whole pounds. A text must not be blank. "More than 0" and "not negative" apply as said.

| Key | Value | Meaning |
|---|---|---|
| `customer` | text | The customer's name on the ticket. |
| `machine.name` | text | The machine's model, as the ticket and the case's badge say it (`386 AT`). |
| `machine.year` | whole number, more than 0 | The machine's year (`1989`). |
| `machine.startUpSeconds` | number, 0 or more | How long the machine takes from switch-on to its power-on checks (the memory count or the beep code), in seconds. The power LED and the fan start at once; the monitor's light is amber until the checks give a picture. `1` for the 386 AT. |
| `machine.unplugged` | list of cable ids, optional | The cables that arrive loose, with every plug out (`drive-power`, `disk-ribbon`; a second cable of one type is `drive-power.2`), when the machine has cables (the hint level is below the threshold in `data/cable_settings.json`). Left out, every cable arrives plugged in, as in the first job. An id the machine has no cable for is an error that names `machine.unplugged`. | A fixed plug (the supply end of a power lead) is never loose: a lead named here arrives with its supply end in.
| `machine.mainsPluggedIn` | true or false, required | Whether the mains cable is in the back of the machine when the job arrives. `false` leaves it coiled on the bench, and the machine does not switch on until the player plugs it in. `true` for the first job. |
| `machine.build` | object | The machine as a tree of named parts, with the case at its root. It names each part and the slot it goes in, and no fact of any part (`docs/model-data.md`, Parts). |
| `machine.build.part` | text, a part id (`base/case/at-desktop`) | The case, read from its own `part.json`: its kind must be `case`, and it gives `noiseReductionDb` (how many decibels quieter the fan is with the cover on than with it off) and its `slots`. An id that is not `<library>/<kind>/<model>`, has no part file or has a mistake in it is an error that starts with the id. |
| `machine.build.slots` | object, slot name to a part entry | The parts in the case's slots. Each key is a slot the part lists in its `slots` (`slot.motherboard`, `slot.power_supply`, `slot.bay_525_upper`), and only the filled slots are named: how many a part has is its own data. An entry is an object with `part`, and `slots` again for a part that has slots of its own, so the tree goes as deep as the parts do (the card in the motherboard's `slot.isa.1`, the fan in the power supply's `slot.fan`). A slot the part does not have, a part that does not fit the slot (the slot takes `drive-5.25` and the part's `fits` says another, `PcShop.Core.Parts.SlotFit`) and a slot named twice are errors that start with the part's id and name the slot. |
| `machine.build.slots.<slot>.part` | text, a part id | The part in that slot, read from its own file. |
| `machine.build.slots.<slot>.faults` | list of texts, may be empty | For a graphics card (and only for one, which must have it): what is wrong with this customer's card, by id: `dead-card` (gives no answer at all, shows a scorch mark). An id the game does not know is an error; an empty list is a card that works. The faults stay in the job because they describe this card and not the model. |

The model asks nothing of a machine: a chassis may have no power supply, no motherboard, no hard disk, no graphics card, no memory and no fan (Kieron, 21 Dec 2026), and a job whose machine leaves any of them out loads (a machine with none of them is a bare case; with no power supply it has no power, with no motherboard it has no POST and no picture, with no hard disk it starts from nothing, with no memory the count is 0 KB, and a power supply with no fan has a fan that never turns). Only the shipped job has them all. The loader takes at most one power supply, one motherboard and one graphics card (a second is refused, naming the part: the game builds one of each for now), any number of hard disks and floppy drives, and any number of memory modules; the first hard disk is the one the machine starts from; every part in an ISA connector of the motherboard (a slot that takes `isa`) must be a card the game knows (a graphics card or a drive controller card), else the job is refused naming the part and the connector; the first job's tree is the case with the motherboard (the CPU, four memory modules, the graphics card and the drive controller card in its sockets), the power supply and its fan, the drive cage with the hard disk in it, and the floppy drive; the drives are listed in the order of the tree, which is the order of the start-up text. Their facts come from the parts' own files: the disk's `megabytes`, each memory module's and floppy drive's `kilobytes`, the fan's `volumeDb`, the card's `cardKind`.

| `complaint` | text | What the customer says is wrong. |
| `criteria` | list of at least one entry | What counts as done: what the ticket lists and what Hand back checks, in this order (see below). |
| `criteria[].check` | text, one of the ids below | What the game checks. A check named twice, or one the game does not know, is an error. |
| `criteria[].words` | text | What the ticket says for it, as written. Keep it to 18 characters or fewer: the ticket stops before the monitor's glass at the start view. |
| `money.start` | whole number, not negative | The money the player starts with. |
| `money.pay` | whole number, more than 0 | What handing the machine back pays. |
| `stock` | text, a part id (`base/graphics-card/vga16`) | The one part on the stock panel. Its `name` and `price` come from its own file, and taking it needs at least that much money. A part with no price is an error, and so is one that is not the card the machine has (there is one card model for now); a machine with no graphics card puts no limit on it. |
| `beeps.longMs`, `beeps.shortMs`, `beeps.gapMs` | whole numbers, more than 0 | The length of a long tone, a short tone and the silence between tones, in milliseconds. |
| `beeps.patterns.video` | text of `-` (long) and `.` (short) | The video fault's beep code. |
| `beeps.patterns.ok` | text of `-` and `.` | The good boot's beep code. |
| (none) | | There is no `post.memoryKb`: the count is the sum of the `kilobytes` of the memory parts in the machine's tree. A job file that has the key is an error. |
| `post.countSeconds` | number, more than 0 | How long the count takes. |
| `post.lineSeconds` | number, more than 0 | The time between the following lines appearing, and before the prompt. |
| `post.memoryLine` | text containing `{kb}` | The count's line; `{kb}` is replaced by the number counted so far. |
| `post.lines` | list of at least one text | The lines shown, one after another, once the count is done. One line must hold both `{disk}` and `{mb}` when the machine has a hard disk, and at most one without: it is the disk line, written once for each hard disk in the machine's tree, in order, and left out of the text when there is none, with `{disk}` replaced by the drive's number (the first is `0`) and `{mb}` by its size in megabytes (`Fixed disk {disk} ... {mb} MB` shows `Fixed disk 0 ... 40 MB`). One line may hold both `{floppy}` and `{floppyKb}`: it is the floppy line, written once for each floppy drive in the machine's tree (`{floppy}` is its number from 0, `{floppyKb}` its `kilobytes`); it is required when the machine has a floppy drive, and left out of the text when it has none. |
| `post.diskNotFound` | text containing `{disk}`, optional | The line shown instead of a hard disk's line when the machine does not find the disk (a cable of it is unplugged, change 0038); `{disk}` is its number. Left out, `Fixed disk {disk} ... not found`. |
| `post.floppyNotFound` | text containing `{floppy}`, optional | The same for a floppy drive; `{floppy}` is its number. Left out, `Floppy drive {floppy} ... not found`. |
| `machine.startsApart` | true or false, optional (default false) | The job starts with the machine taken apart (change 0036, R21): the desk is empty, every part of `machine.build` (the case included) is in the parts bin and every screw is out. The parts are taken out through the chassis, so each remembers the place it came from for the bin's list. |
| `post.controllerLine` | text, optional | The drive controller card's line (`Drive controller ... found`). It is put in front of the first drive line (or last, when no drive has one) and is shown only while the machine has its drive controller card on the motherboard: with the card taken out the line is missing and the others come up as they did (change 0036, R12). Left out of the data, the machine has no such line. |
| `post.prompt` | text | The last line (`C:\>`). |
| `sounds.<id>.caption` | text | The caption of each sound, free text shown as written (`Beep: 1 long, 2 short`, `♪ weird music ♪`). |

`sounds` must hold exactly the ids of `PcShop.Core.Audio.SoundIds`: `click`, `beep.video` and `beep.ok`. A sound added to `SoundIds`
without a caption here makes parsing fail, and a caption for an id the code does not know is an unknown key.

Each entry of `criteria` is an object with exactly `check` and `words`; a bare word is an error, and so is any other field (a later change adds
its own, such as optional criteria or points, and jobs already written need no change). Every criterion is required. The checks the game knows:

| `check` | Met when |
|---|---|
| `shows-picture` | The monitor had a picture when the power-on checks last ran, with the card and its screw unchanged since. Switching off does not undo it. |
| `boots-without-fault` | The power-on checks have passed since the card or its screw last changed. A boot that ends at "No system disk" still counts. |
| `card-secure` | Every card is in its slot and its bracket screw is done up, working or not (a card fitted in another connector than the machine's own has a bracket screw too, to do up), and (change 0036) so is every drive and the drive cage the machine came with: in its place, with all its screws done up (the part's `screws`, `docs/model-data.md`). The check keeps its id; the shipped words are "Parts secure". |
| `cover-on` | The cover is back on the case. |
| `cover-screws-in` | Every cover screw is in (the case has five). The card's bracket screw is not a cover screw. |

The shipped list is these five, in this order, with the words `Shows a picture`, `Boots, no faults`, `Parts secure`, `Cover back on` and
`5 cover screws in`. Every press of Hand back judges the whole list afresh. The job pays only when every criterion is met.

**The marks.** Beside each criterion the ticket draws a mark: an empty box before any press of Hand back, and after a press a green tick for
every criterion met and a red cross for every one not met. The marks change only at a press, never live. After a paid hand back every line is ticked.

**What the customer says.** Each check has a kind of problem: `shows-picture`, `boots-without-fault` and `card-secure` are *not working* (the machine
still doesn't work), and `cover-on` and `cover-screws-in` are *left undone* (it works, but it is not finished). When a press finds criteria not met,
the message line shows one reply of the matching kind from `notDoneReplies`, picked at random and never the same one twice running while the kind has
another. When both kinds apply, *not working* wins. The reply says only what kind of thing is wrong; the crosses on the ticket say exactly what is missing.

| Key | Value | Meaning |
|---|---|---|
| `notDoneReplies.notWorking` | list of at least one text | What the customer says when a picture, a boot or the card is missing. |
| `notDoneReplies.leftUndone` | list of at least one text | What the customer says when only the cover or its screws are missing. |

Both keys are required, and no other key is allowed. A reply must fit the message line inside the 640-wide frame without overlapping the stock
or bin panels (a frame test measures the longest shipped one).

The fan's level while the machine runs is the fan part's `volumeDb` (in decibels relative to `src/Game/assets/sounds/fan.wav` as it is: `0` plays the file unchanged, `2.5` is 2.5 dB louder), less `noiseReductionDb` while the cover is fully on, and it changes as soon as the
cover starts to slide. The beep must stay at least `ToneCheck.BeepOverWhirrDecibels` (12 dB) above the fan, so with today's sound files
the fan cannot be more than about 2.65 dB louder than `fan.wav`; a test checks the shipped numbers.

The shipped numbers are `volumeDb` 2.5 (`base/fan/f80`) and `noiseReductionDb` 4.5: the fan is 2.5 dB louder than `fan.wav` with the cover off and 2 dB quieter with it on. Kieron chose them by ear on 16 Dec 2026, from three samples (cover on at today's volume, at -2 dB and at -4 dB, each with the beep over it).

The POST text is our own fictional BIOS: no real vendor's name, text or branding (R14).

## The career's settings (change 0036, R20)

`src/Game/data/career_settings.json` holds the settings of one career, a playthrough. `PcShop.Core.Config.CareerSettings` is its typed record, read and written by `System.Text.Json` (ADR 0006); a key the record does not have is an error. The project setting `pc_shop/career/settings_path` names another file (tests set it to a fixture; default `res://data/career_settings.json`). The game does not start with an invalid file.

| Key | Value | Meaning |
|---|---|---|
| `_about` | text, optional | What the file is for, for whoever opens it. |
| `hintLevel` | whole number from 1 to 10, optional (default 10) | How much help the player gets: 10 gives every hint, 1 none. A level outside 1 to 10 is refused with `'hintLevel' must be from 1 to 10, not N`. A refusal's reason shows at every level. Which hint starts at which level is in README, *Hints*. The player will choose the level at New game and a save will keep it with the career; until then this file holds it. |

**Cables at a cable level (change 0038, milestone 3).** `cable_settings.json` is found through the project setting `pc_shop/shop/cable_settings_path` (default `res://data/cable_settings.json`); the in-engine tests point it at `tests/InEngine/Fixtures/cable_settings_on.json`. The job file needs nothing new: the machine's cables follow from its parts' connectors, and `machine.unplugged` still lists the cables that arrive removed.
