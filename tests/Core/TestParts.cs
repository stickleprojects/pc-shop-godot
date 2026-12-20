using System;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>Where the suites read parts from: the shipped parts (<c>assets/parts</c>) and the fixture parts of the tests (<c>tests/Core/Fixtures/parts</c>), so a job fixture can name either.</summary>
internal static class TestParts
{
    /// <summary>The shipped parts, then the fixture parts.</summary>
    public static PartLibrary Library => PartLibrary.FromFolders([Shipped, Fixtures]);

    /// <summary>A catalogue of the shipped and the fixture parts, by id.</summary>
    public static PartCatalogue Catalogue => Library.Catalogue;

    /// <summary>The shipped parts' folder.</summary>
    public static string Shipped => Path.Combine(ShopTests.RepoRoot(), "src", "Game", "assets", "parts");

    /// <summary>The model of the shipped part <paramref name="id"/>, loaded as the tools load it, or null when it has none.</summary>
    public static GlbBounds? ShippedModel(string id) => PartLibrary.FromFolders([Shipped]).Model(id);

    /// <summary>The shipped typical power ranges, as the machine check reads them.</summary>
    public static TypicalPower Ranges => PowerRangesConfig.Parse(File.ReadAllText(RangesFile)).Value;

    /// <summary>The shipped typical power ranges' file, beside the machine rules.</summary>
    public static string RangesFile => Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", PowerRangesConfig.FileName);

    /// <summary>The fixture parts' folder.</summary>
    public static string Fixtures => Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "Fixtures", "parts");

    /// <summary>The text of the part with the id <paramref name="id"/>, or null when there is no such part.</summary>
    public static string? Read(string id) => Library.Data(id);
}
