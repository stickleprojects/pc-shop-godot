using System;

namespace PcShop.Tests.Support;

/// <summary>
/// What the tests own about time. How long the game takes for anything comes from the game's own constants and
/// settings, never from a copy here: a test waits for the event itself through <see cref="Wait.Until"/>, with
/// <see cref="Beyond"/> of the game's duration as its timeout. How often it polls is <see cref="Wait.PollMillis"/>.
/// </summary>
public static class TestTimings
{
    // Chosen, not derived: a wait that succeeds returns early, so a roomy allowance costs nothing but a slow failure.
    private const double SlackSeconds = 2;

    /// <summary>
    /// What a test allows on top of the game's own duration, for the frame jitter of a headless run and of CI's
    /// loaded runners.
    /// </summary>
    public static readonly TimeSpan Slack = TimeSpan.FromSeconds(SlackSeconds);

    /// <summary>A timeout that lets something the game does in <paramref name="seconds"/> finish, plus the <see cref="Slack"/>.</summary>
    /// <param name="seconds">The game's own duration, read from the constant or setting that holds it.</param>
    /// <returns>The timeout to give <see cref="Wait.Until"/>.</returns>
    public static TimeSpan Beyond(double seconds) => TimeSpan.FromSeconds(seconds) + Slack;
}
