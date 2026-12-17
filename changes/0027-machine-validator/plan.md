# Plan: A machine that can check itself

Spec: ./spec.md

## Approach

A machine is the tree of fitted parts that 0019 builds (`FittedPart`). The check starts on the part: `FittedPart.Problems(conditions)` applies the rules to itself, then asks each part fitted in it the same, so the case asked for its problems asks the board, which asks its card (R2). The `conditions` (the rules file's data, and what the part is told about its surroundings, such as the supply at the level above) are passed down; a rule is one small class with one method, `Problems(part, conditions)`, returning `MachineProblem`s (part, kind, message). A new kind of problem is a new rule in the list the conditions carry; no existing rule or part type changes (R13). Nothing is stored: every call works the answer out again, so fitting a bigger supply and asking again simply leaves the problem out (R8). Only the job's `faults` (a dead chip) stay on the part.

Built so that **milestone 1 already works end to end**: `make check-machines` runs on the first job's real machine and reports a real problem. Each later milestone adds one rule, usable when it is done.

- **Sizes** come from the committed `.glb` files: `GlbBounds` (Core, `System.Text.Json` and the glTF's own accessor min/max; no Blender) gives each part's box and each slot point's transform. Core only needs Godot's value types (`Aabb`, `Vector3`, `Transform3D`), already on ADR 0001's allowlist.
- **Data** is `data/machine_rules.json`, per slot type: the **opening** (the measurements that must match, such as a drive bay's width; the others are free: height, depth, an ISA card's length), the **standard size** (for notes only), and the sit-in-slot depth; and the touch allowance. There is no exception list.
- **Three kinds of finding (Kieron's R4, R5 and R10, as merged in #123).** An *error* fails the command: a part that can't go in its slot (wrong type, or larger than the opening in a measurement the slot type fixes, or, for a part with slots of its own, smaller than the opening of a slot type it says it takes: a 1-inch cage that takes 5.25-inch drives), or parts that hit each other (the room check). A *note* is printed and never fails: a part larger than the standard size that still fits, a case with no room for a standard-size part in one of its slots, and slots whose standard-size room overlaps while their openings don't (a tight case). `MachineProblem` has a `Severity` (error or note).
- **A part asks its parts; the part kinds stay out of it.** A problem that belongs to one kind of part (M4 of the roadmap: a chip with too little power) is a rule that applies to that kind, found through the part's data (`Part.Kind`) in the rule's `Applies(part)`, not a `switch` on the kind (`docs/review-rules.md`, rule 3).
- **The command** is a thin console project `tools/MachineCheck/` (arguments, file reading, printing, exit code); everything it decides is in Core (`MachineReport`), where xUnit tests it. `make check-machines` runs it, and `make check` includes it, so CI runs it with no workflow change.
- **Build or adopt:** glTF is read by hand (about 100 lines) rather than with a glTF library: it needs only bounds and node transforms, and Core may not take on a dependency for it. A schema library for the rules file isn't used for the reason 0019 gave: `ShopJson` already names the key in each error.
- Depends on 0019 (part folders, `Part.Slots`, `FittedPart`) and its M6 (`Part` power figures: `draws` and `supplies` per rail). M4 below reads them in whatever form M6 lands; if that differs from `PartPower` as sketched in 0019's plan, M4 follows M6 and notes it.
- **Decision recorded (design detail, not in the spec):** the case is a container. Its box is not compared with the parts inside it; every other pair is compared. This is a `containers` list of kinds in the rules file.

## Steps

**M1. The size check, end to end (the MVP).**
1. Core: `GlbBounds`, `MachineProblem`, `IMachineRule`, `FittedPart.Problems`, `OpeningRule` (can it go in, and is a part with slots of its own big enough for them, measured from its own box), `SizeNoteRule` (larger than standard), `MachineRules` (reads the rules file, errors name the key), `MachineReport` (text and exit code). Part ids in problems read like `base/hard-disk/hd40 (in slot.bay_525_upper of base/case/at-desktop)`.
2. `data/machine_rules.json` with each shipped slot type's opening and standard size, measured against the shipped models first. The openings are the case's own (the hard disk's cage is 0.150 m wide, the same as this case's bay covers; a real 5.25-inch drive is about 0.146 m, so the comparison is with the opening, not a standard drive). A source for each standard size sits in a source key.
3. `tools/MachineCheck/`, `make check-machines`, the line in `make check`, and `tools/tests/machine_check_test.sh` (shipped jobs exit 0 and print the hard disk's note; a fixture job with a too-wide drive exits non-zero and prints it).
- **Demo:** `make check-machines` passes and prints the hard disk's note (larger than the standard size, blocks the bay below); a too-wide drive in the fixture job fails.

**How M1 grows:** M1 has the one rule, the rules file with openings and standard sizes, and the whole path (part asks its parts, report, command, `make check`). Each later milestone adds one rule class and its data keys, and nothing in M1 is rewritten. M1 leaves out on purpose: slot layout, collisions and power (so `conditions` carries only the rules and the data at first), the outside-folder option, and the documents.

**M2. Slots.** `SlotLayoutRule`: two slots of one part overlap (their openings intersect beyond the touch allowance: an error; only their standard-size room: a note), or face each other (opposite up axes, each opening holding the other's point). One finding per pair. Also the outside-folder option: `--job <file> --parts <folder>`.

**M3. Room.** `CollisionRule`: world boxes (the parent's slot-point transform times the part's own), compared by pair except a container with what is in it. Parent and child may overlap by the slot type's sit-in-slot depth, anything else by the touch allowance only. A second drive in the lower bay, under the hard disk's cage, is reported here as an error. A card too long for the case's room, such as a double-length card reaching the drive cage, fails here too, and the same card in a case with room for it does not. `RoomNoteRule` gives the notes of R10, including a note, by how much, when a fitted part sticks out of the case's box (a hole in a wall is fine, so it is only a note): a standard-size part that wouldn't have room in a slot (a case too tight for a standard supply: it would run into another fitted part or stick out of the case), and a part larger than standard that fits. Game: one in-engine test that Core's boxes equal the placed nodes' boxes in `MachineAssembly` (what the engine adds: the placement itself).

**M3b. Pieces (finishes M3; Kieron, 18 Dec 2026 (his words, relayed by the PO session): "1, but enhance and support nested items in the same folder sharing the same parts file, this will ease the admin of non-removable parts").** M3's room check failed the shipped first job: the motherboard's single box (0.012 m: plate plus the 8 mm ISA slot) overlapped the supply and the hard disk's cage. One box per part stays (R6), so the ISA slot becomes a part of its own held in the board's folder, a *piece*:
1. Core: `PartPiece` (node, name, slots; id `<parent id>#<node>`), `Part.Pieces`, `PartCatalogue` reads the optional `pieces` key (`removable` required and false; unknown key, duplicate point or node, a point in `slots` and a piece, a node missing from the model: each an error that starts with the part id and names the key), `ShopJson.Flag`. A piece's slots are in `Part.Slots` too, so the job and the game are unchanged.
2. Core: `GlbBounds` gives the box of a node (`NodeBox`), the model without given nodes (`Without`) and `HasNode`; `MachineConditions.ModelOf(part)` is a part's own model (its box is its model without its pieces) and every rule asks for it; `PlacedPart` places each piece as a child of its parent with the node's box, holding the parts fitted in its slots; `CollisionRule` does not compare a piece with its parent; `RoomNoteRule` and `OpeningRule` measure a piece's slots from the piece.
3. Data: `mb386`'s `part.json` lists the ISA slot (`isa_slot`, "ISA slot", `removable` false, `slot.isa.1`) under `pieces` and no longer under `slots`; `build.py` and `model.glb` are unchanged.
4. Docs: `docs/model-data.md` (`pieces`), `docs/parts.md` (step 3 and *A piece held in its parent's folder*), `docs/pc-architecture.md` (a piece is a part of the tree with no id of its own).
- **Tests:** `PartPieceTests` (valid, each error, the shipped board), `GlbBoundsTests` (node box, remainder box), `CollisionRuleTests` (the plate does not collide with a supply at the socket's level, a card in the piece, the shipped first job has no error), `DocumentedPartsTests`; in engine the boxes test (`MachineAssemblyTest`) also compares each piece with its node.
- **Demo:** `make check-machines` exits 0 on the shipped first job.

**M4. Power.** `PowerRule` at the node that holds a supply and other parts: each part's draw is its own plus that of the parts in it, summed per rail against the supply, drives against the supply and not the motherboard. Needs 0019 M6's figures. A part with no power figure draws nothing in the sum (Kieron, 17 Dec 2026: "ive never heard of a mobo actually using power worth measuring; nor the fan"): no extra rule, note or output for it; the CPU and memory of 0026 carry their own figures.

**M5. Documents and PR.** README, `docs/model-data.md`, `CLAUDE.md` (the command), `docs/pc-architecture.md` (the rule of R8: lasting facts stored, the rest worked out), `docs/parts.md` if 0019 has it; a doc test for each. Then the verifier and the PR.

`build.md` holds the milestones; the build starts when 0019 has merged.

## Verification

- **Definition of done:** Any code, Command or CLI, Data or schema

During the build, run only the suites named, filtered; `make lint` before a push; the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `MachineCheckTests` (xUnit): a case, board, card, supply and drive; then the same with one deliberate fault; then with only a note | empty list; one problem; valid (a machine is valid when it has no errors, even with notes, because `Problems` returns both) |
| AC2 (R2) | `MachineCheckTests`: a card on a board in a case with an oversize card; the same card in no machine | found from the case; not reported |
| AC3 (R3) | `MachineProblemTextTests`: each kind from AC4 to AC9 | exact text: part, slot or rail, found against allowed |
| AC4 (R4) | `OpeningRuleTests`, `SizeNoteRuleTests`: a drive wider than the bay's opening, one exactly as wide, a double-length card (free length), a taller or deeper drive (free), a 1-inch cage with a 5.25-inch slot, a wrong-type part; larger than standard but fitting; a case with no room for a standard supply; a changed `machine_rules.json` | error; nothing; nothing; nothing; error; error; a note, exit 0; a note; the new data applies |
| AC5 (R5) | `SlotLayoutRuleTests`: overlap of openings, facing pair, nine facing (36 pairs, each once), two slots whose openings are apart but whose standard-size room overlaps, good layout | as named, the apart-but-tight pair gives a note and no error |
| AC6 (R6) | `CollisionRuleTests`: stacked chip and heat sink, two branches (card and drive cage), touching, within sit-in depth, a part in an L-shape's empty corner, a double-length card that reaches the drive cage, the same card in a roomier case | collision, collision, none, none, collision, collision, none. In engine: `MachineAssemblyTest` boxes agree with the placed nodes |
| AC7 (R7) | `PowerRuleTests`: over, within, own plus contained draw, drives against the supply, a part with no figure draws nothing | as named |
| AC8 (R8) | `PowerRuleTests`: overdrawn, fit a bigger supply, ask again; a reflection test that no type of the part tree holds a problem; a dead chip stays on the part and is never listed | gone; none; yes |
| AC9 (R9) | `MachineCheckTests`: a machine with a dead graphics card | empty list |
| AC10 (R10) | `HardDiskNoteTests`, `RoomNoteRuleTests` (the standard sizes read from the data file, tested by changing the data; a part sticking out of the case's box gives a note saying by how much): a double-length card that fits gives a note and no problem; a case too tight for a standard supply gives a note; a machine with only notes is valid; the hard disk with its cage in the upper bay is not an error and gets a note; a second drive in the lower bay is an error from the room check; the report prints the note | pass (R10's exception becomes a note, as the amended spec words it) |
| AC11 (R11) | `GlbBoundsTests`, no Blender: sizes of every shipped `.glb` against an independent read of the vertex data, and equal to the sizes the checks use; `part.json` with a size key is refused | equal; refused |
| AC12 (R12) | `tools/tests/machine_check_test.sh` through `make test-tools`; `make check` text | shipped jobs: 0 and the notes printed; bad job: non-zero and the problem; outside folder checked; `check-machines` in `make check` |
| AC13 (R13) | `MachineCheckTests`: a test-only rule added to the list; the case type unchanged | its problem appears; no other file edited |
| AC14 (R14) | `make lint` (PCS0005), `GodotAllowlistTests`, `make coverage` | exit 0; 90% lines, 80% branches; no rule outside `src/Core` (a test searches `src/Game` and `tools/`) |
| AC16 (R2, R6, R11) | `PartPieceTests`: a valid piece, a node the model lacks, a point twice or in both lists, `removable` true or missing, an unknown key, the shipped board; `GlbBoundsTests` node box and remainder; `CollisionRuleTests` | read; each refused naming the key; boxes as named |
| AC15 (R15) | `DocumentedMachineCheckTests`, `make check-docs` | the command in README, `docs/model-data.md`, `CLAUDE.md`; the rule in `docs/pc-architecture.md` |
| Data row | invalid rules files: each key missing, wrong type, unknown; a slot type with no opening | the error names the key |
| Documents row | the documented commands run | pass |

## Risks

- **The shipped models may not fit real standard sizes.** M1 measures them first. Being over the standard size is only a note. I stop and ask Kieron only for an error: a shipped part that can't go in its slot, or slots whose openings overlap; no part is excused without him.
- **Slot point placement**: Core's boxes must equal where `MachineAssembly` puts the parts; the in-engine test in M3 guards it. Rotations other than multiples of 90° make a box conservative (larger); none are shipped.
- **The container limit:** a part that sticks out through the case, or stands too tall for the cover, gets only a note (`RoomNoteRule`), not an error, because the case's box is not compared with what is in it. Until the drive cage is in `containers`, a part running into the disk-and-cage is an error, not a note. 0026's drive cage joins the `containers` list when it is added. The full check against the case's walls and holes needs real walls, not simple boxes: deferred (see Descopes).
- **0019 M6 isn't merged**, so M4's input (the power figures) may differ; M1 to M3 do not need it.
- Architecture decision needed: none; no ADR trigger met (ADR 0001 allowlist unchanged: `Aabb`, `Vector3`, `Transform3D` already on it) (no ADR).

## Descopes

- Descope: parts are not checked against the case's real walls and holes (a part poking through a wall is only a note, by how much it sticks out of the case's box, from `RoomNoteRule`), because it needs real walls and not simple boxes; the game's own colliders will stop a player breaking the rule, with refitting. Approved: Kieron, 17 Dec 2026: "we need to ensure nothing pokes through a wall in the case (a hole is fine), we can defer this for now if its too large, and ensure we create valid pcs and rely on in-game colliders to prevent someone breaking this rule during play." (relayed by the PO session; the spec's Out of scope lists it in #123).

- Descope: the game's loader (`ShopLoader.Catalogue`) does not check that a piece's node exists in the part's model, so AC16's "refuses ... a piece whose node is missing from the part's model" holds in Core (the catalogue given a models function) and in `tools/MachineCheck`, which `make check-machines` and CI run over every shipped part, but not when the game loads a part. Reason: it would need run-time `.glb` reading at every start, and the game loads only shipped parts today. Approved: Kieron, 18 Dec 2026, "Approved: Kieron, 2026-12-18" (reply on the review thread of PR #128).
