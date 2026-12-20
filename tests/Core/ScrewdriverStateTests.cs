using System;
using PcShop.Controller;
using PcShop.Core.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewdriverStateTests
{
    // The screw's hold time is the game's own default, not a copy of it.
    private const double HoldSeconds = ScrewState.DefaultHoldSeconds;

    // A step that leaves the hold unfinished: a part of it, so the screw is not yet out or back in.
    private const double PartShare = 0.5;
    private const double PartStep = HoldSeconds * PartShare;

    // A step that finishes the hold after the part step: the whole hold, more than what is left.
    private const double RestStep = HoldSeconds;

    // The progress is a quotient of doubles: it matches the share to this many decimal places.
    private const int ProgressPrecision = 6;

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
        var screw = new ScrewState(HoldSeconds);
        state.Begin(false);
        Assert.True(state.IsHolding);
        Assert.False(state.IsRefitting);
        Assert.False(state.Advance(screw, PartStep));
        Assert.True(state.Advance(screw, RestStep));
        Assert.False(state.IsHolding);
    }

    [Fact]
    public void A_refit_ends_when_the_screw_is_back_in()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(HoldSeconds);
        screw.Hold(HoldSeconds);
        state.Begin(true);
        Assert.True(state.IsRefitting);
        Assert.False(state.Advance(screw, PartStep));
        Assert.True(state.Advance(screw, RestStep));
        Assert.False(state.IsHolding);
        Assert.Equal(0, screw.Progress);
    }

    [Fact]
    public void Letting_go_of_a_refit_cancels_it()
    {
        var state = new ScrewdriverState();
        var screw = new ScrewState(HoldSeconds);
        screw.Hold(HoldSeconds);
        state.Begin(true);
        state.Advance(screw, PartStep);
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
        var screw = new ScrewState(HoldSeconds);
        state.Begin(false);
        state.Advance(screw, PartStep);
        Assert.False(state.Release(screw));
        Assert.Equal(PartShare, screw.Progress, ProgressPrecision);
        Assert.False(state.IsHolding);
    }

    [Fact]
    public void Releasing_with_no_hold_does_nothing()
    {
        Assert.False(new ScrewdriverState().Release(new ScrewState(HoldSeconds)));
    }

    [Fact]
    public void Advancing_with_no_hold_does_nothing()
    {
        var screw = new ScrewState(HoldSeconds);
        Assert.False(new ScrewdriverState().Advance(screw, HoldSeconds));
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
