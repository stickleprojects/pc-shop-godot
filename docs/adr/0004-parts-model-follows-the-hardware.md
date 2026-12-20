# ADR 0004: the parts model is heading towards the hardware's own shape

## Status

accepted as a direction (Kieron Wray, 2026-12-20); nothing is built by this ADR

## Context

- `Card` is one sealed record with a `CardKind` enum that holds only `Vga`. A second kind of card would add checks of the kind inside it.
- Kieron, 20 Dec 2026: "lest consider implementing the base models like the original hware did (not saying we should, just consider it), so isacard is a base class that other cards can implement and inherit if there is any code worth inherting, sata , ide these are all interfaces with a base class if there is any code worth inherting".
- Then: "agreed, but this is a significant architecture decision, parallel or future code needs to consider the future migraiton and not make it harder".

## Decision

The domain will model parts as the hardware does:

- **An interface for each connection** (what plugs into what), such as `IIsaCard` or `IIdeDevice`.
- **A base class only where there is shared code to inherit**, such as `IsaCard`. It waits for a second user of that code.
- **A class for each behaviour, not for each model.** Models that differ only in figures share a class and have their own `part.json`.
- **A fault stays a separate object the part holds.**
- Interfaces and base classes live in `src/Domain`, implementations in `src/Core` (the layout of change 0031).

The migration is its own change. **Until then, new and changed code must not make it harder:**

1. No new `switch` or `if` on a kind of part (`CardKind`, a kind id) outside the place that creates the part. Ask the part instead.
2. What a part does at power on or under a fault goes on the part, not on the machine, a slot or the Godot layer.
3. Code that only needs a connection takes it through the slot or an interface, not a named class of part. Do not add members that only one kind of part could answer to a type shared by all.
4. Do not add an interface or base class for a connection nothing uses yet.

## Alternatives considered

- **Keep one record per family with a kind enum:** simplest today; every new kind edits the shared type, and a third party cannot add one.
- **Build the hierarchy now:** with one card, most of `IsaCard` would be a guess.

## Consequences

- Reviews check the four points above (`docs/review-rules.md`, rule 11).
- Existing code that breaks them stays until a change touches it.

## Revisit when

- A plan adds a second kind of card, or a second device on one kind of connection.
- A plan lets third parties supply parts with behaviour of their own.
