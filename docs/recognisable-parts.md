# Recognisable parts: the check

Every part the player can see has to be recognisable: a person who knows PCs should be able to tell what it is from how it looks in place. This document is the check that proves it, the same way for every part (change 0030-recognisable-parts, replacing the check of change 0026, AC27). A part is judged by fresh AI agents that are shown unlabelled pictures of the part in place and asked what it is. Everything an agent was given, and everything it said, is committed, so the check can be audited and repeated.

## Steps

1. **List the features.** The part's README has a "Recognisable features" list: each feature of the part that makes it recognisable, with the view (`view_N`) that shows it, or the words "not visible to the player". A feature that no view a player can reach shows does not count towards recognition.
2. **Choose the views.** Four views, chosen per feature (the rear or connector end included, where the part has features there), written in `tools/part_views.json`. Turning the case is unlimited (`src/Controller/OrbitView.cs`); tilt and zoom stay inside the case's view limits (`view.closed` in the case model, read by `ModelData.ParseView`). Each view's reason is written in `mapping.txt`.
3. **Take the pictures.** `tools/part_pictures.sh PART_ID OUT_DIR` writes four 640x480 `view_N.png` files, with the part marked by the game's own tint on the part's own meshes only (not the edge outline, which also joins a neighbour), and `mapping.txt`. It is run through `~/.local/bin/heavy`, under xvfb with the Dummy audio driver: no window is seen and no sound is heard. If the game's highlight still covers a neighbour in these pictures, the check says so and that pair cannot pass on those pictures.
4. **Run the fresh agent.** One fresh agent (model `sonnet`) is given only the committed `prompt.md` and the four picture files, nothing else. Its reply is copied word for word into `answer.md`.
5. **Take the control pictures.** The same four views, with the control part of the table below marked instead, in `control/`. A second fresh agent is given the same prompt and these pictures; its reply is committed the same way.
6. **Judge** by the bar and the answer rules below, and write `result.md`.
7. **Report.** The result goes on the part's PR as a comment, with the pictures and answers. A part that fails is reported (see "A part that fails"), not redrawn in the same change unless Kieron asks.

## Who runs it

The session that draws a part runs the check on the laptop and posts the result on that part's PR. A product owner checks that the committed `prompt.md` is the prompt that was used. The run is local: not in CI, and reference images are never taken from a local GPU.

## The bar

- 4 views per part.
- The right kind named in at least 3 of the 4 views: the hover name or a listed synonym (the table below).
- Never confidently another kind in any view.
- The negative control: if the fresh agent names the tested part's kind on the control pictures, the part fails.

## Answer rules

- **The prompt** asks for one best answer first and then whether the agent is sure or unsure of it. It names no part, no list of kinds and no PC. It is the same text for every part, except for the lines naming the picture files. The template is below.
- **A view counts towards the 3** only when its best answer is the hover name or a listed synonym of the part. A right kind given only among later alternatives does not count.
- **A confident other kind** is a best answer of another kind that the agent did not say it was unsure of. A hedged wrong answer is not confident, but the view does not count towards the 3.
- **Synonyms** are listed in the table below, committed before the first fresh agent runs, and not changed after the answers are in. No synonym also names a neighbour's kind ("drive" alone does not count for the hard disk). A near-synonym that is too general to tell the part from its neighbours is listed as forbidden and never counts.
- **Features** marked "not visible to the player" are not counted in the result (views naming the right kind are judged only on features that are visible).

### The prompt

This text is copied into each part's `prompt.md`; only the picture file lines change.

```text
You are shown four pictures of one object inside a machine. In every picture
the same object is marked with a coloured tint. Look only at the marked object.

First give your one best answer: what is the marked object, in a few words.
Then say whether you are sure or unsure of that answer.
After that you may say what else it could be, and what you can see on it.

Reply for each picture on its own line in this form:
view_N: best=<your best answer>; sure|unsure

Picture files:
<one line per picture file>
```

## Where each check is committed

`changes/<slug>/checks/<part_id>/` (for this change `changes/0030-recognisable-parts/checks/<part_id>/`):

| File | Holds |
|---|---|
| `view_N.png` | the four pictures, 640x480, the part marked |
| `mapping.txt` | each view's turn, tilt and zoom, with its reason |
| `prompt.md` | the exact prompt the fresh agent was given |
| `answer.md` | the agent's reply word for word, then one line per view: `view_N: best=<text>; sure\|unsure` |
| `control/` | the same files for the control pictures, and `control.md` naming the control part, or `not possible: <reason>` |
| `result.md` | the number of views (4), the views naming the right kind, whether any view named another kind confidently, whether the mark also covered a neighbour, the control outcome, and the verdict |

The verdict is "pass" only with at least 3 of 4, no confident other kind and no control failure. The change's `notes.md` lists the parts in the order they were checked (the drive cage and the hard disk first, in this change), each result, any pair that cannot pass and any failed part.

## A part that fails

It is reported on the PR with its pictures and answers, and listed in the change's `notes.md`. Its `build.py` and `.glb` are not changed in the same change; a follow-up change redraws it, unless Kieron asks for it there. A pair whose marks cannot be separated (the highlight covers both) is "cannot pass" until the highlight can mark one part alone.

## The table

One row per part, the single source the tests read. The part id is the node name in the first job's machine. Synonyms and forbidden near-synonyms are separated by `;`. The control is the nearby part of a different kind most likely to be confused with the tested part, or `not possible: <reason>` where none can be marked alone. A neighbour of the same kind (the next memory module) cannot be the control.

| Part id | README | Hover name | Synonyms | Forbidden near-synonyms | Control |
|---|---|---|---|---|---|
| cpu | src/Game/assets/parts/base/cpu/c386/README.md | CPU | processor; microprocessor; central processing unit; CPU chip | chip; integrated circuit; square chip; ic | memory |
| drive_cage | src/Game/assets/parts/base/drive-cage/cage525/README.md | Drive cage | drive bay; drive bracket; drive frame; cage | bracket; metal frame; frame; chassis; case; enclosure | hard_disk |
| drive_controller_card | src/Game/assets/parts/base/drive-controller/dc16/README.md | Drive controller card | drive controller; disk controller; multi-i/o card | card; expansion card; isa card; controller; circuit board; interface card | motherboard |
| floppy_drive | src/Game/assets/parts/base/floppy-drive/fd35/README.md | Floppy drive | floppy disk drive; 3.5-inch floppy drive; diskette drive; fdd | drive; disk drive; disk; storage drive; 3.5-inch drive | hard_disk |
| hard_disk | src/Game/assets/parts/base/hard-disk/hd40/README.md | Hard disk | hard disk drive; hard drive; hdd; 3.5-inch hard disk | drive; disk; disk drive; storage drive; 3.5-inch drive | drive_cage |
| memory | src/Game/assets/parts/base/memory/simm1m/README.md | Memory module | memory; simm; ram module; ram stick; ram | module; memory chip; chip; card | cpu |
| motherboard | src/Game/assets/parts/base/motherboard/mb386/README.md | Motherboard | mainboard; main board; system board; logic board | board; circuit board; pcb; green board; expansion board | drive_controller_card |
| power_supply | src/Game/assets/parts/base/power-supply/abc1/README.md | Power supply | psu; power supply unit; power unit | metal box; steel box; box; transformer; power box | hard_disk |

Reading the table: a hard disk best answer of "hard disk drive" counts; "disk drive" or "drive" does not, because a floppy drive or a drive cage can be called that. A control of `hard_disk` for the power supply and the floppy drive is a steel or plastic box with a label, the most likely neighbour to be mistaken for them.
