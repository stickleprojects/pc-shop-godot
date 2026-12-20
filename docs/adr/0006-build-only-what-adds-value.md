# ADR 0006: production-quality code, written by us only where it adds value

## Status

accepted (Kieron Wray, 2026-12-20, by approving #193). Change 0035 adds the review rule (`docs/review-rules.md`, rule 12) and the tech lead definition (`docs/tech-lead.md`).

## Context

- Kieron, 20 Dec 2026, the reason: "for every line of code we write, we have to test it and we have to train someone else to find and udnersatnd it, and that goes against the value of writing it ourselves".
- Kieron, 20 Dec 2026: "write production quality code and only write it where its value add' - noone would write their own serializer - csvhelper and system.text.json or even newtonsoft are inherent"; and "if we dont need it, dont write it, if the production code uses a different mechanism to get the same info, use it and ensure its tested dont re-invent it".
- ADR 0001 expected this: it lists "mature libraries for anything the core needs (serialisation, collections, testing)" among what C# makes easier. In practice the choice was made case by case, or not at all. `src/Core/Jobs/ShopJson.cs` walks `JsonDocument` key by key; typed deserialisation was not weighed against it (plan 0006 says only "System.Text.Json"; plan 0019 compared it with a schema library).

## Decision

### The principle

What we write is production quality, and we write it only where it adds value. Code adds value when it is the game itself: its model and rules (faults, POST, slots, screws, power, what the player can do) and the thin glue that shows them. A solved problem (file formats, serialisation, argument parsing, image and signal basics) is not, and never gets a hand-built stand-in.

### How a developer decides

Before writing anything that is not a game rule, take the first that works:

1. Don't need it: don't write it.
2. The production code already does it: use that, and make sure it is tested. Tests included.
3. The .NET BCL, Godot's API or Python's standard library.
4. A well-known package.
5. Write it ourselves.

For 4 and 5 the plan's **Build or adopt** line names the candidates and says why each was not taken. Good reasons: none does the job; it cannot run where it is needed; using it takes as much code as writing it; it fails a package check. "Already tested", "too heavy" or "the library cannot" come with a link or a measurement.

### The stored shape is its own type

Kieron, 20 Dec 2026: "if we load a machine from config file (and i think we do) there should be a machineconfig to hold that part of the savegame - its difficult to see since everything is in one ns etc".

Today the job file is read key by key straight into runtime types (`ShopData.Parse`, `src/Core/Jobs/ShopData.cs:147`; the machine from `:169`, into `MachineInfo`, `MachineParts` and the `FittedPart` tree), and no type says what a machine looks like when stored. From now:

- What is read from or written to a file has a typed config record of its own (`MachineConfig`, `JobConfig`, `PartConfig`, ...), which the serializer fills. It holds what the file holds and no behaviour.
- One step checks it and maps it to the runtime model. The runtime model has no serialisation attributes, and config records are not used as the model.
- They live together, so they are found: `src/Core/Config/` (`PcShop.Core.Config`), which 0031's `docs/project-structure.md` does not have yet. The change that writes the first record adds its row. It is in `Core`, not `Domain`: records are implementation, not a base class or interface.
- A future save game stores a machine with the same `MachineConfig`, plus whatever state a job file has no key for. The save game is not designed here.

### Package checks

A new package needs: a stated reason (the security policy, `security.dependencies`), a pinned version, a licence that allows its use (MIT, Apache-2.0, BSD, MS-PL), a release within the last two years, and a note of what it brings with it and what it adds to the export.

### Where packages may go

Tests and tools may take a package that passes the checks; `src/Core` may too, on the terms under *Decided*. Nothing mechanical bars it today: PCS0005 and `GodotAllowlistTests` restrict Godot types only, and ADR 0001 says nothing against other packages. Plan 0027's "Core may not take on a dependency" was that plan's reading.

### The tech lead

A role that judges, and never approves (Kieron, 20 Dec: "i feel this is a tech lead agent role"). It adds a row to the roles table of ADR 0005:

| Role | What it is | Model | Runs |
|---|---|---|---|
| Tech lead | A subagent, not a session: judges build or adopt, whether hand-written code earns its keep, and pushback that comes without evidence | Opus | Once per plan whose Build or adopt line writes something ourselves |

On code PRs the same principle is a rule in `docs/review-rules.md`, checked by the Claude review on every push, at no extra session.

Its value is measured in ADR 0005's log: each run records `caught`, `decided` or `none`. It stays while half or more are not `none`; below a third for a month, it is dropped and the review rule carries on alone. Kieron-found faults of this kind (something hand-built that a library does) are recorded too.

### Existing code

Each change moves what it touches (the restructure rule of 20 Dec): no big-bang migration. This comes before the restructure: as change 0031 moves each area, that area moves onto the libraries. The list, with a recommendation for each, is `changes/0035-adopt-before-build/impact.md`.

## Decided

20 Dec 2026, chosen by Kieron in the PO review of #193 (picked from options):

1. **A NuGet package may enter `src/Core`**, one at a time, each named in an ADR amendment with the package checks above, and only packages that run with no engine on every target. Core ships with the game, so the bar is higher than for tools. The BCL needs no permission.
2. **The tech lead is an Opus subagent at plan time, plus the review rule**, with the keep and drop thresholds above. A script can find which plans need the call.
3. **The save game is not designed now.** Config records stay able to be written as well as read; what a save holds, its format and versioning belong to its own change.
4. **Config records live in `src/Core/Config/`** (`PcShop.Core.Config`), not `Domain`.
5. **The package checks and the tech lead's thresholds** are accepted as written.

## Alternatives considered

- **Judge each case as it comes:** how ShopJson grew into a reader for five kinds of file.
- **Never write what a library does, whatever it costs:** a large package for ten lines is more to understand, not less.
- **Config records beside each area** (`Core/Jobs`, `Core/Parts`): closer to their users, but the stored shape is then spread out, which is what Kieron found hard to see.
- **Deserialise straight into the runtime model:** shorter, but file format and model then change together, and a save game would need its own.
- **A tech lead session:** another standing cost for a judgement needed about once per plan.

## Consequences

- New code is shorter, and there is less to test and explain. There are dependencies to keep current.
- Moving strict readers to library ones can change error messages that tests assert. Change 0032 moved the job file's `machine` object to `MachineConfig`: a missing, unknown or wrongly typed key is now told in `System.Text.Json`'s longer words (the object's path, and the key), and a key named twice in `slots` still needs our own check, as the serialiser keeps the last one silently.
- Plans carry a Build or adopt line.

## Revisit when

- A package we took is abandoned, changes licence, or blocks a target or a Godot upgrade.
- The tech lead's value rate falls below a third for a month.
