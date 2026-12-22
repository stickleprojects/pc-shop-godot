using PcShop.Core.Config;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

public class CableSettingsTests
{
    private const int Threshold = 5;

    private static string Settings(int threshold, string routing = "straight") => $$"""{"hintThreshold": {{threshold}}, "routing": "{{routing}}"}""";

    [Fact]
    public void The_shipped_settings_keep_todays_game()
    {
        var shipped = CableTestData.Shipped;

        Assert.Equal(Threshold, shipped.HintThreshold);
        Assert.Equal(CableRouting.Straight, shipped.Routing);
        Assert.False(shipped.CablesPresentAt(CareerSettings.DefaultHintLevel));
        Assert.False(new PcShop.Core.Cables.Cabling(shipped, [], CareerSettings.DefaultHintLevel).CablesPresent);
        Assert.True(CareerSettings.Parse(CableTestData.Data(CareerSettings.FileName)).Value.HintLevel == CareerSettings.HighestHintLevel);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    [InlineData(7, false)]
    [InlineData(8, false)]
    [InlineData(9, false)]
    [InlineData(10, false)]
    public void Each_hint_level_has_cables_only_below_the_threshold(int level, bool cables)
    {
        Assert.Equal(cables, CableSettings.Parse(Settings(Threshold)).Value.CablesPresentAt(level));
        Assert.Equal(cables, new PcShop.Core.Cables.Cabling(CableTestData.Shipped, [], level).CablesPresent);
    }

    [Fact]
    public void The_curved_routing_is_read()
    {
        Assert.Equal(CableRouting.Curved, CableSettings.Parse(Settings(Threshold, "curved")).Value.Routing);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void A_threshold_out_of_range_is_refused_naming_the_key(int threshold)
    {
        var result = CableSettings.Parse(Settings(threshold));

        Assert.False(result.IsValid);
        Assert.Contains("hintThreshold", result.Error);
    }

    [Theory]
    [InlineData("""{"hintThreshold": 5, "routing": "round"}""", "routing")]
    [InlineData("""{"hintThreshold": 5}""", "routing")]
    [InlineData("""{"routing": "straight"}""", "hintThreshold")]
    [InlineData("""{"hintThreshold": 5, "hintLevel": 10, "routing": "straight"}""", "hintLevel")] // the level is the career's now (career_settings.json)
    [InlineData("""{"hintThreshold": 5, "routing": "straight", "fps": 60}""", "fps")]
    [InlineData("""{"hintThreshold": "five", "routing": "straight"}""", "hintThreshold")]
    [InlineData("""{"hintThreshold": 5, "routing": 1}""", "routing")]
    [InlineData("null", "empty")]
    [InlineData("""not json""", "not valid")]
    public void A_missing_unknown_or_mistyped_key_is_refused_naming_it(string json, string key)
    {
        var result = CableSettings.Parse(json);

        Assert.False(result.IsValid);
        Assert.Contains(key, result.Error);
    }

    [Fact]
    public void The_text_must_not_be_null()
    {
        Assert.Throws<System.ArgumentNullException>(() => CableSettings.Parse(null!));
    }
}
