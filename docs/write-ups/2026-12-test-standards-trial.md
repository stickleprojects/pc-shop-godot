# Who reads the tests? What a one-day trial taught us about AI agents and test style

*Deriving tests from the spec found real gaps. The house style only made the suites longer. PC Shop (Godot), December 2026. The formal record is [ADR 0002](../adr/0002-tests-from-the-spec.md).*

Our AI agents wrote tests that were long and hard to follow. We did what any team lead would do: we wrote a house standard for tests, so they would read the way a careful person would write them. Before making it part of the workflow, we spent a day measuring what it bought us. The answer was not the one we expected.

**In short**

- **Finding:** deriving tests from what the caller needs, with a reason for every branch, found dead code and undecided behaviour. The house style (layout, naming, assertion library) made the suites 1.7 to 3.4 times longer and found no faults, which it was never meant to.
- **Decision:** keep the derivation rules, drop the house style, and have agents list their assumptions in the pull request for a person to confirm.
- **Lesson:** decide who reads the tests before deciding how they should look. This was one day, three small classes and no control run: a signal, not proof.

## The setting: one person, a team of agents

PC Shop is a small game about repairing 1990s PCs, built in Godot 4 with C#. It is developed by one person directing a team of AI coding agents (Claude Code): the agents plan, write code and tests, and review each other's pull requests through a fixed pipeline of intent, spec, plan, build and review. The person, who owns the project, decides what the game should do and approves each change, but does not usually read the test code. Each change starts from a *spec*: a short written statement of what the change must do, which the tests are meant to check.

The game's rules live in a plain C# core with xUnit tests, held to 90% line and 80% branch coverage. During the review of one change in December 2026, the test code looked long and hard to follow. Hence the idea of a house standard.

## What a house style is for

A house style for tests exists for human readers and for safe change: people read the code, and a shared shape makes it easier to follow and to amend. It is not meant to raise coverage. The question was whether it paid for itself when agents, not people, read and change the tests. We wanted to know two things:

1. Does a detailed test rulebook change what agents find, and what does it add to the tests?
2. What does it cost, given that agents write and maintain the tests and a person rarely reads them?

## The trial

On 19 December 2026 we wrote a rulebook for C# code and xUnit tests, gave it to a developer agent, and had a separate agent review each attempt independently. The tool was Claude Code. In the six `IsaSlot` rounds the records show a Sonnet developer and an Opus reviewer every time; for the other two classes they name a model only once (a Sonnet developer in `CoverState` round 2c), so for those we claim no more than "Claude models". The reviewer was another agent in a fresh context, not a person.

```mermaid
flowchart LR
    R["Rulebook"] --> D["Developer agent<br/>writes the tests"]
    D --> V["Reviewer agent<br/>fresh context"]
    V -->|findings| F["Fix round"]
    F --> V
    D --> M["Measure each round: coverage,<br/>review findings, time, Stryker"]
    V --> M
    F --> M
```

*Figure 1: the trial loop. The rulebook went to a developer agent, a second agent reviewed its work, and fix rounds followed; each round was measured.*

We applied it to three existing classes, 126, 100 and 60 lines of production code (286 in all), all in one day:

- **`IsaSlot`**, a card slot on the motherboard: six rounds, refining the rules after each.
- **`CoverState`**, the case cover's drag and lock state: the full rulebook, a 14-line short version, then a fix round.
- **`ReportPictureCheck`**, a service in the part test bench: the full rulebook and a fix round.

The rulebook asked for two quite different things:

- **How to derive tests:** start from what the caller of the class needs; give a reason for every branch and test both sides of it; see each test fail before it passes; don't write a test that no plausible fault would make fail.
- **A house style:** one nested test class per method and starting state, a naming pattern, Arrange/Act/Assert labels, one observation per test, a particular assertion library, a 100-column limit, and a review of all of it.

We measured each class's own tests, old suite against new (branch coverage with coverlet), counted important review findings per round, timed every agent run from its transcript, and ran Stryker.NET mutation testing.

## What the numbers said

| Class | Test lines, old to new | Branches covered, old | new | What the old suite missed |
|---|---|---|---|---|
| `IsaSlot` | 115 to 396 | 26 of 30 | 30 of 30 | one method that another suite already covered |
| `CoverState` | 174 to 330 | 26 of 28 | 20 of 20 (dead code removed) | one side of two conditions |
| `ReportPictureCheck` | 179 to 308 | 6 of 8 | 10 of 10 | one side of one condition |

`CoverState`'s branch count fell from 28 to 20 because the trial removed dead code, so before and after are different code.

> Everything useful came from deriving the tests, not from the style.

- **No bug a player could meet** turned up in the original code of any of the three classes.
- **The old tests did have weak spots.** In `ReportPictureCheck`, a fault that checked only one picture's bytes would have passed, and the "invalid" result was never tested.
- **The useful findings were:** two dead clauses, a branch nothing reacted to, an event-order promise nobody relied on, and three behaviours nobody had decided (a drag by a value that isn't a number, a zero drag while the cover is locked, a picture linked twice). Those three went back to the project's owner, a person, as decisions, not test fixes.
- **The suites grew 1.7 to 3.4 times**, and every later change to those classes pays for that in agent time and tokens.

## Before and after: what deriving changed

The tests below are from the trial's own records, trimmed with `// ...` and otherwise untouched. The old test is on top, the new one below.

**Weak spot 1: one picture's bytes.** The original `ReportPictureCheck` test hands the check a report with one picture and looks at that picture's bytes (`original-tests.cs.txt`):

```csharp
[Fact]
public void Should_pass_the_spec_and_the_files_bytes_to_the_picture_check()
{
    var probe = new ProbeCheck();
    new ReportPictureCheck(new FakeFiles(_files), probe).Run(
        Report(Front),
        [],
        PictureTestData.Spec
    );

    Assert.Same(_files[Front], probe.Bytes);
    Assert.Same(PictureTestData.Spec, probe.Spec);
}
```

The fixed version (`report-d-tests.cs.txt`, round d) links two pictures, gives each its own bytes and checks each by identity:

```csharp
private static readonly byte[] FrontBytes = [1];
private static readonly byte[] LeftBytes = [2];
// ...
public class WhenLinkedPicturesHaveFiles
{
    private readonly FakeCheck _check = new();
    private readonly PictureSpec _spec = NewSpec();

    public WhenLinkedPicturesHaveFiles()
    {
        Create(check: _check).Run(Report(Front, Left), [], _spec);
    }

    [Fact]
    public void Should_give_the_picture_check_the_files_own_bytes_for_front() =>
        _check
            .Asked.Single(asked => asked.Name == Front)
            .Bytes.Should()
            .BeSameAs(FrontBytes);
    // ... the same for Left, and the spec
}
```

*What deriving changed:* the old test had one picture, so a service that checked only one picture's bytes would still pass. Checking each picture's bytes needs two pictures with different bytes. *What the style changed:* the nested class, the naming and the assertion library. None of that would have caught the fault.

**Weak spot 2: a result that is never invalid.** In the original suite, `IsValid` is asserted only once, as true (`original-tests.cs.txt`):

```csharp
[Fact]
public void Should_be_valid_when_every_expected_picture_is_linked_there_and_passes()
{
    Assert.True(
        _service.Run(Report(Front, Left), [Front, Left], PictureTestData.Spec).IsValid
    );
}
```

The new suite (`report-d-result-tests.cs.txt`) has a test class for the result itself, and shows each way it can be false:

```csharp
public class IsValidTests
{
    [Fact]
    public void Should_be_true_when_nothing_is_wrong() =>
        Create().IsValid.Should().BeTrue();

    [Fact]
    public void Should_be_false_when_a_picture_is_not_linked() =>
        Create(notLinked: [Picture]).IsValid.Should().BeFalse();
    // ... missing, failed the check, linked more than once
}
```

*What deriving changed:* `IsValid` is the one question the consumer asks, so it needs both answers, and each list alone has to turn it false. The old suite never ran a result that was not valid, so a version that ignored one of the lists would not have been caught. *What the style changed:* the one-line form and `Should()`. The old test's three-line `Assert.True(...)` is just as good a test of the true case.

## Before and after: what only the house style changed

Here is the honest part. The same trial produced test code that is arguably nicer to read, and that is exactly why we nearly kept it. These are from `IsaSlot`, `original.cs.txt` against `iteration-6.cs.txt`.

The old test checks that an empty slot refuses both screw operations:

```csharp
[Fact]
public void Screwing_and_unscrewing_an_empty_slot_are_refused()
{
    var slot = new IsaSlot();
    Assert.Equal(Refusal.SlotEmpty, slot.TryScrew());
    Assert.Equal(Refusal.SlotEmpty, slot.TryUnscrew());
}
```

The sixth round says it twice, once inside each method's own nested class:

```csharp
public class TryScrewTests
{
    [Fact]
    public void Should_refuse_as_empty_when_the_slot_is_empty() =>
        Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryScrew());
    // ...
}

public class TryUnscrewTests
{
    [Fact]
    public void Should_refuse_as_empty_when_the_slot_is_empty() =>
        Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryUnscrew());
    // ...
}
```

*What deriving changed:* nothing. The behaviour, the two refusals, is the same on both sides. *What the style changed:* one test became two, with a name that says the outcome and the condition, and when one fails the report names the method. A person scanning the nested classes finds each rule at once. But nobody reads these here, and the whole `IsaSlot` suite went from 115 lines to 396 across all its rules, to be carried through every later change. The style is not bad. It was paid for by a reader we do not have.

## Two examples of deriving at work

### A dead clause, and a wrong guess about another

Rule 3 of the derivation ("a reason for every branch, tested on both sides") made the agent write a reason beside each condition in the original `CoverState` (the case cover; original lines 52 and 55):

```csharp
public bool IsClosed => !IsAside && Position <= 0;      // reason for !IsAside?
public bool IsOff    => IsAside || Position >= Travel;  // reason for >= Travel?
```

For both extra clauses the reviewer found no reachable state that needs them: an aside cover always sits at `Travel`, which is above zero, and nothing leaves a cover at `Travel` without setting it aside (round 2b review). A clause with no reason is dead code, so round 2c removed both.

The round 2c review then caught the trial's own fault. `IsOff`'s clause was not dead: picking an aside cover up with a push of `-1e-20` rounds back to `Travel` (`0.5 + -1e-20 == 0.5`), which left the cover on its rails at the very end, neither aside nor short of it. Round 2d fixed it in `Drag`, by refusing to pick the cover up unless it would land short of the end, and added a test for the tiny push. Only `IsClosed` kept its clause removed. Deriving found the clauses; the review of the derivation caught the wrong conclusion.

### The assumptions list

Rule 2 asks the agent to put every assumption in the pull request. This is how the three undecided behaviours of the trial would read, with what the code did and where (line numbers are in the original classes):

```markdown
## Assumptions
- A drag by NaN or infinity: the code returns `None`, as if nothing moved
  (`CoverState.cs:65`). Spec silent. Proposed: throw.
- A zero drag while a screw is in: the code returns `Locked`, because the
  locked check comes first (`CoverState.cs:60`, before the zero check on
  line 65). Spec silent. Proposed: keep `Locked`.
- A picture linked twice in a report: the code lists it twice as missing
  but checks it once, because `Except` removes duplicates
  (`ReportPictureCheck.cs:52-54`). Spec silent. Proposed: report it.
```

A person made those decisions, not an agent: a NaN drag throws, a zero drag while locked returns `Locked`, and a picture linked twice is reported. The answers then go into the spec, so the next agent does not have to guess.

## What it cost

- **The trial caused a fault of its own:** an agent removed a clause it took to be dead. The review caught it and a fix round repaired it.
- **Cost:** about 25 minutes of agent time and 50,000 to 75,000 output tokens per class to write, review, fix and review again; 26 agent runs (147 minutes) and about 7 hours of orchestration in all.
- **Typing was never the cost.** In one 10.6-minute run, writing the test file took about 20 seconds; running tools and builds took 7 minutes.
- **The short prompt did worse:** 7 important review findings against 3 for the full rulebook. Brevity alone did not carry the rules that mattered.
- **Mutation testing gave a floor, not a judgement.** Stryker (which changes the code and checks that a test fails) killed all 23 mutants of the small `IsaSlot` class in every round, including the rounds the review failed. That shows the assertions catch code changes. It does not show the requirements are covered, so it could not separate good suites from weak ones.
- **Agents' estimates of their own time were unreliable.** One run reported "about 40 minutes"; its transcript showed 10.6.

**Limits.** Three classes in one day is a signal, not proof. The reviewer was another agent, not a person, so "the review caught it" means an agent caught it. There was no control run without a rulebook, so the cost of the style on its own is not separated from the cost of deriving tests. The time it took to write the original suites was never recorded, and Stryker was not run on the old suites.

## What we decided: move the human check

The deciding question turned out to be who reads the tests. A house style is worth paying for when people read and amend test code. Here they don't: agents do, and the person approving the work reads the spec and the pull request instead.

> Decide who reads the tests before deciding how they should look.

So we kept the original workflow, dropped the house style and the separate style review, and kept only the derivation rules that actually found things. This moves the human check to where it pays: the person reads a short list of assumptions, not test code. Writing the test itself is trusted to the agent.

```mermaid
flowchart TB
    subgraph Before["Before: the person reads test code"]
        direction LR
        A1["Agent writes<br/>the tests"] --> A2["Person reads test code<br/>for layout and naming"] --> A3["Style changes<br/>asked for"]
    end
    subgraph After["After: the person reads a list of assumptions"]
        direction LR
        B1["Agent derives tests<br/>from the spec"] --> B2["Agent lists assumptions<br/>in the pull request"] --> B3["Person confirms<br/>or corrects"] --> B4["Answers go<br/>into the spec"]
    end
    Before --> After
```

*Figure 2: where the human check sits. Before, a person would read test code for style. After, the agent derives the tests, lists its assumptions, and the person answers them.*

The derivation rules became rule 10 of the project's review rules:

1. Test scenarios come from the spec and from what the caller needs, and "the spec says" quotes the line.
2. Every assumption ("the spec says X, so it must mean Y", or "the spec is silent, so I did Z") is listed in the pull request for the person who owns the project to confirm or correct. A confirmed assumption goes into the spec.
3. Every branch has a reason, tested on both sides.
4. Bad input fails loudly.
5. A test is seen to fail first, and a test no plausible fault would fail is not written.
6. Mutation testing is optional, not a gate.

The trial's code changes were not merged.

## What we'd tell another team

- **Decide who reads the tests before deciding how they should look.** Style rules for test code pay off for human readers and for safe change. For agent-maintained tests they mostly add length, and length costs on every later change.
- **Make agents justify branches, not format tests.** "Give a reason for each branch and test both sides" found dead code and undecided behaviour; layout and naming rules are not built to find faults, and here they only added length.
- **Ask agents to list their assumptions.** The most valuable output of the trial was behaviour nobody had decided. Surfacing that as a short list for a person to answer beats burying it in a test.
- **Don't treat a mutation score as proof of quality.** It checks that assertions catch code changes, not that the requirements are covered. A perfect score on a small class said nothing about which suites were good.
- **Measure agent time from transcripts, not from what the agent says.**
- **Run a control.** Our biggest gap was not having one; next time, the same class with no rulebook goes first.

We'll revisit this if a person starts writing or reviewing test code, if a bug slips past a listed assumption whose test passed, or if a class with many states and operations makes a table of state, action and expected result worth trying.

## Further reading

The trial's rulebook cites no outside sources. The first group below are ideas it used by name or in substance; the second is context we did not draw on, for readers who want the background.

**Ideas the rulebook used**

- Bill Wake, [3A: Arrange, Act, Assert](https://xp123.com/3a-arrange-act-assert/). The rulebook asked for `// Arrange`, `// Act`, `// Assert` blocks. A common source for the pattern.
- Kent Beck, *Test-Driven Development: By Example* (Addison-Wesley, 2002), book, no link. The "see each test fail before it passes" rule is red, then green. Martin Fowler's short page, [Test Driven Development](https://martinfowler.com/bliki/TestDrivenDevelopment.html), covers the cycle.
- [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/): the mutation tool we ran as the check after the build, not as the way to write tests.
- [AwesomeAssertions](https://awesomeassertions.org/): the assertion library the style rules required, in place of xUnit's `Assert`.
- Google Testing Blog, [Test Behavior, Not Implementation](https://testing.googleblog.com/2013/08/testing-on-toilet-test-behavior-not.html). The rulebook's "tests pin requirements, not the code's internals" and "start from what the caller needs" are in the same spirit; the rulebook itself calls its style behaviour-driven.

**Context, not used by the rulebook**

- Roy Osherove, [Naming standards for unit tests](https://osherove.com/blog/2005/4/3/naming-standards-for-unit-tests.html). Our `Should_<outcome>_when_<condition>` pattern is a relative of the names he describes; the rulebook does not cite him.
- Martin Fowler, [Given When Then](https://martinfowler.com/bliki/GivenWhenThen.html). The same three-part shape as Arrange, Act, Assert, from the behaviour-driven side.
- Kent Beck, [Test Desiderata](https://testdesiderata.com/). A list of the properties a test can have and the trade-offs among them: useful for asking what a test is for before asking how it looks.
- Gerard Meszaros, *xUnit Test Patterns: Refactoring Test Code* (Addison-Wesley, 2007); the companion site is [xunitpatterns.com](http://xunitpatterns.com/). The catalogue of test smells and fakes.
- Vladimir Khorikov, [*Unit Testing Principles, Practices, and Patterns*](https://www.manning.com/books/unit-testing) (Manning, 2020). Argues for testing observable behaviour rather than implementation: the same question we ended up asking.
- Gojko Adzic, [*Specification by Example*](https://gojko.net/books/specification-by-example/) (Manning, 2011). Tests and examples that grow from a shared written specification, the direction our decision moves in.

*The formal record of the decision is [ADR 0002](../adr/0002-tests-from-the-spec.md).*
