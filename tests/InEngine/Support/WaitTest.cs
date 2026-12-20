using System;
using System.Threading.Tasks;
using GdUnit4;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Support;

/// <summary>AC8 and AC10 (R5, R6): <see cref="Wait.Until"/> returns at once for a true condition, returns when the condition becomes true in time, and throws a <see cref="TimeoutException"/> naming what was waited for when it doesn't.</summary>
[TestSuite]
[RequireGodotRuntime]
public class WaitTest
{
    // How many polls fit inside the short timeout: enough that the clock, not the first check, ends the never-true wait.
    private const int PollsWithinBrief = 3;

    // Short, so the never-true case ends quickly.
    private static readonly TimeSpan Brief = TimeSpan.FromMilliseconds(Wait.PollMillis * PollsWithinBrief);

    // The condition turns true on the last ask that still falls inside Brief, so the wait has to poll before it returns.
    private const int AsksBeforeTrue = PollsWithinBrief;

    // Long enough that a condition which turns true within Brief is not cut off, even on a loaded machine.
    private static readonly TimeSpan Generous = TestTimings.Beyond(Brief.TotalSeconds);

    /// <summary>A condition already true is checked once and returns without waiting.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Returns_at_once_when_the_condition_is_already_true()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        var asked = 0;

        await Wait.Until(runner, () => ++asked > 0, Generous, "a condition that is already true");

        AssertThat(asked).IsEqual(1);
    }

    /// <summary>A condition that turns true after a few polls makes the wait return, with no exception.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Returns_when_the_condition_becomes_true_within_the_timeout()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        var asked = 0;

        await Wait.Until(runner, () => ++asked >= AsksBeforeTrue, Generous, "a condition that turns true after a few polls");

        AssertThat(asked).IsEqual(AsksBeforeTrue);
    }

    /// <summary>A condition that never turns true throws a <see cref="TimeoutException"/> whose message holds the <c>what</c> text.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Throws_a_timeout_naming_what_was_waited_for_when_the_condition_never_becomes_true()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        const string what = "a lid that never opens";

        // AssertThrown on a task gives null when the task finishes without throwing: that is the failure to name
        var thrown = await AssertThrown(Wait.Until(runner, () => false, Brief, what))
            ?? throw new InvalidOperationException("the wait returned, but it should have timed out");

        thrown.IsInstanceOf<TimeoutException>()
            .HasMessage($"timed out after {Brief.TotalSeconds:0.#} s waiting for {what}");
    }
}
