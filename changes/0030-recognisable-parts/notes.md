# Notes: 0030-recognisable-parts

## Parts checked, in the order checked

1. drive_cage: fail (0 of 4 views name a drive cage; the four answers are "floppy disk drive", all unsure). Pair with hard_disk: cannot pass.
2. hard_disk: fail (4 of 4 views name a hard disk drive, but the control, the cage marked, was also named a hard disk drive in 4 of 4). Pair with drive_cage: cannot pass.
3. cpu: fail (0 of 4; the agent could not find the mark, 376 tinted pixels).
4. drive_controller_card: fail (0 of 4; every answer is the forbidden near-synonym "expansion card").
5. floppy_drive: pass (4 of 4, control not named).
6. memory: fail (0 of 4; the agent could not find the mark, 449 tinted pixels).
7. motherboard: pass (4 of 4, control not named).
8. power_supply: pass (4 of 4, control not named).

## Pairs that cannot pass

- drive_cage and hard_disk: their marked regions overlap on these pictures, so each folder's `result.md` says so. (The tint covers only each part's own meshes; the overlap is the disk seen through its cage.)

## Failed parts

drive_cage, hard_disk, cpu, drive_controller_card, memory. Reported, not redrawn: `git diff` shows no change to any `build.py` or `.glb`. A follow-up change redraws them, unless Kieron asks for it here.

## What the answers show (for the follow-up)

- Several agents wrote that they could not see the tint (cage, cpu, memory, and the controls). The mark is a 50% alpha tint on the part's own meshes; on small or green parts it barely shows. The protocol is unchanged, so these answers stand.
- The drive cage holds the disk, so the disk is the part that is seen; the tint on the cage alone is hardly visible.

## 0028

0028 starts from this change's `tools/part_pictures.sh` (views from `tools/part_views.json`, the tint-only mark, the optional control id as third argument).

## Spec amendment (R9, AC19)

Kieron changed the order of 0030 and 0028 (PO terminal, 18 Dec ~16:30, as reported by the PO: "build the parts of 0028 that can be built without 0030"). R9 and AC19 now say this change merges before 0028's in-place picture milestone begins, not before 0028's build starts. This is a spec amendment for the review's "Session decisions: needs approval" thread; the wording is the PO's relay, and Kieron's reply on GitHub is the approval.
