using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewStateTests
{
    // The hold time the setting defaults to, and the two ends of its range, in seconds.
    private const double DefaultHold = 1.0;
    private const double QuickHold = 0.8;
    private const double SlowHold = 1.2;

    // A part of the hold, short enough that two of them together still leave the screw in.
    private const double Part = 0.25;

    // Most of a hold: one more of them finishes the removal.
    private const double MostOfHold = 0.9;

    // A time held that is short of the whole hold, on any screw in these tests.
    private const double ShortHold = 0.4;

    // The same time held on a slow and a quick screw: short of the whole hold on both, so the two differ in progress.
    private const double SameHeldTime = 0.6;

    // A part of a put-back hold, then let go: short of the whole, so the screw is still showing.
    private const double PartialRefit = 0.6;

    [Fact]
    public void The_default_hold_is_inside_the_allowed_range()
    {
        Assert.InRange(ScrewState.DefaultHoldSeconds, ScrewState.MinHoldSeconds, ScrewState.MaxHoldSeconds);
        Assert.Equal(DefaultHold, ScrewState.DefaultHoldSeconds);
        Assert.True(ScrewState.ParseHold(ScrewState.DefaultHoldSeconds).IsValid);
    }

    [Theory]
    [InlineData(0.79)]
    [InlineData(1.21)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_hold_outside_the_allowed_range_is_refused_naming_the_setting(double seconds)
    {
        var parsed = ScrewState.ParseHold(seconds);
        Assert.False(parsed.IsValid);
        Assert.Contains(ScrewState.HoldSetting, parsed.Error);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScrewState(seconds));
        Assert.Throws<InvalidOperationException>(() => parsed.Value);
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.2)]
    public void The_ends_of_the_range_are_allowed(double seconds)
    {
        Assert.Equal(seconds, ScrewState.ParseHold(seconds).Value);
    }

    [Fact]
    public void A_new_screw_is_fully_in()
    {
        var screw = new ScrewState(1.0);
        Assert.Equal(0, screw.Progress);
        Assert.False(screw.IsOut);
        Assert.Equal(0, screw.Turns);
        Assert.Equal(0, screw.Withdrawal);
    }

    [Fact]
    public void Holding_turns_and_withdraws_in_step_with_the_hold()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(Part);
        Assert.Equal(Part, screw.Progress, TestValues.TightPrecision);
        Assert.Equal(Part * ScrewState.TurnsToRemove, screw.Turns, TestValues.TightPrecision);
        Assert.Equal(Part * ScrewState.WithdrawMetres, screw.Withdrawal, TestValues.TightPrecision);
        screw.Hold(Part);
        Assert.Equal(Part + Part, screw.Progress, TestValues.TightPrecision);
        Assert.False(screw.IsOut);
    }

    [Fact]
    public void A_part_hold_keeps_its_progress_and_the_rest_finishes_it()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(Part);
        // Letting go is simply not calling Hold: nothing resets.
        Assert.Equal(Part, screw.Progress, TestValues.TightPrecision);
        screw.Hold(1 - Part);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Progress);
    }

    [Fact]
    public void The_hold_length_sets_the_speed()
    {
        var slow = new ScrewState(SlowHold);
        var quick = new ScrewState(QuickHold);
        slow.Hold(SameHeldTime);
        quick.Hold(SameHeldTime);
        Assert.Equal(SameHeldTime / SlowHold, slow.Progress, TestValues.TightPrecision);
        Assert.Equal(SameHeldTime / QuickHold, quick.Progress, TestValues.TightPrecision);
    }

    [Fact]
    public void Removed_is_raised_once_and_progress_stops_at_one()
    {
        var screw = new ScrewState(1.0);
        var times = 0;
        screw.Removed += () => times++;
        screw.Hold(MostOfHold);
        Assert.Equal(0, times);
        screw.Hold(MostOfHold);
        screw.Hold(MostOfHold);
        Assert.Equal(1, times);
        Assert.Equal(1, screw.Progress);
        Assert.Equal(ScrewState.TurnsToRemove, screw.Turns);
    }

    [Fact]
    public void A_hold_of_no_time_or_less_changes_nothing()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(0);
        screw.Hold(-Part);
        Assert.Equal(0, screw.Progress);
    }

    private static ScrewState Out(double hold = 1.0)
    {
        var screw = new ScrewState(hold);
        screw.Hold(hold);
        return screw;
    }

    [Fact]
    public void A_screw_that_is_in_cannot_be_put_back()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(ShortHold);
        screw.Refit(1.0);
        Assert.False(screw.IsRefitting);
        Assert.Equal(ShortHold, screw.Progress, TestValues.TightPrecision);
    }

    [Fact]
    public void Putting_a_screw_back_winds_it_in_while_held_and_completes_after_a_full_hold()
    {
        var screw = Out();
        var refitted = 0;
        screw.Refitted += () => refitted++;
        screw.Refit(Part);
        Assert.True(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(1 - Part, screw.Shown, TestValues.TightPrecision);
        Assert.Equal((1 - Part) * ScrewState.TurnsToRemove, screw.Turns, TestValues.TightPrecision);
        Assert.Equal((1 - Part) * ScrewState.WithdrawMetres, screw.Withdrawal, TestValues.TightPrecision);
        Assert.Equal(0, refitted);

        screw.Refit(1 - Part);
        Assert.Equal(1, refitted);
        Assert.False(screw.IsOut);
        Assert.False(screw.IsRefitting);
        Assert.Equal(0, screw.Progress);
        Assert.Equal(0, screw.Turns);
    }

    [Fact]
    public void Letting_go_of_a_put_back_leaves_the_screw_out_and_the_next_try_starts_over()
    {
        var screw = Out();
        var refitted = 0;
        screw.Refitted += () => refitted++;
        screw.Refit(PartialRefit);
        screw.CancelRefit();
        Assert.False(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Shown);
        screw.Refit(PartialRefit);
        Assert.Equal(0, refitted);
        Assert.Equal(1 - PartialRefit, screw.Shown, TestValues.TightPrecision);
    }

    [Fact]
    public void A_put_back_hold_of_no_time_does_nothing_and_the_hold_length_is_the_setting()
    {
        var screw = Out(QuickHold);
        screw.Refit(0);
        screw.Refit(-1);
        Assert.False(screw.IsRefitting);
        screw.Refit(ShortHold);
        Assert.Equal(ShortHold / QuickHold, screw.RefitProgress, TestValues.TightPrecision);
    }

    [Fact]
    public void A_screw_put_back_can_be_undone_again()
    {
        var screw = Out();
        screw.Refit(1.0);
        var removed = 0;
        screw.Removed += () => removed++;
        screw.Hold(1.0);
        Assert.True(screw.IsOut);
        Assert.Equal(1, removed);
    }
}
