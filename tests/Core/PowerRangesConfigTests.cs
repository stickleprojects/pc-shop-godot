using System;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC3 of change 0034: how <see cref="PowerRangesConfig"/> reads <c>data/typical_power.json</c>, and that the machine check reads that file and holds the shipped parts to it.</summary>
public class PowerRangesConfigTests
{
    private const string Range = """{ "min": 1, "max": 2, "source": "book" }""";

    private const double Min = 1;
    private const double Max = 2;
    private const int Read = 2; // the draw and the supply

    private static string File_(string kind) => $$"""{ "_about": "a", "kinds": { "fan": {{kind}} } }""";

    [Fact]
    public void A_range_is_read_by_kind_direction_and_rail()
    {
        var ranges = PowerRangesConfig.Parse(File_($$"""{ "draws": { "+5V": {{Range}} }, "supplies": { "+12V": {{Range}} } }""")).Value;
        Assert.Equal(new PowerRange(Min, Max, "book"), ranges.Ranges[new("fan", PowerDirection.Draws, "+5V")]);
        Assert.Equal(new PowerRange(Min, Max, "book"), ranges.Ranges[new("fan", PowerDirection.Supplies, "+12V")]);
        Assert.Equal(Read, ranges.Ranges.Count);
    }

    [Theory]
    [InlineData("""{ "draws": { "+5V": { "min": 1, "max": 2, "source": " " } } }""", "no source")]
    [InlineData("""{ "draws": { "+5V": { "min": 1, "max": 2, "source": null } } }""", "no source")]
    [InlineData("""{ "draws": { "+5V": null } }""", "no source")]
    [InlineData("""{ "draws": { "+5V": { "min": 3, "max": 2, "source": "s" } } }""", "min above its max")]
    [InlineData("""{ "takes": {} }""", "takes")]
    [InlineData("""{ "draws": { "+5V": { "min": 1, "max": 2 } } }""", "source")]
    public void A_wrong_range_is_refused_naming_the_fault(string kind, string fault)
    {
        var result = PowerRangesConfig.Parse(File_(kind));
        Assert.False(result.IsValid);
        Assert.Contains(fault, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "_about": "a" }""", "kinds")]
    [InlineData("""{ "_about": "a", "kinds": null }""", "kinds")]
    [InlineData("null", "kinds")]
    [InlineData("not json", "not valid")]
    public void A_file_without_its_keys_is_refused(string text, string fault)
    {
        Assert.Contains(fault, PowerRangesConfig.Parse(text).Error, StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => PowerRangesConfig.Parse(null!));
    }

    [Fact]
    public void The_shipped_ranges_are_beside_the_rules_the_machine_check_is_given_and_nowhere_in_the_tests()
    {
        var root = ShopTests.RepoRoot();
        Assert.NotEmpty(TestParts.Ranges.Ranges);
        var makefile = File.ReadAllText(Path.Combine(root, "Makefile"));
        Assert.Contains("--rules $(GAME_DIR)/data/machine_rules.json", makefile, StringComparison.Ordinal);
        Assert.Contains("--shipped-parts $(GAME_DIR)/assets/parts", makefile, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(root, "tests", "Core", PowerRangesConfig.FileName)));
    }
}
