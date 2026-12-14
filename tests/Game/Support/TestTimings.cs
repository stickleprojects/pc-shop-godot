namespace PcShop.Tests;

/// <summary>How long the in-engine tests let the game run for something it does over time, in milliseconds, with the reason for each.</summary>
internal static class TestTimings
{
    /// <summary>A screw let go of falls to the tray, lands and is counted: longer than the fall (<c>ScrewDrop.DefaultSeconds</c>) by a wide margin.</summary>
    public const uint ScrewFallMillis = 600;

    /// <summary>The cover's shake after a press on a locked cover has ended: longer than the shake itself (a quarter of a second).</summary>
    public const uint ShakeMillis = 450;

    /// <summary>A refit hold that has begun but is far from done: the screw is winding in, the tray is not yet touched.</summary>
    public const uint RefitStartedMillis = 400;

    /// <summary>The rest of a refit hold after <see cref="RefitStartedMillis"/>: together they pass a full hold (about a second).</summary>
    public const uint RefitFinishMillis = 900;

    /// <summary>A whole refit hold held to its end in one wait: longer than the longest hold (<c>ScrewState.MaxHoldSeconds</c>).</summary>
    public const uint RefitHoldMillis = 1300;

    /// <summary>
    /// Seconds passed to <c>ScrewState.Hold</c> to take a screw out at once: more than any hold takes, so the
    /// screw is surely out, without waiting for it.
    /// </summary>
    public const double InstantHoldSeconds = 10;
}
