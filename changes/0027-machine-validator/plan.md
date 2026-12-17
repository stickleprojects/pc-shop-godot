# Plan: A machine that can check itself

Spec: ./spec.md

## Approach

A machine is the tree of fitted parts that 0019 builds (`FittedPart`). The check starts on the part: `FittedPart.Problems(conditions)` applies the rules to itself, then asks each part fitted in it the same, so the case asked for its problems asks the board, which asks its card (R2). The `conditions` (the rules file's data, and what the part is told about its surroundings, such as the supply at the level above) are passed down; a rule is one small class with one method, `Problems(part, conditions)`, returning `MachineProblem`s (part, kind, message). A new kind of problem is a new rule in the list the conditions carry; no existing rule or part type changes (R13). Nothing is stored: every call works the answer out again, so fitting a bigger supply and asking again simply leaves the problem out (R8). Only the job's `faults` (a dead chip) stay on the part.

Built so that **milestone 1 already works end to end**: `make check-machines` runs on the first job's real machine and reports a real problem. Each later milestone adds one rule, usable when it is done.

- **Sizes** come from the committed `.glb` files: `GlbBounds` (Core, `System.Text.Json` and the glTF's own accessor min/max; no Blender) gives each part's box and each slot point's transform. Core only needs Godot's value types (`Aabb`, `Vector3`, `Transform3D`), already on ADR 0001's allowlist.
- **Data** is `data/machine_rules.json`: the standard size per slot type, the touch allowance, the sit-in-slot depth per slot type, and the list of known exceptions (each a part id, the one check it is excused from, and the reason).
- **The command** is a thin console project `tools/MachineCheck/` (arguments, file reading, printing, exit code); everything it decides is in Core (`MachineReport`), where xUnit tests it. `make check-machines` runs it, and `make check` includes it, so CI runs it with no workflow change.
- **Build or adopt:** glTF is read by hand (about 100 lines) rather than with a glTF library: it needs only bounds and node transforms, and Core may not take on a dependency for it. A schema library for the rules file isn't used for the reason 0019 gave: `ShopJson` already names the key in each error.
- Depends on 0019 (part folders, `Part.Slots`, `FittedPart`) and its M6 (`Part` power figures: `draws` and `supplies` per rail). M4 below reads them in whatever form M6 lands; if that differs from `PartPower` as sketched in 0019's plan, M4 follows M6 and notes it.
- **Decision recorded (design detail, not in the spec):** the case is a container. Its box is not compared with the parts inside it; every other pair is compared. This is a `containers` list of kinds in the rules file.

## Steps

**M1. The size check, end to end (the MVP).**
1. Core: `GlbBounds`, `MachineProblem`, `IMachineRule`, `FittedPart.Problems`, `SizeRule`, `KnownExceptions`, `MachineRules` (reads the rules file, errors name the key), `MachineReport` (text and exit code). Part ids in problems read like `base/hard-disk/hd40 (in slot.bay_525_upper of base/case/at-desktop)`.
2. `data/machine_rules.json` with the standard sizes (measured against the shipped models first; real standards, with a source in a comment-key) and the one exception: `base/hard-disk/hd40`, size check only, reason "the cage reaches down through the empty lower bay (0026 splits it off)".
3. `tools/MachineCheck/`, `make check-machines`, the line in `make check`, and `tools/tests/machine_check_test.sh` (shipped jobs exit 0 and print the exception; a fixture job with an oversize part exits non-zero and prints it).
- **Demo:** `make check-machines` passes and prints the hard disk's exception; with the exception removed it fails on the disk.

**How M1 grows:** M1 has the one rule, the rules file with sizes and exceptions, and the whole path (part asks its parts, report, command, `make check`). Each later milestone adds one rule class and its data keys, and nothing in M1 is rewritten. M1 leaves out on purpose: slot layout, collisions and power (so `conditions` carries only the rules and exceptions at first), the outside-folder option, and the documents.

**M2. Slots.** `SlotLayoutRule`: two slots of one part overlap (their standard-size boxes intersect beyond the touch allowance), or face each other (opposite up axes, each box holding the other's point). One problem per pair. Also the outside-folder option: `--job <file> --parts <folder>`.

**M3. Room.** `CollisionRule`: world boxes (the parent's slot-point transform times the part's own), compared by pair except a container with what is in it. Parent and child may overlap by the slot type's sit-in-slot depth, anything else by the touch allowance only. The hard disk with a second drive in the lower bay is reported here (the exception covers size only). Game: one in-engine test that Core's boxes equal the placed nodes' boxes in `MachineAssembly` (what the engine adds: the placement itself).

**M4. Power.** `PowerRule` at the node that holds a supply and other parts: each part's draw is its own plus that of the parts in it, summed per rail against the supply, drives against the supply and not the motherboard. Needs 0019 M6's figures.

**M5. Documents and PR.** README, `docs/model-data.md`, `CLAUDE.md` (the command), `docs/pc-architecture.md` (the rule of R8: lasting facts stored, the rest worked out), `docs/parts.md` if 0019 has it; a doc test for each. Then the verifier and the PR.

`build.md` holds the milestones; the build starts when 0019 has merged.

## Verification

- **Definition of done:** Any code, Command or CLI, Data or schema

During the build, run only the suites named, filtered; `make lint` before a push; the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `MachineCheckTests` (xUnit): a case, board, card, supply and drive; then the same with one deliberate fault | empty list; one problem |
| AC2 (R2) | `MachineCheckTests`: a card on a board in a case with an oversize card; the same card in no machine | found from the case; not reported |
| AC3 (R3) | `MachineProblemTextTests`: each kind from AC4 to AC9 | exact text: part, slot or rail, found against allowed |
| AC4 (R4) | `SizeRuleTests`: one over, one exactly at the size; a changed `machine_rules.json` | reported; nothing; the new size applies |
| AC5 (R5) | `SlotLayoutRuleTests`: overlap, facing pair, nine facing (36 pairs, each once), good layout | as named |
| AC6 (R6) | `CollisionRuleTests`: stacked chip and heat sink, two branches (card and drive cage), touching, within sit-in depth, a part in an L-shape's empty corner | collision, collision, none, none, collision. In engine: `MachineAssemblyTest` boxes agree with the placed nodes |
| AC7 (R7) | `PowerRuleTests`: over, within, own plus contained draw, drives against the supply | as named |
| AC8 (R8) | `PowerRuleTests`: overdrawn, fit a bigger supply, ask again; a reflection test that no type of the part tree holds a problem; a dead chip stays on the part and is never listed | gone; none; yes |
| AC9 (R9) | `MachineCheckTests`: a machine with a dead graphics card | empty list |
| AC10 (R10) | `KnownExceptionsTests`: disk in the upper bay not too big; a second drive in the lower bay reported as a collision; the report lists the exception and reason | pass |
| AC11 (R11) | `GlbBoundsTests`, no Blender: sizes of every shipped `.glb` against an independent read of the vertex data, and equal to the sizes the checks use; `part.json` with a size key is refused | equal; refused |
| AC12 (R12) | `tools/tests/machine_check_test.sh` through `make test-tools`; `make check` text | shipped jobs: 0 and the exception printed; bad job: non-zero and the problem; outside folder checked; `check-machines` in `make check` |
| AC13 (R13) | `MachineCheckTests`: a test-only rule added to the list; the case type unchanged | its problem appears; no other file edited |
| AC14 (R14) | `make lint` (PCS0005), `GodotAllowlistTests`, `make coverage` | exit 0; 90% lines, 80% branches; no rule outside `src/Core` (a test searches `src/Game` and `tools/`) |
| AC15 (R15) | `DocumentedMachineCheckTests`, `make check-docs` | the command in README, `docs/model-data.md`, `CLAUDE.md`; the rule in `docs/pc-architecture.md` |
| Data row | invalid rules files: each key missing, wrong type, unknown; an exception with no reason | the error names the key |
| Documents row | the documented commands run | pass |

## Risks

- **The shipped models may not fit real standard sizes.** M1 measures them first. If a shipped part other than the hard disk is over, or the case's own slots overlap, I stop and ask Kieron whether to fix the model or set the standard to it; no new exception is added without him.
- **Slot point placement**: Core's boxes must equal where `MachineAssembly` puts the parts; the in-engine test in M3 guards it. Rotations other than multiples of 90° make a box conservative (larger); none are shipped.
- **The container limit:** a part that sticks out through the case is not reported, because the case's box is not compared with what is in it. 0026's drive cage must join the `containers` list when it is added.
- **0019 M6 isn't merged**, so M4's input (the power figures) may differ; M1 to M3 do not need it.
- Architecture decision needed: none; no ADR trigger met (ADR 0001 allowlist unchanged: `Aabb`, `Vector3`, `Transform3D` already on it) (no ADR).

## Descopes

None.
