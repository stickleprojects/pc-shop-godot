using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewdriverStateTests
{
    [Theory]
    [InlineData(ScrewTarget.Screw, false, false, 0, PressAction.Unscrew)]
    [InlineData(ScrewTarget.Screw, true, false, 3, PressAction.Ignore)]
    [InlineData(ScrewTarget.Hole, true, false, 1, PressAction.Refit)]
    [InlineData(ScrewTarget.Hole, true, false, 0, PressAction.Ignore)]
    [InlineData(ScrewTarget.Hole, true, true, 1, PressAction.Ignore)]
    [InlineData(ScrewTarget.Hole, false, false, 1, PressAction.Ignore)]
    [InlineData(ScrewTarget.None, true, false, 1, PressAction.Ignore)]
    public void A_press_is_classified(ScrewTarget target, bool isOut, bool isDropping, int tray, PressAction expected)
    {
        Assert.Equal(expected, ScrewdriverState.Classify(target, isOut, isDropping, tray));
    }

    [Fact]
    public void An_unscrew_ends_when_the_screw_is_out()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(1.0);
        state.Begin(false);
        Assert.True(state.IsHolding);
        Assert.False(state.IsRefitting);
        Assert.False(state.Advance(screw, 0.5));
        Assert.True(state.Advance(screw, 0.6));
        Assert.False(state.IsHolding);
    }

    [Fact]
    public void A_refit_ends_when_the_screw_is_back_in()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(1.0);
        screw.Hold(2);
        state.Begin(true);
        Assert.True(state.IsRefitting);
        Assert.False(state.Advance(screw, 0.5));
        Assert.True(state.Advance(screw, 0.6));
        Assert.False(state.IsHolding);
        Assert.Equal(0, screw.Progress);
    }

    [Fact]
    public void Letting_go_of_a_refit_cancels_it()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(1.0);
        screw.Hold(2);
        state.Begin(true);
        state.Advance(screw, 0.5);
        Assert.True(screw.IsRefitting);
        Assert.True(state.Release(screw));
        Assert.False(screw.IsRefitting);
        Assert.False(state.IsHolding);
        Assert.False(state.IsRefitting);
    }

    [Fact]
    public void Letting_go_of_an_unscrew_keeps_the_progress()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(1.0);
        state.Begin(false);
        state.Advance(screw, 0.5);
        Assert.False(state.Release(screw));
        Assert.Equal(0.5, screw.Progress, 6);
        Assert.False(state.IsHolding);
    }

    [Fact]
    public void Releasing_with_no_hold_does_nothing()
    {
        Assert.False(new ScrewdriverState().Release(new ScrewState(1.0)));
    }

    [Fact]
    public void Advancing_with_no_hold_does_nothing()
    {
        var screw = new ScrewState(1.0);
        Assert.False(new ScrewdriverState().Advance(screw, 5));
        Assert.Equal(0, screw.Progress);
    }

    [Fact]
    public void A_missing_screw_is_refused()
    {
        var state = new ScrewdriverState();
        Assert.Throws<ArgumentNullException>(() => state.Release(null!));
        Assert.Throws<ArgumentNullException>(() => state.Advance(null!, 1));
    }
}
