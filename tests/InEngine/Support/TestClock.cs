using Godot;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Support;

/// <summary>
/// The game's clock in the in-engine tests (0021 R6). A test runs at the game's normal speed unless its suite names
/// <see cref="Fast"/> when it loads the scene (<see cref="SceneRunners.Load(string, double)"/>). A test that measures a
/// real duration never names it, and calls <see cref="AssertNormal"/> at its start.
/// </summary>
public static class TestClock
{
    /// <summary>The game's normal speed: one second of game time per second of real time.</summary>
    public const double Normal = 1;

    /// <summary>
    /// The speed-up for tests that wait for the game to finish something and do not measure how long it took. Chosen
    /// from the trial in <c>changes/0021-test-speed/trial.md</c> (8x: the tests that fail at it are kept at 1x).
    /// </summary>
    public const double Fast = 8;

    /// <summary>
    /// A slower speed-up for a test that samples what the game shows on every poll (<see cref="Wait.PollMillis"/>) and needs a short
    /// flicker to fall on one: at <see cref="Fast"/> the game's second passes between two polls too quickly for it (trial.md).
    /// </summary>
    public const double Sampled = 4;

    /// <summary>Fails the test unless the game's clock runs at normal speed: a test that measures a real duration calls this first.</summary>
    public static void AssertNormal() => AssertThat(Engine.TimeScale).IsEqual(Normal);
}
