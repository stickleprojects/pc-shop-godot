# Who reads the tests? What a one-day trial taught us about AI agents and test style

*Applying derivation rules to the tests found real gaps. Restructuring them to a house style only made the suites longer. PC Shop (Godot), December 2026. The formal record is [ADR 0002](../adr/0002-tests-from-the-spec.md).*

The tests our AI agents wrote were hard for us to read, and so hard to judge. We had a feeling that there were gaps in them, but the structure was so unclear that we could not tell whether the gaps were real. So we wrote a house style for tests, meant to make them readable enough to judge. Before making it part of the workflow, we spent a day measuring what it bought us. The answer was not the one we expected. The real gaps came from a different half of the rulebook, and the way a person now sees gaps without reading test code is a short list of assumptions the agent writes down (it is near the end of this article).

**In short**

- **Finding:** the derivation rules (start from what the caller needs, give a reason for every branch) found dead code, weak tests and undecided behaviour. The house style (layout, naming, assertion library), applied by restructuring the tests, made them easier to scan and the suites 1.7 to 3.4 times longer. It found no faults, which it was never meant to.
- **Decision:** keep the derivation rules, drop the house style, and have agents list their assumptions in the pull request for a person to confirm.
- **Lesson:** decide who reads the tests before deciding how they should look. This was one day, three small classes and no control run: a signal, not proof.

## The setting: one person, a team of agents

PC Shop is a small game about repairing 1990s PCs, built in Godot 4 with C#. It is developed by one person directing a team of AI coding agents (Claude Code): the agents plan, write code and tests, and review each other's pull requests through a fixed pipeline of intent, spec, plan, build and review. The person, who owns the project, decides what the game should do and approves each change, but does not usually read the test code. Each change starts from a *spec*: a short written statement of what the change must do, which the tests are meant to check.

The game's rules live in a plain C# core with xUnit tests, held to 90% line and 80% branch coverage. During the review of one change in December 2026, the test code looked long and hard to follow, and we could not tell where it was thin. Hence the idea of a house standard.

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

> **Source.** The repository is public. The originals, as they were before the trial, are at commit `a2ce60b`:
>
> - `IsaSlot`: [`src/Core/IsaSlot.cs`](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/src/Core/IsaSlot.cs) and its [original tests](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/tests/Core/IsaSlotTests.cs)
> - `CoverState`: [`src/Core/CoverState.cs`](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/src/Core/CoverState.cs) and its [original tests](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/tests/Core/CoverStateTests.cs)
> - `ReportPictureCheck`: not in the public history, so its original code and tests are embedded in collapsed sections below.
>
> The new tests and code come from the trial's own records, which are not published. The files this article quotes are embedded in collapsed sections, each marked as the trial's version.

The rulebook asked for two quite different things. Two terms for them are used in the rest of this article:

- **The derivation rules** (applying them is "deriving" the tests): start from what the caller of the class needs; give a reason for every branch and test both sides of it; see each test fail before it passes; don't write a test that no plausible fault would make fail.
- **The house style** (applying it to existing tests is "restructuring" them): the layout, naming and assertion rules. One nested test class per method and starting state, a naming pattern, Arrange/Act/Assert labels, one observation per test, a particular assertion library, a 100-column limit, and a review of all of it.

We measured each class's own tests, the old suite against the new one (branch coverage with coverlet), counted important review findings per round, timed every agent run from its transcript, and ran Stryker.NET mutation testing.

## What the numbers said

| Class | Test lines, old to new | Test cases, old to new | Branches covered, old | new | What the old suite missed |
|---|---|---|---|---|---|
| `IsaSlot` | 115 to 396 | 10 to 41 | 26 of 30 | 30 of 30 | one method that another suite already covered |
| `CoverState` | 174 to 330 | 19 to 38 | 26 of 28 | 20 of 20 (dead code removed) | one side of two conditions |
| `ReportPictureCheck` | 179 to 308 | 12 to 23 | 6 of 8 | 10 of 10 | one side of one condition |

A test case is a `[Fact]`, or one `[InlineData]` or `MemberData` row of a `[Theory]`. `CoverState`'s branch count fell from 28 to 20 because the trial removed dead code, so before and after are different code.

Much of the growth in test cases is the restructuring, not new coverage. The house style asks for one observation per test, so an old test with several assertions became several tests, each in a nested class named for its method and starting state. Coverage stayed close: the branch gains in the table are the weak spots that the derivation rules found.

> Everything useful came from the derivation rules, not from the house style.

- **No bug a player could meet** turned up in the original code of any of the three classes.
- **The old tests did have weak spots.** In `ReportPictureCheck`, a fault that checked only one picture's bytes would have passed, and the "invalid" result was never tested.
- **The useful findings were:** two dead clauses, a branch nothing reacted to, an event-order promise nobody relied on, and three behaviours nobody had decided (a drag by a value that isn't a number, a zero drag while the cover is locked, a picture linked twice). Those three went back to the project's owner, a person, as decisions, not test fixes.
- **The suites grew 1.7 to 3.4 times**, and every later change to those classes pays for that in agent time and tokens.

## Before and after: what the derivation rules changed

The tests below are from the trial's own records, trimmed with `// ...` and otherwise untouched. The old test is on top, the new one below.

**What `ReportPictureCheck` does.** In the part test bench, a part gets a *report*: a markdown page that links pictures of it, such as the front and left views. `ReportPictureCheck.Run` takes that markdown, the list of pictures the report is expected to link, and a spec saying what each picture has to be. It finds the picture links and reports three things: expected pictures the report does not link, linked pictures with no file, and linked pictures that fail the separate picture check. `IsValid` on the result is true only when all three lists are empty. The class coordinates; it holds no rule about a picture itself.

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
    [Fact]
    public void Should_give_the_picture_check_the_files_own_bytes_for_left() =>
        _check
            .Asked.Single(asked => asked.Name == Left)
            .Bytes.Should()
            .BeSameAs(LeftBytes);
    // ... and the same for the spec
}
```

The constructor sets up both pictures, and there is one test per picture. The first test name mentions only `front` because it is the Front half of a pair; the second is its Left twin. On its own the name reads oddly, and we left it as the agent wrote it.

*What the derivation rules changed:* the old test had one picture, so a service that checked only one picture's bytes would still pass. Checking each picture's bytes needs two pictures with different bytes. *What the house style changed:* the nested class, the naming and the assertion library. None of that would have caught the fault.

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

*What the derivation rules changed:* `IsValid` is the one question the consumer asks, so it needs both answers, and each list alone has to turn it false. The old suite never ran a result that was not valid, so a version that ignored one of the lists would not have been caught. *What the house style changed:* the one-line form and `Should()`. The old test's three-line `Assert.True(...)` is just as good a test of the true case.

<details>
<summary>Original code of ReportPictureCheck, before the trial (the trial's record `ReportPictureCheck.cs.txt`) (60 lines)</summary>

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Tools;

/// <summary>
/// What is wrong with a report's pictures: pictures it should link and does not, links to files
/// that are not there, and pictures the check fails. All three empty means the report is sound.
/// </summary>
/// <param name="NotLinked">The expected pictures the report does not link.</param>
/// <param name="Missing">The linked pictures with no file.</param>
/// <param name="Failed">The linked pictures the picture check found a problem with.</param>
public sealed record ReportPictureResult(
    IReadOnlyList<string> NotLinked,
    IReadOnlyList<string> Missing,
    IReadOnlyList<PictureCheckResult> Failed
)
{
    /// <summary>True when nothing is wrong.</summary>
    public bool IsValid => NotLinked.Count == 0 && Missing.Count == 0 && Failed.Count == 0;
}

/// <summary>
/// Checks the pictures of one report: that it links the pictures it should, that each linked file
/// is there and that each passes the picture check. It coordinates; it holds no rule about a
/// picture.
/// </summary>
/// <param name="files">Where the report's pictures are.</param>
/// <param name="check">Says whether a picture is as the spec asks.</param>
public sealed class ReportPictureCheck(IPictureFiles files, IPictureCheck check)
{
    private readonly IPictureFiles _files = files ?? throw new ArgumentNullException(nameof(files));
    private readonly IPictureCheck _check = check ?? throw new ArgumentNullException(nameof(check));

    /// <summary>What is wrong with the pictures of <paramref name="report"/>.</summary>
    /// <param name="report">The report's markdown.</param>
    /// <param name="expected">The pictures the report has to link, as it writes the links.</param>
    /// <param name="spec">What each picture has to be.</param>
    public ReportPictureResult Run(
        string report,
        IReadOnlyCollection<string> expected,
        PictureSpec spec
    )
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(spec);

        var linked = ReportPictureLinks.In(report);
        var notLinked = expected.Where(link => !linked.Contains(link)).ToList();
        var missing = linked.Where(link => !_files.Exists(link)).ToList();
        var failed = linked
            .Except(missing)
            .Select(link => _check.Check(link, _files.Read(link), spec))
            .Where(result => !result.IsValid)
            .ToList();
        return new ReportPictureResult(notLinked, missing, failed);
    }
}
```

</details>

<details>
<summary>Original tests of ReportPictureCheck, before the trial (the trial's record `original-tests.cs.txt`) (179 lines)</summary>

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Tools;
using Xunit;

namespace PcShop.Core.Tests;

public class ReportPictureCheckTests
{
    private const string Front = "alone_front.png";
    private const string Left = "alone_left.png";

    private static string Report(params string[] links) =>
        string.Join("\n", Array.ConvertAll(links, link => $"![x]({link})"));

    private sealed class FakeFiles(Dictionary<string, byte[]> files) : IPictureFiles
    {
        public bool Exists(string link) => files.ContainsKey(link);

        public byte[] Read(string link) => files[link];
    }

    // Answers a problem for the names it is told are bad, and records every name it was asked
    // about.
    private sealed class RecordingCheck(params string[] bad) : IPictureCheck
    {
        public List<string> Asked { get; } = [];

        public PictureCheckResult Check(string name, byte[] bytes, PictureSpec spec)
        {
            Asked.Add(name);
            return new PictureCheckResult(
                name,
                Array.IndexOf(bad, name) >= 0 ? [PictureProblem.WrongSize] : []
            );
        }
    }

    public class ConstructorTests
    {
        [Fact]
        public void Should_throw_when_the_files_are_null()
        {
            Assert.Throws<ArgumentNullException>("files", () =>
                new ReportPictureCheck(null!, new RecordingCheck())
            );
        }

        [Fact]
        public void Should_throw_when_the_picture_check_is_null()
        {
            Assert.Throws<ArgumentNullException>("check", () =>
                new ReportPictureCheck(new FakeFiles([]), null!)
            );
        }
    }

    public class RunTests
    {
        private readonly RecordingCheck _check = new();
        private readonly Dictionary<string, byte[]> _files = new()
        {
            [Front] = PictureTestData.Good(),
            [Left] = PictureTestData.Good(),
        };
        private readonly ReportPictureCheck _service;

        public RunTests()
        {
            _service = new ReportPictureCheck(new FakeFiles(_files), _check);
        }

        [Fact]
        public void Should_throw_when_the_report_is_null()
        {
            Assert.Throws<ArgumentNullException>("report", () =>
                _service.Run(null!, [], PictureTestData.Spec)
            );
        }

        [Fact]
        public void Should_throw_when_the_expected_pictures_are_null()
        {
            Assert.Throws<ArgumentNullException>("expected", () =>
                _service.Run(Report(Front), null!, PictureTestData.Spec)
            );
        }

        [Fact]
        public void Should_throw_when_the_spec_is_null()
        {
            Assert.Throws<ArgumentNullException>("spec", () =>
                _service.Run(Report(Front), [], null!)
            );
        }

        [Fact]
        public void Should_ask_the_picture_check_about_every_linked_picture()
        {
            _service.Run(Report(Front, Left), [], PictureTestData.Spec);

            Assert.Equal([Front, Left], _check.Asked);
        }

        [Fact]
        public void Should_be_valid_when_every_expected_picture_is_linked_there_and_passes()
        {
            Assert.True(
                _service.Run(Report(Front, Left), [Front, Left], PictureTestData.Spec).IsValid
            );
        }

        [Fact]
        public void Should_list_an_expected_picture_the_report_does_not_link()
        {
            var result = _service.Run(Report(Front), [Front, Left], PictureTestData.Spec);

            Assert.Equal([Left], result.NotLinked);
        }

        [Fact]
        public void Should_list_a_linked_picture_that_has_no_file()
        {
            var result = _service.Run(Report(Front, "gone.png"), [], PictureTestData.Spec);

            Assert.Equal(["gone.png"], result.Missing);
        }

        [Fact]
        public void Should_not_ask_the_picture_check_about_a_picture_that_has_no_file()
        {
            _service.Run(Report("gone.png"), [], PictureTestData.Spec);

            Assert.Empty(_check.Asked);
        }

        [Fact]
        public void Should_list_a_picture_the_picture_check_fails()
        {
            // Arrange
            var service = new ReportPictureCheck(new FakeFiles(_files), new RecordingCheck(Left));

            // Act
            var result = service.Run(Report(Front, Left), [], PictureTestData.Spec);

            // Assert
            Assert.Equal([Left], result.Failed.Select(failed => failed.Name));
        }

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

        private sealed class ProbeCheck : IPictureCheck
        {
            public byte[]? Bytes { get; private set; }

            public PictureSpec? Spec { get; private set; }

            public PictureCheckResult Check(string name, byte[] bytes, PictureSpec spec)
            {
                Bytes = bytes;
                Spec = spec;
                return new PictureCheckResult(name, []);
            }
        }
    }
}
```

</details>

<details>
<summary>Trial version: ReportPictureCheck after round d (`report-d-ReportPictureCheck.cs.txt`) (73 lines)</summary>

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Tools;

/// <summary>
/// What is wrong with a report's pictures: pictures it should link and does not, links to files
/// that are not there, pictures the check fails and pictures it links more than once. All four
/// empty means the report is sound.
/// </summary>
/// <param name="NotLinked">The expected pictures the report does not link.</param>
/// <param name="Missing">The linked pictures with no file.</param>
/// <param name="Failed">The linked pictures the picture check found a problem with.</param>
/// <param name="Duplicated">The pictures the report links more than once, each listed once.</param>
public sealed record ReportPictureResult(
    IReadOnlyList<string> NotLinked,
    IReadOnlyList<string> Missing,
    IReadOnlyList<PictureCheckResult> Failed,
    IReadOnlyList<string> Duplicated
)
{
    /// <summary>True when nothing is wrong.</summary>
    public bool IsValid => NotLinked.Count == 0 && Missing.Count == 0
        && Failed.Count == 0
        && Duplicated.Count == 0;
}

/// <summary>
/// Checks the pictures of one report: that it links the pictures it should, that each linked file
/// is there and that each passes the picture check. It coordinates; it holds no rule about a
/// picture.
/// </summary>
/// <param name="files">Where the report's pictures are.</param>
/// <param name="check">Says whether a picture is as the spec asks.</param>
public sealed class ReportPictureCheck(IPictureFiles files, IPictureCheck check)
{
    private readonly IPictureFiles _files = files ?? throw new ArgumentNullException(nameof(files));
    private readonly IPictureCheck _check = check ?? throw new ArgumentNullException(nameof(check));

    /// <summary>What is wrong with the pictures of <paramref name="report"/>.</summary>
    /// <param name="report">The report's markdown.</param>
    /// <param name="expected">The pictures the report has to link, as it writes the links.</param>
    /// <param name="spec">What each picture has to be.</param>
    public ReportPictureResult Run(
        string report,
        IReadOnlyCollection<string> expected,
        PictureSpec spec
    )
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(spec);

        var linked = ReportPictureLinks.In(report);
        var duplicated = linked
            .GroupBy(link => link)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        // A picture is looked up and checked once, however often the report links it.
        var pictures = linked.Distinct().ToList();
        var notLinked = expected.Where(link => !pictures.Contains(link)).ToList();
        var missing = pictures.Where(link => !_files.Exists(link)).ToList();
        var failed = pictures
            .Except(missing)
            .Select(link => _check.Check(link, _files.Read(link), spec))
            .Where(result => !result.IsValid)
            .ToList();
        return new ReportPictureResult(notLinked, missing, failed, duplicated);
    }
}
```

</details>

<details>
<summary>Trial version: the result's tests after round d (`report-d-result-tests.cs.txt`) (41 lines)</summary>

```csharp
using AwesomeAssertions;
using PcShop.Tools;
using Xunit;

namespace PcShop.Core.Tests;

public class ReportPictureResultTests
{
    private const string Picture = "alone_front.png";

    private static ReportPictureResult Create(
        string[]? notLinked = null,
        string[]? missing = null,
        PictureCheckResult[]? failed = null,
        string[]? duplicated = null
    ) => new(notLinked ?? [], missing ?? [], failed ?? [], duplicated ?? []);

    public class IsValidTests
    {
        [Fact]
        public void Should_be_true_when_nothing_is_wrong() =>
            Create().IsValid.Should().BeTrue();

        [Fact]
        public void Should_be_false_when_a_picture_is_not_linked() =>
            Create(notLinked: [Picture]).IsValid.Should().BeFalse();

        [Fact]
        public void Should_be_false_when_a_picture_is_missing() =>
            Create(missing: [Picture]).IsValid.Should().BeFalse();

        [Fact]
        public void Should_be_false_when_a_picture_failed_the_check() =>
            Create(failed: [new PictureCheckResult(Picture, [PictureProblem.WrongSize])])
                .IsValid.Should().BeFalse();

        [Fact]
        public void Should_be_false_when_a_picture_is_linked_more_than_once() =>
            Create(duplicated: [Picture]).IsValid.Should().BeFalse();
    }
}
```

</details>

The full `report-d-tests.cs.txt` is not embedded, because a code comment in it names a person. The excerpt above is from it unchanged.

## Before and after: what only the house style changed

Here is the honest part. The same trial produced test code that is arguably nicer to read, and that is exactly why we nearly kept it. These are from `IsaSlot`: `original.cs.txt` against `iteration-6.cs.txt` in the trial's records. The original tests are also at [`tests/Core/IsaSlotTests.cs`](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/tests/Core/IsaSlotTests.cs) in the public repository.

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

*What the derivation rules changed:* no new case. The behaviour, the two refusals, is the same on both sides, so the code changed but the behaviour covered did not. *What the house style changed:* restructuring split one test with two assertions into two tests in nested classes, with a name that says the outcome and the condition, and when one fails the report names the method. A person scanning the nested classes finds each rule at once. But nobody reads these here, and the whole `IsaSlot` suite went from 115 lines to 396 across all its rules, to be carried through every later change. The style is not bad. It was paid for by a reader we do not have.

<details>
<summary>Trial version: IsaSlot tests after round 6 (`iteration-6.cs.txt`) (396 lines)</summary>

```csharp
using System;
using Xunit;

namespace PcShop.Core.Tests;

public class IsaSlotTests
{
    /// <summary>A card made for one test, so a slot that kept some other card fails.</summary>
    private static Card MadeCard() => new(CardKind.Vga, []);

    /// <summary>
    /// A slot in the given state, made through the test seam; an empty one holds no card.
    /// </summary>
    private static IsaSlot SlotIn(SlotState state, Card? card = null) =>
        IsaSlot.Test_WithState(state == SlotState.Empty ? null : card ?? MadeCard(), state);

    /// <summary>
    /// What a subscriber saw of the slot when <see cref="IsaSlot.Changed"/> fired.
    /// </summary>
    /// <remarks>
    /// The readers are CardView.Refresh and HandBackFacts, through Machine.Changed: they read the
    /// state and the card. The snapshot starts as null, so "never raised" fails too.
    /// </remarks>
    private sealed record Seen(SlotState State, Card? Card);

    private sealed class ChangedWatch
    {
        public Seen? Seen { get; private set; }

        public ChangedWatch(IsaSlot slot) =>
            slot.Changed += () => Seen = new Seen(slot.State, slot.Card);
    }

    private static void AssertSeen(ChangedWatch watch, SlotState state, Card? card)
    {
        var seen = Assert.IsType<Seen>(watch.Seen);
        Assert.Equal(state, seen.State);
        Assert.Same(card, seen.Card);
    }

    /// <summary>
    /// Whether <see cref="IsaSlot.CardChanged"/> fired. Machine resets its boot facts on it.
    /// </summary>
    private sealed class CardChangedWatch
    {
        public bool Raised { get; private set; }

        public CardChangedWatch(IsaSlot slot) => slot.CardChanged += () => Raised = true;
    }

    public class NewSlotTests
    {
        [Fact]
        public void Should_be_empty_when_new() =>
            Assert.Equal(SlotState.Empty, new IsaSlot().State);
    }

    public class WithFittedTests
    {
        [Fact]
        public void Should_throw_when_the_card_is_null() =>
            Assert.Throws<ArgumentNullException>(
                ParamName.OfMethod<Card>(typeof(IsaSlot), nameof(IsaSlot.WithFitted)),
                () => IsaSlot.WithFitted(null!)
            );

        [Fact]
        public void Should_hold_the_given_card()
        {
            // Arrange
            var card = MadeCard();

            // Act
            var slot = IsaSlot.WithFitted(card);

            // Assert
            Assert.Same(card, slot.Card);
        }

        [Fact]
        public void Should_be_fitted() =>
            Assert.Equal(SlotState.Fitted, IsaSlot.WithFitted(MadeCard()).State);
    }

    public class ScrewInTests
    {
        [Theory]
        [InlineData(SlotState.Empty, false)]
        [InlineData(SlotState.Seated, false)]
        [InlineData(SlotState.Fitted, true)]
        public void Should_be_in_only_when_the_card_is_fitted(SlotState state, bool expected) =>
            Assert.Equal(expected, SlotIn(state).ScrewIn);
    }

    public class AnswerTests
    {
        public static TheoryData<SlotState, Card> CardsInTheSlot => new()
        {
            { SlotState.Seated, Card.WorkingVga },
            { SlotState.Seated, Card.DeadVga },
            { SlotState.Fitted, Card.WorkingVga },
            { SlotState.Fitted, Card.DeadVga },
        };

        // The two cards answer opposite in both parts, so a constant or a half answer fails.
        [Theory]
        [MemberData(nameof(CardsInTheSlot))]
        public void Should_answer_as_the_card_when_the_card_is_in_the_slot(
            SlotState state,
            Card card
        )
        {
            // Arrange
            var slot = SlotIn(state, card);

            // Act and Assert
            Assert.Equal(card.Answer(), slot.Answer());
        }

        [Fact]
        public void Should_give_the_dead_answer_when_the_slot_is_empty() =>
            Assert.Equal(StageAnswer.Dead, new IsaSlot().Answer());
    }

    public class TrySeatTests
    {
        [Fact]
        public void Should_throw_when_the_card_is_null() =>
            Assert.Throws<ArgumentNullException>(
                ParamName.OfMethod<Card>(typeof(IsaSlot), nameof(IsaSlot.TrySeat)),
                () => new IsaSlot().TrySeat(null!)
            );

        [Fact]
        public void Should_accept_when_the_slot_is_empty() =>
            Assert.Null(new IsaSlot().TrySeat(MadeCard()));

        [Fact]
        public void Should_announce_the_seated_card_when_a_card_is_seated_in_an_empty_slot()
        {
            // Arrange
            var slot = new IsaSlot();
            var card = MadeCard();
            var watch = new ChangedWatch(slot);

            // Act
            slot.TrySeat(card);

            // Assert
            AssertSeen(watch, SlotState.Seated, card);
        }

        [Fact]
        public void Should_announce_a_card_change_when_a_card_is_seated_in_an_empty_slot()
        {
            // Arrange
            var slot = new IsaSlot();
            var watch = new CardChangedWatch(slot);

            // Act
            slot.TrySeat(MadeCard());

            // Assert
            Assert.True(watch.Raised);
        }

        [Theory]
        [InlineData(SlotState.Seated)]
        [InlineData(SlotState.Fitted)]
        public void Should_refuse_as_taken_when_the_slot_holds_a_card(SlotState state) =>
            Assert.Equal(Refusal.SlotTaken, SlotIn(state).TrySeat(MadeCard()));

        // The refusal exists so the card already in the slot is not lost.
        [Theory]
        [InlineData(SlotState.Seated)]
        [InlineData(SlotState.Fitted)]
        public void Should_keep_the_held_card_when_the_slot_holds_a_card(SlotState state)
        {
            // Arrange
            var held = MadeCard();
            var slot = SlotIn(state, held);

            // Act
            slot.TrySeat(MadeCard());

            // Assert
            Assert.Same(held, slot.Card);
        }
    }

    public class TryScrewTests
    {
        [Fact]
        public void Should_refuse_as_empty_when_the_slot_is_empty() =>
            Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryScrew());

        [Fact]
        public void Should_accept_when_the_card_is_seated() =>
            Assert.Null(SlotIn(SlotState.Seated).TryScrew());

        [Fact]
        public void Should_announce_the_fitted_card_when_a_seated_card_is_screwed()
        {
            // Arrange
            var card = MadeCard();
            var slot = SlotIn(SlotState.Seated, card);
            var watch = new ChangedWatch(slot);

            // Act
            slot.TryScrew();

            // Assert
            AssertSeen(watch, SlotState.Fitted, card);
        }

        // A screw is not a card change: a fault here would reset the machine's boot facts.
        [Fact]
        public void Should_not_announce_a_card_change_when_a_seated_card_is_screwed()
        {
            // Arrange
            var slot = SlotIn(SlotState.Seated);
            var watch = new CardChangedWatch(slot);

            // Act
            slot.TryScrew();

            // Assert
            Assert.False(watch.Raised);
        }

        [Fact]
        public void Should_accept_when_the_screw_is_already_in() =>
            Assert.Null(SlotIn(SlotState.Fitted).TryScrew());

        // A second screw must not toggle the screw out.
        [Fact]
        public void Should_stay_fitted_when_the_screw_is_already_in()
        {
            // Arrange
            var slot = SlotIn(SlotState.Fitted);

            // Act
            slot.TryScrew();

            // Assert
            Assert.Equal(SlotState.Fitted, slot.State);
        }
    }

    public class TryUnscrewTests
    {
        [Fact]
        public void Should_refuse_as_empty_when_the_slot_is_empty() =>
            Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryUnscrew());

        [Fact]
        public void Should_accept_when_the_card_is_fitted() =>
            Assert.Null(SlotIn(SlotState.Fitted).TryUnscrew());

        [Fact]
        public void Should_announce_the_seated_card_when_a_fitted_card_is_unscrewed()
        {
            // Arrange
            var card = MadeCard();
            var slot = SlotIn(SlotState.Fitted, card);
            var watch = new ChangedWatch(slot);

            // Act
            slot.TryUnscrew();

            // Assert
            AssertSeen(watch, SlotState.Seated, card);
        }

        // A screw is not a card change: a fault here would reset the machine's boot facts.
        [Fact]
        public void Should_not_announce_a_card_change_when_a_fitted_card_is_unscrewed()
        {
            // Arrange
            var slot = SlotIn(SlotState.Fitted);
            var watch = new CardChangedWatch(slot);

            // Act
            slot.TryUnscrew();

            // Assert
            Assert.False(watch.Raised);
        }

        [Fact]
        public void Should_accept_when_the_screw_is_already_out() =>
            Assert.Null(SlotIn(SlotState.Seated).TryUnscrew());

        // A second unscrew must not toggle the screw back in.
        [Fact]
        public void Should_stay_seated_when_the_screw_is_already_out()
        {
            // Arrange
            var slot = SlotIn(SlotState.Seated);

            // Act
            slot.TryUnscrew();

            // Assert
            Assert.Equal(SlotState.Seated, slot.State);
        }
    }

    public class TryRemoveTests
    {
        [Fact]
        public void Should_accept_when_the_card_is_seated() =>
            Assert.Null(SlotIn(SlotState.Seated).TryRemove(out _));

        [Fact]
        public void Should_hand_out_the_card_when_a_seated_card_is_removed()
        {
            // Arrange
            var card = MadeCard();
            var slot = SlotIn(SlotState.Seated, card);

            // Act
            slot.TryRemove(out var removed);

            // Assert
            Assert.Same(card, removed);
        }

        [Fact]
        public void Should_announce_an_empty_slot_when_a_seated_card_is_removed()
        {
            // Arrange
            var slot = SlotIn(SlotState.Seated);
            var watch = new ChangedWatch(slot);

            // Act
            slot.TryRemove(out _);

            // Assert
            AssertSeen(watch, SlotState.Empty, null);
        }

        [Fact]
        public void Should_announce_a_card_change_when_a_seated_card_is_removed()
        {
            // Arrange
            var slot = SlotIn(SlotState.Seated);
            var watch = new CardChangedWatch(slot);

            // Act
            slot.TryRemove(out _);

            // Assert
            Assert.True(watch.Raised);
        }

        [Fact]
        public void Should_refuse_as_empty_when_the_slot_is_empty() =>
            Assert.Equal(Refusal.SlotEmpty, new IsaSlot().TryRemove(out _));

        [Fact]
        public void Should_refuse_with_the_screw_in_when_the_card_is_fitted() =>
            Assert.Equal(Refusal.BracketScrewIn, SlotIn(SlotState.Fitted).TryRemove(out _));

        // The refusal exists so a screwed-in card stays in the slot.
        [Fact]
        public void Should_keep_the_card_when_a_fitted_card_is_removed()
        {
            // Arrange
            var card = MadeCard();
            var slot = SlotIn(SlotState.Fitted, card);

            // Act
            slot.TryRemove(out _);

            // Assert
            Assert.Same(card, slot.Card);
        }

        // Otherwise the card would be both in the slot and in the hand.
        [Theory]
        [InlineData(SlotState.Empty)]
        [InlineData(SlotState.Fitted)]
        public void Should_hand_out_no_card_when_the_removal_is_refused(SlotState state)
        {
            // Arrange
            var slot = SlotIn(state);

            // Act
            slot.TryRemove(out var removed);

            // Assert
            Assert.Null(removed);
        }
    }
}
```

</details>

## Two examples of the derivation rules at work

### A dead clause, and a wrong guess about another

Some game context first. In PC Shop, the side cover of the PC case slides along rails. `Travel` is how far it can slide, in metres. Slide it all the way and it lifts off and is set beside the case: the code calls that "aside". A "push" is a mouse drag, measured in metres.

Rule 3 of the derivation rules ("a reason for every branch, tested on both sides") made the agent write a reason beside each condition in the original [`CoverState`](https://github.com/stickleprojects/pc-shop-godot/blob/a2ce60b1125cca065c47fe2e42aabd6e35068ae6/src/Core/CoverState.cs) (lines 52 and 55):

```csharp
public bool IsClosed => !IsAside && Position <= 0;      // reason for !IsAside?
public bool IsOff    => IsAside || Position >= Travel;  // reason for >= Travel?
```

For both extra clauses the reviewer found no reachable state that needs them: an aside cover always sits at `Travel`, which is above zero, and nothing leaves a cover at `Travel` without setting it aside (round 2b review). A clause with no reason is dead code, so round 2c removed both.

The round 2c review then caught the trial's own fault. `IsOff`'s clause was not dead. Take a cover lying aside, and a tiny drag on it, `-1e-20` metres. Adding that to `Travel` rounds to nothing (`0.5 + -1e-20 == 0.5`). The cover was picked up, so it was no longer aside, but it had not moved off the very end of its rails, so it was not short of the end either. Round 2d fixed it in `Drag`, by refusing to pick the cover up unless it would land short of the end, and added a test for the tiny push. Only `IsClosed` kept its clause removed. The derivation rules found the clauses; the review of that work caught the wrong conclusion.

<details>
<summary>Trial version: CoverState tests after round d (`cover-d-tests.cs.txt`) (330 lines)</summary>

```csharp
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class CoverStateTests
{
    // Binary-exact metres, so sums and differences are exact and the worked results are compared with Be.
    private const double Travel = 0.5;
    private const double Closed = 0;
    private const double PartWay = 0.125;
    private const double Pull = 0.25;
    private const double PartWayPlusPull = 0.375; // worked: 0.125 + 0.25
    private const double PullToTheEnd = 0.375; // from PartWay: 0.125 + 0.375 = Travel
    private const double PullToClosed = 0.125; // from PartWay: 0.125 - 0.125 = closed
    private const double ShortPull = 0.125;
    private const double Push = 0.0625;
    private const double PartWayMinusPush = 0.0625; // worked: 0.125 - 0.0625
    private const double AsideAfterShortPull = 0.375; // worked: Travel 0.5 - 0.125
    private const double LongerThanTheTravel = 1;
    private const double NoDrag = 0;

    // Smaller than half a step of Travel, so Travel + this rounds back to Travel.
    private const double PushTooSmallToLeaveTheEnd = 1e-20;

    private static CoverState At(double position, bool isAside = false) =>
        CoverState.Test_WithState(Travel, position, isAside);

    private static CoverState Aside() => At(Travel, isAside: true);

    public class ConstructorTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void Should_refuse_a_travel_that_is_not_a_positive_distance(double travel)
        {
            var act = () => new CoverState(travel);

            act.Should()
                .Throw<ArgumentOutOfRangeException>()
                .WithParameterName(ParamName.OfConstructor<double>(typeof(CoverState)));
        }
    }

    public class InitialStateTests
    {
        [Fact]
        public void Should_keep_the_travel_given() => new CoverState(Travel).Travel.Should().Be(Travel);

        [Fact]
        public void Should_start_at_closed() => new CoverState(Travel).Position.Should().Be(Closed);

        [Fact]
        public void Should_start_on_its_rails() => new CoverState(Travel).IsAside.Should().BeFalse();
    }

    public class IsClosedTests
    {
        // Closed is "fully on the case": only the position at zero counts, whatever else is true.
        [Theory]
        [InlineData(Closed, false, true)]
        [InlineData(PartWay, false, false)]
        [InlineData(Travel, true, false)]
        public void Should_be_true_only_when_fully_on_the_case(double position, bool isAside, bool expected) =>
            At(position, isAside).IsClosed.Should().Be(expected);
    }

    public class IsOffTests
    {
        // Bench lets the card be reached (IsOff) only once the cover has slid right off.
        [Theory]
        [InlineData(Closed, false, false)]
        [InlineData(PartWay, false, false)]
        [InlineData(Travel, true, true)]
        public void Should_be_true_only_when_slid_right_off(double position, bool isAside, bool expected) =>
            At(position, isAside).IsOff.Should().Be(expected);
    }

    public class DragTests
    {
        public class WhenTheMetresAreNotFinite
        {
            [Theory]
            [InlineData(double.NaN)]
            [InlineData(double.PositiveInfinity)]
            public void Should_refuse_a_drag_that_is_not_a_finite_distance(double metres)
            {
                var cover = At(Closed);

                var act = () => cover.Drag(metres, locked: false);

                act.Should()
                    .Throw<ArgumentOutOfRangeException>()
                    .WithParameterName(ParamName.OfMethod<double>(typeof(CoverState), nameof(CoverState.Drag)));
            }
        }

        public class WhenAScrewIsIn
        {
            // CoverView shakes and clicks on Locked, from wherever the cover is.
            [Theory]
            [InlineData(Closed, false, Pull)]
            [InlineData(PartWay, false, Pull)]
            [InlineData(Travel, true, -Pull)]
            public void Should_say_locked_wherever_the_cover_is(double position, bool isAside, double metres) =>
                At(position, isAside).Drag(metres, locked: true).Should().Be(CoverDragOutcome.Locked);

            [Theory]
            [InlineData(Closed)]
            [InlineData(PartWay)]
            public void Should_not_slide_the_cover_on_its_rails(double position)
            {
                var cover = At(position);

                cover.Drag(Pull, locked: true);

                cover.Position.Should().Be(position);
            }

            // A zero drag is end-on rails: the locked check comes first,
            // so a screwed cover still reports Locked.
            [Fact]
            public void Should_say_locked_when_the_drag_is_zero()
            {
                var cover = At(PartWay);

                cover.Drag(NoDrag, locked: true).Should().Be(CoverDragOutcome.Locked);
            }

            [Fact]
            public void Should_not_pick_up_an_aside_cover()
            {
                var cover = Aside();

                cover.Drag(-Pull, locked: true);

                cover.IsAside.Should().BeTrue();
            }
        }

        public class WhenTheCoverIsPartWayAlongItsRails
        {
            [Fact]
            public void Should_slide_back_by_the_pull()
            {
                var cover = At(PartWay);

                cover.Drag(Pull, locked: false);

                cover.Position.Should().Be(PartWayPlusPull);
            }

            [Fact]
            public void Should_slide_forward_by_a_push()
            {
                var cover = At(PartWay);

                cover.Drag(-Push, locked: false);

                cover.Position.Should().Be(PartWayMinusPush);
            }

            [Fact]
            public void Should_stop_at_closed_when_pushed_past_it()
            {
                var cover = At(PartWay);

                cover.Drag(-LongerThanTheTravel, locked: false);

                cover.Position.Should().Be(Closed);
            }

            // CoverView reacts only to Locked and SetAside: a plain slide must say neither.
            [Fact]
            public void Should_say_moved_when_it_slides_along_its_rails()
            {
                var cover = At(PartWay);

                cover.Drag(Pull, locked: false).Should().Be(CoverDragOutcome.Moved);
            }

            [Fact]
            public void Should_stay_on_its_rails_when_the_pull_stops_short_of_the_end()
            {
                var cover = At(PartWay);

                cover.Drag(Pull, locked: false);

                cover.IsAside.Should().BeFalse();
            }

            // CoverView sends the cover to the background on SetAside.
            [Fact]
            public void Should_say_set_aside_when_the_pull_reaches_the_end_exactly()
            {
                var cover = At(PartWay);

                cover.Drag(PullToTheEnd, locked: false).Should().Be(CoverDragOutcome.SetAside);
            }

            [Fact]
            public void Should_be_aside_when_the_pull_reaches_the_end_exactly()
            {
                var cover = At(PartWay);

                cover.Drag(PullToTheEnd, locked: false);

                cover.IsAside.Should().BeTrue();
            }

            [Fact]
            public void Should_stop_at_the_end_of_the_rails_when_the_pull_goes_past_it()
            {
                var cover = At(PartWay);

                cover.Drag(LongerThanTheTravel, locked: false);

                cover.Position.Should().Be(Travel);
            }
        }

        public class WhenTheCoverIsAside
        {
            [Fact]
            public void Should_stay_aside_when_pulled_further_away()
            {
                var cover = Aside();

                cover.Drag(Pull, locked: false);

                cover.IsAside.Should().BeTrue();
            }

            [Fact]
            public void Should_stay_aside_when_the_drag_is_zero()
            {
                var cover = Aside();

                cover.Drag(NoDrag, locked: false);

                cover.IsAside.Should().BeTrue();
            }

            // Bench locks the card by IsOff: a cover picked up onto the very end
            // of its rails would be neither aside nor short of it.
            [Fact]
            public void Should_stay_off_when_the_push_is_too_small_to_leave_the_end()
            {
                var cover = Aside();

                cover.Drag(-PushTooSmallToLeaveTheEnd, locked: false);

                cover.IsOff.Should().BeTrue();
            }

            [Fact]
            public void Should_be_picked_up_when_pulled_towards_the_case()
            {
                var cover = Aside();

                cover.Drag(-ShortPull, locked: false);

                cover.IsAside.Should().BeFalse();
            }

            [Fact]
            public void Should_land_closed_when_the_pull_is_longer_than_the_travel()
            {
                var cover = Aside();

                cover.Drag(-LongerThanTheTravel, locked: false);

                cover.Position.Should().Be(Closed);
            }
        }
    }

    // What the game's handlers read of the cover when Changed is raised: CoverView.Place reads Position, and
    // Bench's fan level reads IsClosed. Each test starts from an empty list, so a Changed never raised fails too.
    public class ChangedTests
    {
        private sealed record Seen(double Position, bool IsClosed);

        private static List<Seen> Watch(CoverState cover)
        {
            var seen = new List<Seen>();
            cover.Changed += () => seen.Add(new Seen(cover.Position, cover.IsClosed));
            return seen;
        }

        [Fact]
        public void Should_announce_the_whole_cover_once_when_it_slides_to_closed()
        {
            var cover = At(PartWay);
            var seen = Watch(cover);

            cover.Drag(-PullToClosed, locked: false);

            seen.Should().Equal(new Seen(Closed, IsClosed: true));
        }

        [Fact]
        public void Should_announce_the_whole_cover_once_when_it_is_set_aside()
        {
            var cover = At(PartWay);
            var seen = Watch(cover);

            cover.Drag(PullToTheEnd, locked: false);

            seen.Should().Equal(new Seen(Travel, IsClosed: false));
        }

        [Fact]
        public void Should_announce_the_whole_cover_once_when_it_is_picked_up()
        {
            var cover = Aside();
            var seen = Watch(cover);

            cover.Drag(-ShortPull, locked: false);

            seen.Should().Equal(new Seen(AsideAfterShortPull, IsClosed: false));
        }
    }
}
```

</details>

<details>
<summary>Trial version: CoverState after round d (`cover-d-CoverState.cs.txt`) (111 lines)</summary>

```csharp
using System;

namespace PcShop.Core;

/// <summary>What a drag on the cover did (R13, R14, R15).</summary>
public enum CoverDragOutcome
{
    /// <summary>The drag did nothing: no movement, a pull away from the case on a cover already aside, no drag on a cover that is aside, or a push too small to take an aside cover off the end of its rails.</summary>
    None,

    /// <summary>The cover slid along its rails.</summary>
    Moved,

    /// <summary>A screw is in: the cover did not move, and should shake and click.</summary>
    Locked,

    /// <summary>The drag took the cover past the end of its rails: it has slid right off (the game then sends it to the background, see CoverSequence).</summary>
    SetAside,
}

/// <summary>
/// Where the cover is (R13 to R15): on its rails, <see cref="Position"/> metres back from closed, or slid
/// right off them (then it is "aside": the game sends it to the background). It is locked while any screw is in.
/// A drag past the end of the rails sets it aside, and a drag back towards the case picks it up again onto the rails. Plain metres, so it is testable without Godot.
/// </summary>
public sealed class CoverState
{
    /// <summary>A cover that slides <paramref name="travel"/> metres back to come off.</summary>
    public CoverState(double travel)
    {
        if (!double.IsFinite(travel) || travel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(travel), "the cover's travel must be a positive number of metres");
        }

        Travel = travel;
    }

    /// <summary>Raised after the cover moves or is set aside or picked up.</summary>
    public event Action? Changed;

    /// <summary>How far the cover slides back along its rails to come off, in metres.</summary>
    public double Travel { get; }

    /// <summary>How far back from closed it is on its rails, 0 to <see cref="Travel"/> (the end of the rails while aside).</summary>
    public double Position { get; private set; }

    /// <summary>True while the cover is slid right off its rails, off the case.</summary>
    public bool IsAside { get; private set; }

    /// <summary>True when the cover is fully on the case.</summary>
    public bool IsClosed => Position <= 0;

    /// <summary>True when the cover is clear of the case, so the card can be reached: the same as <see cref="IsAside"/>. A cover is never left on its rails at the end of them: <see cref="Drag"/> sets it aside on reaching the end, and will not pick it up again by a push too small to leave the end.</summary>
    public bool IsOff => IsAside;

    /// <summary>For tests only: a cover of <paramref name="travel"/> metres at <paramref name="position"/>, aside or not, with no checking, so a test does not reach a state through the methods it is not about.</summary>
    internal static CoverState Test_WithState(double travel, double position, bool isAside) =>
        new(travel) { Position = position, IsAside = isAside };

    /// <summary>
    /// Drags the cover <paramref name="metres"/> along its rails (positive is back, off the case).
    /// <paramref name="locked"/> is true while any screw is in. Throws when <paramref name="metres"/> is not a finite number.
    /// </summary>
    /// <returns>
    /// <see cref="CoverDragOutcome.Locked"/> while locked, even for a zero drag; <see cref="CoverDragOutcome.SetAside"/>
    /// when the drag takes the cover off the end of its rails; <see cref="CoverDragOutcome.None"/> when nothing changed;
    /// otherwise <see cref="CoverDragOutcome.Moved"/>. A drag that leaves a cover on its rails where it was (a push at closed, a zero drag) is
    /// <see cref="CoverDragOutcome.Moved"/>: <see cref="Changed"/> is raised again and its handlers read the same state.
    /// </returns>
    public CoverDragOutcome Drag(double metres, bool locked)
    {
        if (!double.IsFinite(metres))
        {
            throw new ArgumentOutOfRangeException(nameof(metres), "a drag must be a finite number of metres");
        }

        if (locked)
        {
            return CoverDragOutcome.Locked;
        }

        if (IsAside)
        {
            // Pulled further away (metres > 0), no drag at all, or a push so small that Travel + metres rounds
            // back to Travel: none of these may pick the cover up, or it would sit on its rails at the very
            // end, neither aside nor short of it (IsOff would be false there).
            var landing = Math.Max(0, Travel + metres);
            if (landing >= Travel)
            {
                return CoverDragOutcome.None;
            }

            IsAside = false;
            Position = landing;
            Changed?.Invoke();
            return CoverDragOutcome.Moved;
        }

        Position = Math.Clamp(Position + metres, 0, Travel);
        if (Position >= Travel)
        {
            IsAside = true;
            Changed?.Invoke();
            return CoverDragOutcome.SetAside;
        }

        Changed?.Invoke();
        return CoverDragOutcome.Moved;
    }
}
```

</details>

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
- **Cost:** about 25 minutes of agent time and 50,000 to 75,000 output tokens per class to write, review, fix and review again; 26 agent runs (147 minutes) and about 7 hours of orchestration in all. Every time figure here is measured from the agents' transcripts, not from what an agent said: one run reported "about 40 minutes" and its transcript showed 10.6.
- **Typing was never the cost.** In one 10.6-minute run, writing the test file took about 20 seconds; running tools and builds took 7 minutes.
- **The short prompt did worse:** in `CoverState` round 2b the developer was given `docs/trial/prompt-short.md`, a 14-line version of the rulebook, instead of the rulebook used in round 2a. The review found 7 important findings against 3 for round 2a. Brevity alone did not carry the rules that mattered.
- **Mutation testing gave a floor, not a judgement.** Stryker (which changes the code and checks that a test fails) killed all 23 mutants of the small `IsaSlot` class in every round, including the rounds the review failed. (The reviewer agent gave each round a verdict. A failed round is one where it raised important findings that needed a fix round; the tests in it all passed.) That shows the assertions catch code changes. It does not show the requirements are covered, so it could not separate good suites from weak ones.

**Limits.** Three classes in one day is a signal, not proof. The reviewer was another agent, not a person, so "the review caught it" means an agent caught it. There was no control run without a rulebook, so the cost of the style on its own is not separated from the cost of deriving tests. The time it took to write the original suites was never recorded, and Stryker was not run on the old suites.

## What we found, in one paragraph

Restructuring the tests to the house style made them easier for a person to scan, but the suites grew 1.7 to 3.4 times in lines, and from 10, 19 and 12 test cases to 41, 38 and 23, much of it one multi-assertion test becoming several. Branch coverage rose from 26 of 30 to 30 of 30 for `IsaSlot` and from 6 of 8 to 10 of 10 for `ReportPictureCheck` (`CoverState` went from 26 of 28 to 20 of 20 because dead code was removed, so that is different code). The derivation rules, not the style, found the weak spots, the dead code and the three undecided behaviours. They found no bug a player could meet. The cost was about 26 minutes and 74,000 output tokens for `CoverState`, 25 minutes and 49,000 for `ReportPictureCheck`, and 9 minutes and 48,000 for the last `IsaSlot` round and its review (after five earlier rounds).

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
- **Make agents justify branches, not restructure tests.** "Give a reason for each branch and test both sides" found dead code and undecided behaviour; layout and naming rules are not built to find faults, and here they only added length.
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
