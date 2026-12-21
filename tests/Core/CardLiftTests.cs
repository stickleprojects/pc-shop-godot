using PcShop.Controller;
using Xunit;

namespace PcShop.Core.Tests;

public class CardLiftTests
{
    private const double Margin = 1.0;

    [Fact]
    public void A_drag_up_past_the_threshold_lifts()
    {
        Assert.True(CardLift.Lifts(CardLift.Threshold + Margin));
    }

    [Fact]
    public void A_drag_up_to_exactly_the_threshold_is_still_a_click()
    {
        Assert.False(CardLift.Lifts(CardLift.Threshold));
    }

    [Fact]
    public void A_drag_down_never_lifts()
    {
        Assert.False(CardLift.Lifts(-(CardLift.Threshold + Margin)));
    }

    [Fact]
    public void A_large_part_needs_a_longer_pull_than_a_card()
    {
        Assert.False(CardLift.LiftsLargePart(CardLift.Threshold + Margin));
        Assert.False(CardLift.LiftsLargePart(CardLift.LargePartThreshold));
        Assert.True(CardLift.LiftsLargePart(CardLift.LargePartThreshold + Margin));
        Assert.False(CardLift.LiftsLargePart(-(CardLift.LargePartThreshold + Margin)));
    }
}
