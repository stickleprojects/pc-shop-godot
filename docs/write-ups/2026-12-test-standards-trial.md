# Should AI agents write tests the way people do? A one-day trial

*PC Shop (Godot), December 2026. The formal record is [ADR 0002](../adr/0002-tests-from-the-spec.md); this is the longer story behind it.*

## Context

PC Shop is a small game about repairing 1990s PCs, built in Godot 4 with C#. It is developed by one person directing a team of AI coding agents (Claude Code): the agents plan, write code and tests, and review each other's pull requests through a fixed pipeline of intent, spec, plan, build and review. The person decides what the game should do and approves each change, but does not usually read the test code.

The game's rules live in a plain C# core with xUnit tests, held to 90% line and 80% branch coverage. During the review of one change in December 2026, the test code looked long and hard to follow. The obvious reaction was the one any team lead would have: write down a house standard for tests, so they read the way a careful person would write them, and have the agents follow it.

## Purpose

Before making that standard part of the workflow, we wanted to know two things:

1. Does a detailed test rulebook make agents find more faults, or cover more of the code?
2. What does it cost, given that agents write and maintain the tests and a person rarely reads them?

## What we tried

On 19 December 2026 we wrote a rulebook for C# code and xUnit tests, gave it to a developer agent, and had a separate agent review each attempt independently. We applied it to three existing classes:

- **`IsaSlot`**, a card slot on the motherboard: six rounds, refining the rules after each.
- **`CoverState`**, the case cover's drag and lock state: the full rulebook, a 14-line short version, then a fix round.
- **`ReportPictureCheck`**, a service in the part test bench: the full rulebook and a fix round.

The rulebook asked for two quite different things:

- **How to derive tests:** start from what the caller of the class needs; give a reason for every branch and test both sides of it; see each test fail before it passes; don't write a test that no plausible fault would make fail.
- **A house style:** one nested test class per method and starting state, a naming pattern, Arrange/Act/Assert labels, one observation per test, a particular assertion library, a 100-column limit, and a review of all of it.

We measured each class's own tests, old suite against new (branch coverage with coverlet), counted important review findings per round, timed every agent run from its transcript, and ran Stryker.NET mutation testing.

## What we found

| Class | Test lines, old to new | Branches covered, old | new | What the old suite missed |
|---|---|---|---|---|
| `IsaSlot` | 115 to 396 | 26 of 30 | 30 of 30 | one method that another suite already covered |
| `CoverState` | 174 to 330 | 26 of 28 | 20 of 20 (dead code removed) | one side of two conditions |
| `ReportPictureCheck` | 179 to 308 | 6 of 8 | 10 of 10 | one side of one condition |

- **No bug a player could meet** turned up in the original code of any of the three classes.
- **The old tests did have weak spots.** In `ReportPictureCheck`, a fault that checked only one picture's bytes would have passed, and the "invalid" result was never tested.
- **Everything useful came from deriving the tests**, not from the style: two dead clauses, a branch nothing reacted to, an event-order promise nobody relied on, and three behaviours nobody had decided (a drag by a value that isn't a number, a zero drag while the cover is locked, a picture linked twice). Those three went back to the product owner as decisions, not test fixes.
- **The trial caused a fault of its own:** an agent removed a clause it took to be dead. The review caught it and a fix round repaired it.
- **The suites grew 1.7 to 3.4 times**, and every later change to those classes pays for that in agent time and tokens.
- **Cost:** about 25 minutes of agent time and 50,000 to 75,000 output tokens per class to write, review, fix and review again; 26 agent runs (147 minutes) and about 7 hours of orchestration in all.
- **Typing was never the cost.** In one 10.6-minute run, writing the test file took about 20 seconds; running tools and builds took 7 minutes.
- **The short prompt did worse:** 7 important review findings against 3 for the full rulebook. Brevity alone did not carry the rules that mattered.
- **Mutation testing could not tell good suites from bad ones.** Stryker killed all 23 `IsaSlot` mutants in every round, including the rounds the review failed.
- **Agents' estimates of their own time were unreliable.** One run reported "about 40 minutes"; its transcript showed 10.6.

**Limits.** There was no control run without a rulebook, so the cost of the style on its own is not separated from the cost of deriving tests. The time it took to write the original suites was never recorded, and Stryker was not run on the old suites.

## Decision

The deciding question turned out to be who reads the tests. A house style is worth paying for when people read and amend test code. Here they don't: agents do, and the person approving the work reads the spec and the pull request instead.

So we kept the original workflow, dropped the house style and the separate style review, and kept only the derivation rules that actually found things. They became rule 10 of the project's review rules:

1. Test scenarios come from the spec and from what the caller needs, and "the spec says" quotes the line.
2. Every assumption ("the spec says X, so it must mean Y", or "the spec is silent, so I did Z") is listed in the pull request for the product owner to confirm or correct. A confirmed assumption goes into the spec.
3. Every branch has a reason, tested on both sides.
4. Bad input fails loudly.
5. A test is seen to fail first, and a test no plausible fault would fail is not written.
6. Mutation testing is optional, not a gate.

This moves the human check to where it pays: the person reads a short list of assumptions, not test code. Writing the test itself is trusted to the agent. The trial's code changes were not merged.

## Recommendations

For anyone running AI agents on a codebase:

- **Decide who reads the tests before deciding how they should look.** Style rules for test code pay off for human readers. For agent-maintained tests they mostly add length, and length costs on every later change.
- **Make agents justify branches, not format tests.** "Give a reason for each branch and test both sides" found dead code and undecided behaviour; layout and naming rules found nothing.
- **Ask agents to list their assumptions.** The most valuable output of the trial was behaviour nobody had decided. Surfacing that as a short list for a person to answer beats burying it in a test.
- **Don't treat a mutation score as proof of quality.** A perfect score on a small class said nothing about which suites were good.
- **Measure agent time from transcripts, not from what the agent says.**
- **Run a control.** Our biggest gap was not having one; next time, the same class with no rulebook goes first.

We'll revisit this if a person starts writing or reviewing test code, if a bug slips past a listed assumption whose test passed, or if a class with many states and operations makes a table of state, action and expected result worth trying.
