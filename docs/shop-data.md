# Shop data

The first job's values are data, not code (R12, R16): `data/first_job.json`. `PcShop.Core.ShopData.Parse` reads it and is
the format's schema: every key below is checked, a missing key or a key not listed is an error, and each error names its key
by its path (`'money.pay' must be more than 0`). There is no older format, so there is no migration. The game reads the file
named by the project setting `pc_shop/shop/data_path` (default `res://data/first_job.json`); tests point it at a fixture.

Invalid and valid examples are in `tests/Core/Fixtures/shop/`.

All money is whole pounds. A text must not be blank. "More than 0" and "not negative" apply as said.

| Key | Value | Meaning |
|---|---|---|
| `customer` | text | The customer's name on the ticket. |
| `machine.name` | text | The machine's model, as the ticket and the case's badge say it (`386 AT`). |
| `machine.year` | whole number, more than 0 | The machine's year (`1989`). |
| `machine.startUpSeconds` | number, 0 or more | How long the machine takes from switch-on to its power-on checks (the memory count or the beep code), in seconds. The power LED and the fan start at once; the monitor's light is amber until the checks give a picture. `1` for the 386 AT. |
| `machine.case` | text | The key of the machine's case in `caseModels`. A key `caseModels` does not have is an error. |
| `machine.fan` | text | The key of the machine's fan in `fanModels`. A key `fanModels` does not have is an error. |
| `caseModels.<id>.noiseReductionDb` | number, 0 or more | How many decibels quieter the fan is with the cover on than with it off. Each case model has its own, so another machine can use the same case. |
| `fanModels.<id>.volumeDb` | number, 0 or more | How loud the fan is with the cover off, in decibels relative to `assets/sounds/fan.wav` as it is (`0` plays the file unchanged, `2.5` is 2.5 dB louder). With the cover on, the machine's case's noise reduction is taken off it (`PcShop.Core.FanLevel`). |
| `complaint` | text | What the customer says is wrong. |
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
| `post.lines` | list of at least one text | The lines shown, one after another, once the count is done. |
| `post.prompt` | text | The last line (`C:\>`). |
| `sounds.<id>.caption` | text | The caption of each sound, free text shown as written (`Beep: 1 long, 2 short`, `♪ weird music ♪`). |

`sounds` must hold exactly the ids of `PcShop.Core.SoundIds`: `click`, `beep.video` and `beep.ok`. A sound added to `SoundIds`
without a caption here makes parsing fail, and a caption for an id the code does not know is an unknown key.

The fan's level while the machine runs is `volumeDb`, less `noiseReductionDb` while the cover is fully on, and it changes as soon as the
cover starts to slide. The beep must stay at least `ToneCheck.BeepOverWhirrDecibels` (12 dB) above the fan, so with today's sound files
the fan cannot be more than about 2.65 dB louder than `fan.wav`; a test checks the shipped numbers.

The shipped numbers are `volumeDb` 2.5 and `noiseReductionDb` 4.5: the fan is 2.5 dB louder than `fan.wav` with the cover off and 2 dB quieter with it on. Kieron chose them by ear on 16 Dec 2026, from three samples (cover on at today's volume, at -2 dB and at -4 dB, each with the beep over it).

The POST text is our own fictional BIOS: no real vendor's name, text or branding (R14).
