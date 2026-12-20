using Godot;
using PcShop.Controller;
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

    [Fact]
    public void A_press_that_stays_in_the_wobble_has_not_wandered()
    {
        Assert.False(PointerClick.HasWandered(false, Press, Press + new Vector2((float)PointerClick.WobblePixels, 0)));
    }

    [Fact]
    public void A_press_that_goes_past_the_wobble_has_wandered()
    {
        Assert.True(PointerClick.HasWandered(false, Press, Press + new Vector2((float)PointerClick.WobblePixels + 1, 0)));
    }

    [Fact]
    public void A_press_that_has_wandered_stays_wandered_when_the_pointer_comes_back()
    {
        var away = PointerClick.HasWandered(false, Press, Press + new Vector2((float)PointerClick.WobblePixels + 1, 0));
        Assert.True(PointerClick.HasWandered(away, Press, Press));
    }

    [Fact]
    public void Away_and_back_is_a_drag_and_not_a_click()
    {
        Assert.True(PointerClick.IsClick(Press, Press));
        Assert.False(PointerClick.IsClick(wandered: true, Press, Press));
    }

    [Fact]
    public void A_press_that_never_wandered_is_a_click_only_if_it_ends_in_the_wobble()
    {
        Assert.True(PointerClick.IsClick(wandered: false, Press, Press));
        Assert.False(PointerClick.IsClick(wandered: false, Press, Press + new Vector2((float)PointerClick.WobblePixels + 1, 0)));
    }
}
