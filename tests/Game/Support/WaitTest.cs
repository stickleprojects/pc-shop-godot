using System;
using System.Threading.Tasks;
using GdUnit4;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>AC8 and AC10 (R5, R6): <see cref="Wait.Until"/> returns at once for a true condition, returns when the condition becomes true in time, and throws a <see cref="TimeoutException"/> naming what was waited for when it doesn't.</summary>
[TestSuite]
[RequireGodotRuntime]
public class WaitTest
{
    // Long enough that a condition which turns true after a few polls is not cut off, even on a loaded machine.
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(30);

    // Short, so the never-true case ends quickly; a few polls (Wait.PollMillis each) still fit inside it.
    private const int BriefPolls = 3;

    private static readonly TimeSpan Brief = TimeSpan.FromMilliseconds(Wait.PollMillis * BriefPolls);

    // How many times the condition is asked before it turns true, in the becomes-true case.
    private const int AsksBeforeTrue = 3;

    /// <summary>A condition already true is checked once and returns without waiting.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Returns_at_once_when_the_condition_is_already_true()
    {
        var runner = ISceneRunner.Load(BenchHelpers.MainScene);
        var asked = 0;

        await Wait.Until(runner, () => ++asked > 0, Generous, "a condition that is already true");

        AssertThat(asked).IsEqual(1);
    }

    /// <summary>A condition that turns true after a few polls makes the wait return, with no exception.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Returns_when_the_condition_becomes_true_within_the_timeout()
    {
        var runner = ISceneRunner.Load(BenchHelpers.MainScene);
        var asked = 0;

        await Wait.Until(runner, () => ++asked >= AsksBeforeTrue, Generous, "a condition that turns true after a few polls");

        AssertThat(asked).IsEqual(AsksBeforeTrue);
    }

    /// <summary>A condition that never turns true throws a <see cref="TimeoutException"/> whose message holds the <c>what</c> text.</summary>
    /// <returns>The test's task.</returns>
    [TestCase]
    public async Task Throws_a_timeout_naming_what_was_waited_for_when_the_condition_never_becomes_true()
    {
        var runner = ISceneRunner.Load(BenchHelpers.MainScene);
        const string what = "a lid that never opens";
        string? message = null;

        try
        {
            await Wait.Until(runner, () => false, Brief, what);
        }
        catch (TimeoutException e)
        {
            message = e.Message;
        }

        AssertThat(message).IsNotNull();
        AssertThat(message).Contains(what);
    }
}
