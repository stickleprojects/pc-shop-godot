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

The POST text is our own fictional BIOS: no real vendor's name, text or branding (R14).
