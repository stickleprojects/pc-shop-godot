using System;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>Where the suites read parts from: the shipped parts (<c>assets/parts</c>) first, then the fixture parts of the tests (<c>tests/Core/Fixtures/parts</c>), so a job fixture can name either.</summary>
internal static class TestParts
{
    /// <summary>A catalogue that reads each part's <c>part.json</c> from the shipped parts, then the fixture parts, by id.</summary>
    public static PartCatalogue Catalogue => new(Read);

    /// <summary>The shipped parts' folder.</summary>
    public static string Shipped => Path.Combine(ShopTests.RepoRoot(), "src", "Game", "assets", "parts");

    /// <summary>The shipped typical power ranges, as the machine check reads them.</summary>
    public static TypicalPower Ranges => PowerRangesConfig.Parse(File.ReadAllText(RangesFile)).Value;

    /// <summary>The shipped typical power ranges' file, beside the machine rules.</summary>
    public static string RangesFile => Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", PowerRangesConfig.FileName);

    /// <summary>The fixture parts' folder.</summary>
    public static string Fixtures => Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "Fixtures", "parts");

    /// <summary>The text of the part with the id <paramref name="id"/>, from the first folder that has it, or null when none does.</summary>
    public static string? Read(string id)
    {
        foreach (var folder in new[] { Shipped, Fixtures })
        {
            var path = Path.Combine(folder, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "part.json");
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }
        }

        return null;
    }
}
