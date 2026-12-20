using System;
using System.Diagnostics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace PcShop.Tests.Support;

/// <summary>Waiting in the in-engine tests for something the game does over several frames.</summary>
public static class Wait
{
    /// <summary>How often <see cref="Until"/> checks its condition, in milliseconds.</summary>
    public const uint PollMillis = 40;

    /// <summary>
    /// Lets the scene run until <paramref name="done"/> returns true, checking it every <see cref="PollMillis"/> ms.
    /// The condition is checked before each wait, so a condition already met returns at once.
    /// </summary>
    /// <param name="runner">The scene runner whose scene is left to run.</param>
    /// <param name="done">The condition waited for. It may also record what it sees on each pass.</param>
    /// <param name="timeout">How long to wait before giving up: <see cref="TestTimings.Beyond"/> of the game's own duration.</param>
    /// <param name="what">What is being waited for, named in the failure message.</param>
    /// <exception cref="TimeoutException">The condition was still false after <paramref name="timeout"/>.</exception>
    public static async Task Until(ISceneRunner runner, Func<bool> done, TimeSpan timeout, string what)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            if (clock.Elapsed > timeout)
            {
                throw new TimeoutException($"timed out after {timeout.TotalSeconds:0.#} s waiting for {what}");
            }

            await runner.AwaitMillis(PollMillis);
        }
    }

    /// <summary>
    /// Lets <paramref name="gameSeconds"/> of game time pass, for a test that waits where nothing is to be seen to happen. The game's
    /// clock may run faster than real time (<see cref="TestClock.Fast"/>), so the real time waited is scaled by <c>Engine.TimeScale</c>.
    /// </summary>
    /// <param name="runner">The scene runner whose scene is left to run.</param>
    /// <param name="gameSeconds">The game's own duration to wait out.</param>
    /// <param name="what">What the time is for, named should the wait fail.</param>
    /// <returns>The task that ends once the game time has passed.</returns>
    public static Task ForGameSeconds(ISceneRunner runner, double gameSeconds, string what)
    {
        var clock = Stopwatch.StartNew();
        return Until(runner, () => clock.Elapsed.TotalSeconds * Engine.TimeScale >= gameSeconds, TestTimings.Beyond(gameSeconds), what);
    }
}
