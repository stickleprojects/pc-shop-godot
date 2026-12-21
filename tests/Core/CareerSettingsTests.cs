using System;
using System.IO;
using PcShop.Core.Config;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC21 of change 0036: how <see cref="CareerSettings"/> reads <c>data/career_settings.json</c>: the level, its default, a level out of range refused naming the key, and the record round-trip.</summary>
public class CareerSettingsTests
{
    private const int Middle = 5;

    private static string ShippedText() => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", CareerSettings.FileName));

    [Theory]
    [InlineData(1)]
    [InlineData(Middle)]
    [InlineData(10)]
    public void A_level_from_1_to_10_is_read(int level)
    {
        Assert.Equal(level, CareerSettings.Parse($$"""{ "hintLevel": {{level}} }""").Value.HintLevel);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "_about": "no level here" }""")]
    public void A_file_with_no_level_gets_the_default_of_10(string json)
    {
        Assert.Equal(CareerSettings.DefaultHintLevel, CareerSettings.Parse(json).Value.HintLevel);
        Assert.Equal(CareerSettings.HighestHintLevel, CareerSettings.DefaultHintLevel);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-3)]
    public void A_level_outside_1_to_10_is_refused_naming_the_key(int level)
    {
        var result = CareerSettings.Parse($$"""{ "hintLevel": {{level}} }""");
        Assert.False(result.IsValid);
        Assert.Contains("'hintLevel'", result.Error, StringComparison.Ordinal);
        Assert.Contains("from 1 to 10", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "hintLevel": "high" }""", "hintLevel")]
    [InlineData("""{ "hintLevel": 2.5 }""", "hintLevel")]
    [InlineData("""{ "hintlevel2": 3 }""", "hintlevel2")]
    [InlineData("{ not json", "not valid")]
    [InlineData("null", "empty")]
    public void A_file_that_is_not_the_record_is_refused_with_the_fault(string json, string fault)
    {
        var result = CareerSettings.Parse(json);
        Assert.False(result.IsValid);
        Assert.Contains(fault, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_record_written_and_read_back_is_unchanged()
    {
        var settings = new CareerSettings { About = "a career", HintLevel = Middle };
        Assert.Equal(settings, CareerSettings.Parse(settings.ToJson()).Value);
        Assert.Equal(new CareerSettings(), CareerSettings.Parse(new CareerSettings().ToJson()).Value);
    }

    [Fact]
    public void The_shipped_file_is_valid_and_gives_every_hint()
    {
        Assert.Equal(CareerSettings.HighestHintLevel, CareerSettings.Parse(ShippedText()).Value.HintLevel);
    }

    [Fact]
    public void The_null_text_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => CareerSettings.Parse(null!));
    }
}
