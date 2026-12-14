namespace PcShop.Core.Tests;

/// <summary>Values that more than one test file in this project uses; a value used by one file is a const in that file.</summary>
internal static class TestValues
{
    /// <summary>Decimal places for comparing computed doubles: enough to catch a wrong formula, loose enough for rounding.</summary>
    public const int Precision = 6;

    /// <summary>Decimal places for comparing doubles that only add or scale, where nothing but rounding separates them.</summary>
    public const int TightPrecision = 9;

    /// <summary>Converts seconds to milliseconds, the unit the frame counters report a frame's time in.</summary>
    public const double MillisecondsPerSecond = 1000;

    /// <summary>How many times a duration is stretched to make a time well past it, in tests that let a whole movement finish.</summary>
    public const double WellPast = 20;

    // The case model's view limits, as docs/model-data.md and the model file hold them: the tests that parse the view, and
    // the test that looks for them in the game's code, use the same numbers.

    /// <summary>The case model's highest eye elevation, in degrees.</summary>
    public const double CaseElevationMax = 60;

    /// <summary>The case model's start elevation, in degrees.</summary>
    public const double CaseStartElevation = 22;

    /// <summary>The case model's zoom-out limit, in metres.</summary>
    public const double CaseZoomOut = 1.6;

    /// <summary>The case model's zoom-in limit, in metres.</summary>
    public const double CaseZoomIn = 0.62;
}
