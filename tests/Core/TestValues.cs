namespace PcShop.Core.Tests;

/// <summary>Values that more than one test file in this project uses; a value used by one file is a const in that file.</summary>
internal static class TestValues
{
    /// <summary>Decimal places for comparing computed doubles: enough to catch a wrong formula, loose enough for rounding.</summary>
    public const int Precision = 6;

    /// <summary>Decimal places for comparing doubles that only add or scale, where nothing but rounding separates them.</summary>
    public const int TightPrecision = 9;
}
