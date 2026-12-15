using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class PointerClickTests
{
    private static readonly Vector2 Press = new(100, 100);

    [Fact]
    public void No_motion_is_a_click()
    {
        Assert.True(PointerClick.IsClick(Press, Press));
    }

    [Fact]
    public void Motion_up_to_the_wobble_is_still_a_click()
    {
        Assert.True(PointerClick.IsClick(Press, Press + new Vector2((float)PointerClick.WobblePixels, 0)));
    }

    [Fact]
    public void Motion_past_the_wobble_is_a_drag()
    {
        Assert.False(PointerClick.IsClick(Press, Press + new Vector2((float)PointerClick.WobblePixels + 1, 0)));
    }

    [Fact]
    public void The_wobble_is_measured_in_any_direction()
    {
        Assert.False(PointerClick.IsClick(Press, Press + new Vector2(-(float)PointerClick.WobblePixels, (float)PointerClick.WobblePixels)));
    }

    [Fact]
    public void A_lift_is_a_drag_past_the_same_wobble()
    {
        Assert.Equal(PointerClick.WobblePixels, CardLift.Threshold);
    }
}
