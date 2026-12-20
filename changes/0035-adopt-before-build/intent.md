# Intent: production-quality code, written only where it adds value

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0030-adopt-before-build
Kind: tooling

## Problem

We write, test and have to explain code that the .NET libraries or well-known packages already provide, because nothing makes anyone weigh the choice. Kieron, 20 Dec 2026: "for every line of code we write, we have to test it and we have to train someone else to find and udnersatnd it, and that goes against the value of writing it ourselves".

## Proposed outcome

- [ADR 0006](../../docs/adr/0006-build-only-what-adds-value.md) is accepted: the principle, how to decide, and the tech lead role.
- What is stored in a file has a typed config record, apart from the runtime model (ADR 0006).
- The Claude review checks it (a rule in `docs/review-rules.md`), and a tech lead subagent is defined for plans.
- Existing code moves as changes touch it, following [impact.md](impact.md). This change migrates none.

## Affected users and systems

Everyone who plans, writes or reviews code here. The player sees no change.

## Constraints

- No big-bang migration: each change moves its own area.
- Work already in hand (#184, 0031) is not held up.

## Open questions

The three in ADR 0006, each with a recommendation: whether a NuGet package may enter `src/Core`, whether the tech lead is a subagent as well as a review rule, and what a save game holds.
