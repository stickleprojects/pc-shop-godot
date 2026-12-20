# Spec: Redraw the parts that failed the recognisable check

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

0030's recognisable-parts check (`docs/recognisable-parts.md`) failed 5 of 8 parts: drive_cage, hard_disk, cpu, drive_controller_card and memory. This change redraws, or shows better, those parts one at a time until each passes the unchanged protocol on fresh agents, with its pictures and answers committed. The protocol, the amber tint and the game's look do not change. Only the part folders concerned (`build.py`, `.glb`, README, check folder) and `tools/part_views.json` change; slots, attachment points, sizes and ids stay. When all five pass, the change's notes list each result and M3's first exit criterion can be ticked once the other parts it names are also done.

## Requirements

- R1. The protocol of `docs/recognisable-parts.md` stays as it is: the amber tint, the prompt, the views per feature in `tools/part_views.json` of every part other than `cpu` (R5) and, if R4 uses views, `drive_cage` and `hard_disk`, the synonym and forbidden lists, the bar (4 views, right kind in 3, never confidently another kind) and the negative control are unchanged, and nothing in the game's look changes.
- R2. The memory part (`simm1m`) is redrawn so that a module is told from a slot, by changing its folder's `build.py` and committed `.glb`, until it passes the unchanged protocol on fresh agents.
- R3. The drive controller card (`dc16`) is redrawn so that it reads as a drive controller and not as an expansion card, by changing its folder's `build.py` and committed `.glb`, until it passes the unchanged protocol on fresh agents.
- R4. The drive cage (`cage525`) and the hard disk (`hd40`) are redrawn, or shown in views where each is told from the other, until each passes the unchanged protocol on fresh agents.
- R5. The CPU's views per feature in `tools/part_views.json` show it at a size where the amber tint can be seen, in the same amber, until it passes the unchanged protocol on fresh agents; its model (`build.py`, `.glb`) changes only if the views are not enough.
- R6. Each part is worked one at a time, and for each of the five parts the pictures, the agents' answers and the result (views, views naming the right kind, any confident other kind, verdict) of its passing run are committed in its check folder.
- R7. The change is closed only when all five parts pass. Its notes list each part's result, and the result of each is posted as a comment on the PR.
- R8. The change touches only the part folders of `simm1m`, `dc16`, `cage525` and `hd40` (`build.py`, `.glb`, README), the CPU's (`c386`) `build.py`, `.glb` and README only if AC11's notes record that the views were not enough, `tools/part_views.json`, and this change's folder (its notes and its `checks/<kind>/` folders). Slots, attachment points, sizes and ids of every part stay unchanged, so 0036 and 0038 are unaffected, and no other file in the board's folder or elsewhere changes.
- R9. Every changed part's `.glb` is made by its folder's `build.py`, is committed, and `make models-check` still matches byte for byte; no `.blend` is committed.
- R10. If no redraw tells the drive cage and hard disk apart in the four views, the protocol is not changed in this change: the pictures go to Kieron first.

## Acceptance criteria

- AC1 (R1): `git diff` against `main` shows no change to `docs/recognisable-parts.md`, to the prompt, the synonym and forbidden lists, or the tint colour and strength used by the picture script and `PartPicturesTest`, and no change under `src/Game` that alters how the game looks or plays, and `git diff` of `tools/part_views.json` against `main` changes only the `cpu` entry and, where AC8 records a view change, the `drive_cage` and `hard_disk` entries; every other part's views are identical.
- AC2 (R1): Every run recorded in this change uses the committed prompt and lists, the 4 views, the bar of 3 right and no confident other kind, and the negative control, shown by each check folder's `prompt.md` being identical to the one in `docs/recognisable-parts.md`'s protocol.
- AC3 (R2): `simm1m`'s check folder holds 4 views, `prompt.md`, answers from fresh agents, control pictures and answers, and a result of "pass"; at least 3 of 4 answers name memory or a listed synonym as the best answer, none is a confident other kind (none says "expansion slot" or another kind without being unsure), and the control does not fail.
- AC4 (R2): `simm1m`'s `build.py` and `.glb` differ from `main`, and its README states what tells a module from a slot.
- AC5 (R3): `dc16`'s check folder holds 4 views, `prompt.md`, answers from fresh agents, control pictures and answers, and a result of "pass"; at least 3 of 4 answers name a drive controller or a listed synonym as the best answer, none is a confident "ISA expansion card" or other kind, and the control does not fail.
- AC6 (R3): `dc16`'s `build.py` and `.glb` differ from `main`, and its README states what makes it read as a drive controller.
- AC7 (R4): `cage525`'s and `hd40`'s check folders each hold 4 views, `prompt.md`, answers from fresh agents, control pictures and answers, and a result of "pass": for each, at least 3 of 4 answers name its own kind (cage or disk, or a listed synonym) as the best answer, none is a confident answer naming the other of the pair or any other kind, and the control does not fail.
- AC8 (R4): `cage525`'s and `hd40`'s READMEs state the shape or view in which each is told from the other, and the change to `build.py` and `.glb` or to `tools/part_views.json` that gives it is in the diff against `main`.
- AC9 (R5): `cpu`'s check folder holds 4 views, `prompt.md`, answers from fresh agents, control pictures and answers, and a result of "pass": at least 3 of 4 answers name a CPU or a listed synonym as the best answer, none is a confident other kind, and the control does not fail.
- AC10 (R5): In the CPU's pictures from the passing run, the part's amber-tinted area is larger than the 376 pixels of the failed run, counted by the picture script's mapping or a count of tinted pixels, and the tint is the same amber as before.
- AC11 (R5): `git diff` against `main` shows `tools/part_views.json` changed for `cpu`; the CPU's `build.py` and `.glb` are unchanged unless the change's notes record that the views were not enough, with the pictures and answers of the failed attempt.
- AC12 (R6): The change's notes record the parts in the order they were worked, each finished (passing, or recorded as stuck under R10) before the next begins, shown by the order of the entries in the notes or of the commits; each part's folder holds the pictures, answers and result of its passing run.
- AC13 (R6): For each of the five parts, the committed result states the number of views (4), the number of views naming the right kind, whether any view named another kind confidently, and the verdict.
- AC14 (R7): The change's notes list the result of each of the five parts, and the PR carries one comment per part with the same numbers; the change is not closed (`change.toml` status stays "open") while any part has not passed.
- AC15 (R8): `git diff --name-only` against `main` lists only `build.py`, `model.glb` and `README.md` in `src/Game/assets/parts/base/` `memory/simm1m`, `drive-controller/dc16`, `drive-cage/cage525` and `hard-disk/hd40` (and in `cpu/c386` only if AC11's notes record it), `tools/part_views.json`, and files in this change's own folder.
- AC16 (R8): For every part in the shipped library, the slots, attachment points, sizes and ids in its data are identical before and after (`git diff` against `main` shows no change to them), and the existing core and in-engine tests for them (`make test`, run through `~/.local/bin/heavy`) pass.
- AC17 (R9): `make models-check`, run through `~/.local/bin/heavy`, exits 0, with each changed part's `.glb` rebuilt from its `build.py` identical byte for byte, and `git ls-files` shows no `.blend` file and tracks each changed part's `model.glb`.
- AC18 (R10): Where the cage and disk could not be told apart in the four views, the change's notes list the pictures and answers of the attempts and the question to Kieron, `docs/recognisable-parts.md` is unchanged (AC1), and the pair is not recorded as passed.

## Policy concerns

None. No policy skill (`sdlc-security-policy`) applies: the change handles no user data, credentials, network access or external dependencies. The check's agents are given only the committed prompt and pictures, with no project details.

## Out of scope

- Any change to the protocol, the prompt, the tint colour, the synonym or forbidden lists, or the bar (including hiding one of the cage and disk for a picture); if the pair cannot be told apart, this goes to Kieron (R10).
- The other three parts of 0030 (motherboard, floppy drive, power supply) that passed.
- Any change to slots, attachment points, sizes or ids, to the board's folder, and to anything under `src/Game`.
- Ticking M3's first exit criterion, which waits on the other parts it names.

## Open questions

1. **Cage and disk.** If no redraw tells the pair apart in the four views, what then? Suggested: come back to Kieron with the pictures before changing the protocol (R10, AC18).
2. **Where the CPU's views go.** The CPU's view choices live in `tools/part_views.json`, shared by all parts' picture runs. Suggested: only the CPU's entry changes (AC11, AC15) (and the `drive_cage` and `hard_disk` entries if R4 uses views).
