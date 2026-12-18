# Intent: A stricter check that a part is recognisable

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0025-recognisable-parts
Came from: 0026-real-inside (AC27, the check Kieron challenged on #132)

## Problem

0026's AC27 says each part must be recognisable, judged by a fresh AI agent from four unlabelled pictures of the part in place. On #132 Kieron looked at the pictures for the hard disk and said: "there is no way you can tell this is a hdd". He is an experienced PC builder and he was right; the check had four gaps:

1. **The prompt was never recorded.** Only a summary of each answer was kept, so nobody can see what the agent was asked or repeat it.
2. **The views were chosen to fit the camera limits, not to show the part's features.** The disk's connectors are at its rear, and no picture showed the rear.
3. **The mark covered the neighbour too.** The cage and the disk got the same answer whichever one was marked, because the game's highlight outlines both.
4. **There was no negative control.** Nothing showed the agent was reading the part and not guessing "hard disk" from what sits around it.

Kieron accepted the disk in its cage as an exception for 0026 and approved #132. The same check will be used for every future part, and 0028 (the part test bench) builds its pictures on the same picture script, so the method has to be right before more parts rely on it. The method is described in the memory note `ai-check-for-recognisable-parts` (Kieron, 18 Dec 2026, on #132; the PO settled the points below from his words).

## Proposed outcome

The check is written down once, runs the same way for every part, and can be audited from what is committed.

1. **The protocol is a document.** `docs/recognisable-parts.md` describes the check for every future part: the steps, the bar, the negative control and how a failed part is handled.
2. **The prompt is recorded.** The exact prompt given to each fresh agent is committed beside its answers, per part (`prompt.md`). It is neutral: it names no part, no list of kinds and no PC ("an object inside a machine", "describe what is inside the yellow outline"). The answers are kept word for word, not summarised.
3. **Views follow features.** Each part's README lists its recognisable features and which view shows each. Views are chosen per feature (the rear or connector end included), and `mapping.txt` gives each view's reason. Turning the case is unlimited (`src/Core/OrbitView.cs`); tilt and zoom are clamped by the case's view limits. A feature that no view a player can reach shows is written "not visible to the player" and does not count towards recognition.
4. **The mark covers only the part's own meshes.** If the game's highlight also covers a neighbour (as cage and disk do), the check says so and that pair cannot pass on those pictures.
5. **Negative control.** (Kieron, 18 Dec 2026: "yes add the negative control".) Per part, the same views are shown again with a neighbouring part marked instead. If the fresh agent names the tested part's kind there, the part fails.
6. **The bar stays as 0026 set it:** 4 views; the right kind (the hover name or a plain synonym) named in at least 3; never confidently another kind.
7. **All 8 of 0026's parts are checked again** under the new protocol, the drive cage and the hard disk first. A part that fails is reported with its pictures and answers; it is not redrawn in this change unless Kieron says so.
8. **It merges before 0028's build**, because 0028 uses the picture script.

The picture script (`tools/part_pictures.sh`, with `PartPicturesTest`) changes as far as the views, the mark and the control need.

## Affected users and systems

- Kieron, as product owner: he no longer has to judge each part's pictures himself, and can read the prompt and answers on the PR.
- Sessions that draw a part: they follow `docs/recognisable-parts.md`.
- 0025-general-highlights (the edge outline that joins neighbours), `tools/part_pictures.sh`, `PartPicturesTest`, `src/Core/OrbitView.cs` (read for the limits), each part's README and its check folder, 0026's and 0028's specs (0028 R2 and AC3 name the picture script).
- No change to the game as played.

## Constraints

- The check runs on the laptop, not in CI, through `~/.local/bin/heavy`, with the Dummy audio driver, so nothing is heard and no window is seen. Pictures and answers go on the PR.
- Reference images for frame checks still never come from a local GPU.
- Sizes of the check stay as they are (4 views, 3 of 4); only the method changes.
- Must merge before 0028's build starts.

## Open questions

1. **A part that fails the re-check.** Suggested: it is reported on the PR with its pictures and answers, and listed in the change's notes; a follow-up change per failed part redraws it, unless Kieron asks for it in this change. Nothing is redrawn here.
2. **Which neighbour is the control.** Suggested: a nearby part of a different kind, the one most likely to be confused with the tested part, chosen and written down in the part's check folder (for example the cage for the disk, the disk for the cage). A neighbour of the same kind (the next memory module) cannot be the control, because naming that kind there would be right. If a part has no nearby part of a different kind that can be marked alone, the control is "not possible" and is written down with the reason.
3. **The disk and its cage.** 0026 split them: `base/drive-cage/cage525` and `base/hard-disk/hd40`, each with its own meshes and hover label, the disk in the cage's `slot.drive_35`. The tint is already exact per part; what still joins them is the game's edge outline, drawn from depth inside the hovered part's boxes and widened (see 0025-general-highlights). Suggested: the check marks only the part's own meshes (the exact tint, not the edge outline), so cage and disk are checked separately. If the spec finds that cannot be done, the pair is reported as unable to pass until 0025-general-highlights lands (M4). Kieron's acceptance of the exception on #132 stands.
4. **Who runs it.** Suggested: the session that draws a part runs the check on the laptop and posts the result on that part's PR; a PO checks the prompt is the committed one.
