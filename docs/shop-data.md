# Shop data

The first job's values are data, not code (R12, R16): `data/first_job.json`. `PcShop.Core.ShopData.Parse` reads it and is
the format's schema: every key below is checked, a missing key or a key not listed is an error, and each error names its key
by its path (`'money.pay' must be more than 0`). There is no migration from an older format: data with the old `machine.fan` is refused with an error that names it (the fan is a part in the power supply's slot), and so are the old `machine.powerSupply.fan` and the old root key `fanModels` (a fan is a part, and its own file gives its volume), and a drive entry with the old keys `kind` or `megabytes` (a drive names its `part` and its `slot`). The game reads the file
named by the project setting `pc_shop/shop/data_path` (default `res://data/first_job.json`); tests point it at a fixture.

Invalid and valid examples are in `tests/Core/Fixtures/shop/`; the parts they name, and some parts with mistakes, are in `tests/Core/Fixtures/parts/`.

All money is whole pounds. A text must not be blank. "More than 0" and "not negative" apply as said.

| Key | Value | Meaning |
|---|---|---|
| `customer` | text | The customer's name on the ticket. |
| `machine.name` | text | The machine's model, as the ticket and the case's badge say it (`386 AT`). |
| `machine.year` | whole number, more than 0 | The machine's year (`1989`). |
| `machine.startUpSeconds` | number, 0 or more | How long the machine takes from switch-on to its power-on checks (the memory count or the beep code), in seconds. The power LED and the fan start at once; the monitor's light is amber until the checks give a picture. `1` for the 386 AT. |
| `machine.case` | text | The key of the machine's case in `caseModels`. A key `caseModels` does not have is an error. |
| `machine.powerSupply.part` | text, a part id (`base/power-supply/abc1`) | The power supply's part, read from its own `part.json`. Its kind must be `power-supply`: another is an error. |
| `machine.powerSupply.slot` | text, a slot of the case | Where the power supply goes: a key of the case model's `slots` (`slot.power_supply`). The same errors as a drive's slot: a slot the case does not have, one already taken, a part that does not fit. |
| `machine.powerSupply.slots` | object, slot name to a part entry | The parts in the power supply's own slots: each key is a slot the power supply's `part.json` lists in its `slots` (`slot.fan`), and its value is an object with `part` (a part id) and, for a part that has slots of its own, `slots` again. A slot the part does not have, a part that does not fit it and a repeated slot are errors that start with the part's id. The power supply must hold a fan (a part of the kind `fan`) in one of them: without one the job is refused. The fan's `volumeDb` comes from the fan's own part file (`docs/model-data.md`, Parts). |
| `machine.drives` | list of at least one entry | The drives in the machine, in the order the start-up text lists them; the machine starts from the first. |
| `machine.drives[].part` | text, a part id (`base/hard-disk/hd40`) | The drive's part, read from its own `assets/parts/<id>/part.json` (`docs/model-data.md`, Parts). Its kind (the middle of the id) must be `hard-disk`: another is an error. Its size, `megabytes`, comes from the part and is shown in the start-up text (see `post.lines`). An id that is not `<library>/<kind>/<model>`, or has no part file, or a part file with a mistake, is an error that starts with the id. |
| `machine.drives[].slot` | text, a slot of the case | Where the disk goes: a key of the case model's `slots` (`slot.bay_525_upper`). A slot the case does not have, a slot already taken by another drive, and a part that does not fit the slot (the slot takes `drive-5.25` and the part's `fits` says another) are errors naming the part and the slot. |
| `machine.card.kind` | text, `vga` | The kind of the card fitted in the slot when the job starts. A kind the game does not know is an error. |
| `machine.card.faults` | list of texts, may be empty | What is wrong with the card, by id: `dead-card` (gives no answer at all, shows a scorch mark). An id the game does not know is an error; an empty list is a card that works. |
| `caseModels.<id>.noiseReductionDb` | number, 0 or more | How many decibels quieter the fan is with the cover on than with it off. Each case model has its own, so another machine can use the same case. |
| `caseModels.<id>.slots` | object, slot name to text | The case's slots: each key is a slot point in the case's model and starts with `slot.` (`slot.bay_525_upper`), and its value is the kind of slot it takes (`drive-5.25`). A part goes in when its own `fits` says the same (`PcShop.Core.SlotFit`). The game refuses to start when a slot listed here is not a point in the case model. The case keeps its facts and its slots in the job until it is a part with a `part.json` of its own (0019, a later milestone). |
| `complaint` | text | What the customer says is wrong. |
| `criteria` | list of at least one entry | What counts as done: what the ticket lists and what Hand back checks, in this order (see below). |
| `criteria[].check` | text, one of the ids below | What the game checks. A check named twice, or one the game does not know, is an error. |
| `criteria[].words` | text | What the ticket says for it, as written. Keep it to 18 characters or fewer: the ticket stops before the monitor's glass at the start view. |
| `money.start` | whole number, not negative | The money the player starts with. |
| `money.pay` | whole number, more than 0 | What handing the machine back pays. |
| `card.name` | text | What the stock panel calls the working VGA card. |
| `card.price` | whole number, more than 0 | The card's price. Taking it needs at least this much money. |
| `beeps.longMs`, `beeps.shortMs`, `beeps.gapMs` | whole numbers, more than 0 | The length of a long tone, a short tone and the silence between tones, in milliseconds. |
| `beeps.patterns.video` | text of `-` (long) and `.` (short) | The video fault's beep code. |
| `beeps.patterns.ok` | text of `-` and `.` | The good boot's beep code. |
| `post.memoryKb` | whole number, more than 0 | The memory count the POST screen counts up to. |
| `post.countSeconds` | number, more than 0 | How long the count takes. |
| `post.lineSeconds` | number, more than 0 | The time between the following lines appearing, and before the prompt. |
| `post.memoryLine` | text containing `{kb}` | The count's line; `{kb}` is replaced by the number counted so far. |
| `post.lines` | list of at least one text | The lines shown, one after another, once the count is done. Exactly one line must hold both `{disk}` and `{mb}`: it is the disk line, written once for each drive in `machine.drives`, in order, with `{disk}` replaced by the drive's number (the first is `0`) and `{mb}` by its size in megabytes (`Fixed disk {disk} ... {mb} MB` shows `Fixed disk 0 ... 40 MB`). |
| `post.prompt` | text | The last line (`C:\>`). |
| `sounds.<id>.caption` | text | The caption of each sound, free text shown as written (`Beep: 1 long, 2 short`, `♪ weird music ♪`). |

`sounds` must hold exactly the ids of `PcShop.Core.SoundIds`: `click`, `beep.video` and `beep.ok`. A sound added to `SoundIds`
without a caption here makes parsing fail, and a caption for an id the code does not know is an unknown key.

Each entry of `criteria` is an object with exactly `check` and `words`; a bare word is an error, and so is any other field (a later change adds
its own, such as optional criteria or points, and jobs already written need no change). Every criterion is required. The checks the game knows:

| `check` | Met when |
|---|---|
| `shows-picture` | The monitor had a picture when the power-on checks last ran, with the card and its screw unchanged since. Switching off does not undo it. |
| `boots-without-fault` | The power-on checks have passed since the card or its screw last changed. A boot that ends at "No system disk" still counts. |
| `card-secure` | A card is in the slot and its bracket screw is done up, working or not. |
| `cover-on` | The cover is back on the case. |
| `cover-screws-in` | Every cover screw is in (the case has five). The card's bracket screw is not a cover screw. |

The shipped list is these five, in this order, with the words `Shows a picture`, `Boots, no faults`, `Card secure`, `Cover back on` and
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

The fan's level while the machine runs is the fan part's `volumeDb` (in decibels relative to `assets/sounds/fan.wav` as it is: `0` plays the file unchanged, `2.5` is 2.5 dB louder), less `noiseReductionDb` while the cover is fully on, and it changes as soon as the
cover starts to slide. The beep must stay at least `ToneCheck.BeepOverWhirrDecibels` (12 dB) above the fan, so with today's sound files
the fan cannot be more than about 2.65 dB louder than `fan.wav`; a test checks the shipped numbers.

The shipped numbers are `volumeDb` 2.5 (`base/fan/f80`) and `noiseReductionDb` 4.5: the fan is 2.5 dB louder than `fan.wav` with the cover off and 2 dB quieter with it on. Kieron chose them by ear on 16 Dec 2026, from three samples (cover on at today's volume, at -2 dB and at -4 dB, each with the beep over it).

The POST text is our own fictional BIOS: no real vendor's name, text or branding (R14).
