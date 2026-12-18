# Spec: A stricter check that a part is recognisable

Intent: ./intent.md

## Summary

0026's AC27 (a fresh AI agent names a part from four unlabelled pictures) is replaced by a written protocol that runs the same way for every part and can be audited from what is committed. `docs/recognisable-parts.md` holds the protocol. Per part, the exact neutral prompt and the word-for-word answers are committed. Views are chosen per recognisable feature (the rear included) and each view's reason is recorded. The mark covers only the part's own meshes. A negative control shows the same views with a neighbouring part of a different kind marked. The bar stays at 4 views, the right kind in at least 3, never confidently another kind. `tools/part_pictures.sh` and `PartPicturesTest` change as far as the views, the mark and the control need. All 8 of 0026's parts are checked again, the drive cage and the hard disk first. A part that fails is reported, not redrawn. There is no change to the game as played.

## Requirements

- R1. `docs/recognisable-parts.md` describes the check for every future part: the steps, the bar (4 views, the right kind named in at least 3, never confidently another kind), the negative control, how a failed part is handled, and who runs it.
- R2. For each checked part, the exact prompt given to each fresh agent is committed beside its answers as `prompt.md`. The prompt is neutral: it names no part, no list of kinds and no PC. The answers are kept word for word, not summarised.
- R3. Each checked part's README lists its recognisable features and which view shows each. Views are chosen per feature, the rear or connector end included where the part has features there. `mapping.txt` gives each view's reason. Every view lies inside what a player can reach: turning the case is unlimited (`src/Core/OrbitView.cs`), tilt and zoom are inside the case's view limits. A feature that no reachable view shows is written "not visible to the player" and does not count towards recognition.
- R4. In the pictures, the mark covers only the part's own meshes. Where the game's highlight also covers a neighbour (as the edge outline does for cage and disk), the check says so, and that pair cannot pass on those pictures.
- R5. Per part, the same views are shown again with a neighbouring part of a different kind marked instead (the negative control). If the fresh agent names the tested part's kind there, the part fails. The control part is written down in the part's check folder; where no such part can be marked alone, the control is written as "not possible" with the reason.
- R6. The bar is unchanged from 0026: 4 views per part; the right kind (the hover name or a plain synonym) named in at least 3; never confidently another kind in any.
- R7. All 8 of 0026's parts (CPU, drive cage, drive controller, floppy drive, hard disk, memory, motherboard, power supply) are checked again under this protocol, the drive cage and the hard disk first. Each has its pictures, `prompt.md`, answers, control pictures and answers, and a result (pass, or fail with its pictures and answers) committed and posted on the PR. A part that fails is not redrawn in this change.
- R8. `tools/part_pictures.sh` and `PartPicturesTest` make the pictures of R3 to R5: per-feature views, the mark on the part's own meshes only, and the control pictures with a named neighbour marked. They still end at once without `PART_PICTURES_ID`, so `make frames` is not slowed, and they open no visible window and play no sound.
- R9. This change merges before 0028's in-place picture milestone begins, and changes nothing in the game as played.

## Acceptance criteria

- AC1 (R1): `docs/recognisable-parts.md` exists and states each of: the steps, the bar of 4 views, 3 right and no confident other kind, the negative control, how a failed part is handled, and who runs the check; `make validate` exits 0 with it in place. It also defines, for the answers: the committed prompt asks for one best answer first and then whether the agent is sure or unsure (still naming no part, no list of kinds and no PC); a view counts towards the 3 only when its best answer is the hover name or a listed synonym (a right kind given only among later alternatives does not count); a confident other kind is a best answer of another kind that the agent did not say it was unsure of (a hedged wrong answer is not confident, but the view does not count towards the 3); and the accepted synonyms for each of the 8 parts are listed in the document, committed before the first fresh agent runs, not changed after the answers are in, and no synonym also names a neighbour's kind ("drive" alone does not count for the hard disk).
- AC2 (R1): The document says where each artefact of a check is committed (`prompt.md`, answers, pictures, `mapping.txt`, control), and a core test or `make validate` finds each of the 8 parts' check folders holding those files as the document names them.
- AC3 (R2): Each of the 8 parts' check folders holds a `prompt.md` and one answer file per fresh agent with the agent's reply copied word for word; a test reads each `prompt.md` and finds no part name, no list of kinds and no word "PC" or "computer" in it.
- AC4 (R2): The `prompt.md` of every part is the same text, except for the lines naming the picture files, checked by a test comparing them.
- AC5 (R3): Each of the 8 parts' READMEs has a list of recognisable features, each with the view that shows it or the words "not visible to the player"; a test reads each README and finds every feature either with a view that exists in the part's `mapping.txt` or marked not visible.
- AC5b (R3): A feature marked "not visible to the player" is not counted in the result of AC12 (views naming the right kind are judged only on features that are visible); a test reads each README and result and finds none counted.
- AC6 (R3): Each part's `mapping.txt` gives a reason for each of its views, and the hard disk's views include one showing its rear (connector end).
- AC6b (R3): For each of the 8 parts, either `mapping.txt` holds a view showing its rear or connector end, or its README states that the part has no features there.
- AC7 (R3): For every view in every `mapping.txt`, a test in the core finds the turn, tilt and zoom inside the case's view limits, with no limit on the turn.
- AC8 (R4): Through the frame suite (real rendering), the picture of the hard disk marked and the picture of the drive cage marked differ in the pixels of the marked region, and the mark of one does not cover the other's meshes; each check folder records whether the highlight also covered a neighbour.
- AC8b (R4): For each of the 8 parts, a frame test finds the marked region of its pictures inside that part's own meshes.
- AC9 (R4): Where a pair's marks could not be separated, each folder of that pair says so, and the result of the pair is "cannot pass" in the change's notes.
- AC10 (R5): Each of the 8 parts' check folders holds control pictures (the same views, a neighbour of a different kind marked) with the control part named, or the words "not possible" with a reason; the control pictures differ from the part's own pictures in the marked region.
- AC11 (R5): For each part with a control, the fresh agent's answers on the control pictures are committed word for word, and the result records "fail" for the part if any of them names the tested part's kind.
- AC12 (R6, R7): For each of the 8 parts, the committed result states the number of views (4), the number of views naming the right kind, whether any view named another kind confidently, and the verdict; the verdict is "pass" only with at least 3 of 4, no confident other kind, and no control failure.
- AC12b (R7): For each of the 8 parts, the result (views, views naming the right kind, any confident other kind, verdict) is posted as a comment on the PR.
- AC13 (R7): The drive cage and the hard disk are checked before the other six, shown by the order of their entries in the change's notes (or of their commits).
- AC14 (R7): For each part that fails, the PR holds its pictures and answers, the change's notes list it, and `git diff` against `main` shows no change to its `build.py` or `.glb`.
- AC15 (R8): `tools/part_pictures.sh PART_ID OUT_DIR`, run on the laptop through `~/.local/bin/heavy`, writes four 640×480 `view_N.png` files and `mapping.txt` for the part, and the control pictures for the control part; it exits 0.
- AC16 (R8): `PartPicturesTest`, run with no `PART_PICTURES_ID`, ends at once and passes, and `make frames` stays inside its limit in `tests/time_limits.json`.
- AC17 (R8): The picture script run under xvfb with the Dummy audio driver opens no visible window and plays no sound (the run sets the Dummy driver and uses the virtual display only).
- AC18 (R9): `git diff` of the merged change shows no change under `src/Game` that alters play, and `make test-job` passes as before.
- AC19 (R9): The change's PR is merged before 0028's in-place picture milestone begins, and the 0028 spec's statement that the picture script is unchanged is read as unchanged by 0028 (noted in the change's notes).

## Policy concerns

None. `sdlc-security-policy` applies to user data, credentials, network and dependencies; the check runs locally on the laptop with no network, credentials or new dependency.

Two notes for the product owner:
- The intent, the spec for 0028 (R2, AC3) says the picture script is used and not edited. This change edits it first; 0028 must treat 0030's version as its starting point.
- CLAUDE.md says local test runs need Kieron's approval first, and that Godot or xvfb runs go through `~/.local/bin/heavy` after checking `$XDG_RUNTIME_DIR/cpu-quiet`. The check runs fall under both.

## Out of scope

- Redrawing a part that fails (unless Kieron asks for it in this change).
- Changing the sizes of the check (4 views, 3 of 4).
- Running the check in CI, or taking reference images from a local GPU.
- Changing the game's highlight or edge outline (0025-general-highlights).
- The part test bench (0028).

## Open questions

These are for the product owner. The suggestions are from the intent and are not decided here; the requirements above hold whichever way each is answered, except where noted.

1. **A part that fails the re-check.** Suggested: report it on the PR with its pictures and answers, list it in the change's notes, and redraw it in a follow-up change per part, unless Kieron asks for it here. (R7 and AC14 assume nothing is redrawn here.)
2. **Which neighbour is the control.** Suggested: a nearby part of a different kind that is most likely to be confused with the tested part (the cage for the disk, the disk for the cage), written down in its check folder; a neighbour of the same kind cannot be the control; "not possible" with the reason where none can be marked alone.
3. **The disk and its cage.** Suggested: the check marks only the part's own meshes (the exact tint, not the edge outline), so cage and disk are checked separately. If that cannot be done, the pair is reported as unable to pass until 0025-general-highlights lands (M4). (R4 and AC8, AC9 cover both outcomes.)
4. **Who runs it.** Suggested: the session that draws a part runs the check on the laptop and posts the result on that part's PR; a PO checks that the prompt is the committed one.
5. **How a "confident" other kind is judged** (R6, AC12). The intent keeps 0026's wording, "never confidently another kind", without a test for confidence. The spec leaves this to the protocol document; the product owner may want it defined (for example, another kind named as the answer rather than as one of several guesses).
   Decided by the PO (from 0026 AC27): defined in AC1.
