# ADR 0002: tests come from the spec; no house test style

## Status

accepted (Kieron Wray, 2026-12-20)

## Context

- In the review of change 0028 (19 Dec 2026), Kieron asked for tests written as a person would want to read and amend them, and for rules that an agent would follow to write them.
- The project's workflow is the claude-sdlc pipeline with `docs/review-rules.md`. Tests are written and amended by agents; Kieron does not usually read them.

## What we tried

A trial on 19 Dec 2026: a rulebook for code and xUnit tests, a developer agent that followed it, and an independent review of each attempt. Three classes: `IsaSlot` (six rounds), `CoverState` (the full rulebook, a 14-line prompt, then a fix round) and `ReportPictureCheck` (a service in the part bench).

The rulebook asked for two different things:

- **deriving tests:** start from what the caller needs, state a reason for each branch and test both sides, fail first, no test without a plausible fault;
- **a house style:** one nested class per method and starting state, a naming pattern, Arrange/Act/Assert, one observation per test, AwesomeAssertions, 100 columns, a review of all of it.

## What we found

Each class's own tests, old suite on the old code against new suite on the new code (coverlet):

| Class | Test lines | Branches covered before | after | Missed before |
|---|---|---|---|---|
| `IsaSlot` | 115 to 396 | 26 of 30 | 30 of 30 | `Answer()`, which `CardFaultTests` already covers |
| `CoverState` | 174 to 330 | 26 of 28 | 20 of 20 (dead code removed) | one side of two conditions |
| `ReportPictureCheck` | 179 to 308 | 6 of 8 | 10 of 10 | one side of one condition |

- **No bug a player could meet** was found in the original code of any of the three.
- **The old `ReportPictureCheck` tests did have weak spots:** a fault that checked only one picture's bytes would have passed, as would a rebuilt failure result, and `IsValid` was never tested as false.
- **What was found came from deriving the tests:** two dead clauses, a branch nothing reacted to, an event-order promise nothing relied on, and behaviour nobody had decided (a drag that is not a number, a zero drag while locked, a picture linked twice).
- **The trial caused one fault of its own:** removing a clause taken to be dead; review caught it and a fix round repaired it.
- **Cost:** about 25 minutes of agent time and 50,000 to 75,000 output tokens a class to write, review, fix and review again; 26 agent runs (147 minutes) and about 7 hours of session in all. The longer suites (1.7 to 3.4 times) cost tokens on every later change.
- **Typing was not the cost:** in one 10.6-minute run, writing the test file took about 0.3 minutes and tool runs took 7.2.
- **Mutation testing did not tell good suites from bad:** Stryker killed all 23 `IsaSlot` mutants in every round, including rounds the review failed.

Limits: there was no control run without a rulebook, so the cost of the style alone is not measured; the original suites' writing time was never recorded; Stryker was not run on the old suites.

## Decision

This decides how tests are written and checked. Keep the original workflow (A). Do not adopt the house test style or the rulebook's test rules. Add these amendments, written as rule 10 of `docs/review-rules.md`:

1. Scenarios come from the spec and the caller's needs, and a "the spec says" quotes the line. Kieron does not check these.
2. Every assumption ("therefore it means", or the spec is silent) is listed in the PR body under `## Assumptions` for Kieron to confirm or correct; a confirmed one goes into the spec.
3. A reason for each branch, tested on both sides.
4. Bad input fails loudly.
5. A test is seen to fail first, and a test no plausible fault would fail is not written.
6. Mutation testing is optional.

The agent writing the tests is trusted with their form: "write a test for abc leads to d" needs no checking by Kieron.

**Not decided here:** the style of the production code (kinds of type, what a service may hold, checks at the boundaries) is still open and still to be fixed. The rulebook's code rules are neither adopted nor rejected.

## Alternatives considered

- **Adopt the full rulebook's test rules:** rejected; the cost above for almost no added coverage, in tests nobody reads.
- **The short prompt:** rejected; its attempt had 7 important review findings against 3 for the full rulebook.
- **A table of state, action and expected result for each class:** not tried. It could suit a state machine such as `IsaSlot`.
- **Gherkin (Reqnroll) or another generator:** not tried. Scenarios in a strict format cost about as much to write as the tests, and step code would need keeping up.
- **Tests generated from the code:** rejected; they fix current behaviour in place and cannot find a missing requirement.

## Consequences

- Test code is shorter to write and to change, and there is no separate review of its style.
- Kieron reads a short list of assumptions instead of test code.
- The assumptions list depends on the author noticing an assumption, so the reviewer also looks for tested behaviour that no spec line supports.
- The trial's code changes (to `CoverState`, `IsaSlot` and `ReportPictureCheck`) are not merged. They, the rulebook and the run records are on local branches `trial/*`, which are not pushed.

## Revisit when

- A plan has a person, not an agent, write, amend or review test code.
- A `bug.md` names behaviour that a merged spec line or a listed assumption covered, and whose test passed.
- A plan adds a class with three or more states and three or more operations on them: consider the table of state, action and expected result.
- A plan adds a mutation-testing gate, or raises the coverage floors.
- A claude-sdlc release that this repo syncs changes how the review treats tests or assumptions.
