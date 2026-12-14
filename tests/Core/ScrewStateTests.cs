using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewStateTests
{
    [Fact]
    public void The_default_hold_is_inside_the_allowed_range()
    {
        Assert.InRange(ScrewState.DefaultHoldSeconds, ScrewState.MinHoldSeconds, ScrewState.MaxHoldSeconds);
        Assert.Equal(1.0, ScrewState.DefaultHoldSeconds);
        Assert.True(ScrewState.ParseHold(ScrewState.DefaultHoldSeconds).IsValid);
    }

    [Theory]
    [InlineData(0.79)]
    [InlineData(1.21)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_hold_outside_0_8_to_1_2_seconds_is_refused_naming_the_setting(double seconds)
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
        screw.Hold(0.25);
        Assert.Equal(0.25, screw.Progress, 9);
        Assert.Equal(0.25 * ScrewState.TurnsToRemove, screw.Turns, 9);
        Assert.Equal(0.25 * ScrewState.WithdrawMetres, screw.Withdrawal, 9);
        screw.Hold(0.25);
        Assert.Equal(0.5, screw.Progress, 9);
        Assert.False(screw.IsOut);
    }

    [Fact]
    public void A_half_hold_keeps_its_progress_and_the_rest_finishes_it()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(0.5);
        // Letting go is simply not calling Hold: nothing resets.
        Assert.Equal(0.5, screw.Progress, 9);
        screw.Hold(0.5);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Progress);
    }

    [Fact]
    public void The_hold_length_sets_the_speed()
    {
        var slow = new ScrewState(1.2);
        var quick = new ScrewState(0.8);
        slow.Hold(0.6);
        quick.Hold(0.6);
        Assert.Equal(0.5, slow.Progress, 9);
        Assert.Equal(0.75, quick.Progress, 9);
    }

    [Fact]
    public void Removed_is_raised_once_and_progress_stops_at_one()
    {
        var screw = new ScrewState(1.0);
        var times = 0;
        screw.Removed += () => times++;
        screw.Hold(0.9);
        Assert.Equal(0, times);
        screw.Hold(0.5);
        screw.Hold(0.5);
        Assert.Equal(1, times);
        Assert.Equal(1, screw.Progress);
        Assert.Equal(ScrewState.TurnsToRemove, screw.Turns);
    }

    [Fact]
    public void A_hold_of_no_time_or_less_changes_nothing()
    {
        var screw = new ScrewState(1.0);
        screw.Hold(0);
        screw.Hold(-0.5);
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
        screw.Hold(0.4);
        screw.Refit(1.0);
        Assert.False(screw.IsRefitting);
        Assert.Equal(0.4, screw.Progress, 9);
    }

    [Fact]
    public void Putting_a_screw_back_winds_it_in_while_held_and_completes_after_a_full_hold()
    {
        var screw = Out();
        var refitted = 0;
        screw.Refitted += () => refitted++;
        screw.Refit(0.25);
        Assert.True(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(0.75, screw.Shown, 9);
        Assert.Equal(0.75 * ScrewState.TurnsToRemove, screw.Turns, 9);
        Assert.Equal(0.75 * ScrewState.WithdrawMetres, screw.Withdrawal, 9);
        Assert.Equal(0, refitted);

        screw.Refit(0.75);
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
        screw.Refit(0.6);
        screw.CancelRefit();
        Assert.False(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Shown);
        screw.Refit(0.6);
        Assert.Equal(0, refitted);
        Assert.Equal(0.4, screw.Shown, 9);
    }

    [Fact]
    public void A_put_back_hold_of_no_time_does_nothing_and_the_hold_length_is_the_setting()
    {
        var screw = Out(0.8);
        screw.Refit(0);
        screw.Refit(-1);
        Assert.False(screw.IsRefitting);
        screw.Refit(0.4);
        Assert.Equal(0.5, screw.RefitProgress, 9);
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

    // A hold setting far longer than the setting's range allows.
    private const double OutOfRangeHold = 5.0;

    // A fraction of a full hold: more than nothing and short of the screw coming out.
    private const double PartOfHold = 0.5;
    private const double Epsilon = 1e-9;

    [Fact]
    public void A_missing_hold_setting_gives_the_default_with_no_error()
    {
        Assert.Equal((ScrewState.DefaultHoldSeconds, (string?)null), ScrewState.HoldOrDefault(null));
    }

    [Fact]
    public void A_hold_setting_in_range_is_used()
    {
        Assert.Equal((ScrewState.MaxHoldSeconds, (string?)null), ScrewState.HoldOrDefault(ScrewState.MaxHoldSeconds));
    }

    [Fact]
    public void A_hold_setting_out_of_range_gives_the_default_and_says_why()
    {
        var (seconds, error) = ScrewState.HoldOrDefault(OutOfRangeHold);
        Assert.Equal(ScrewState.DefaultHoldSeconds, seconds);
        Assert.Contains(ScrewState.HoldSetting, error);
    }

    [Fact]
    public void A_screw_is_visible_until_it_is_out_and_a_refit_shows_it_again()
    {
        var screw = new ScrewState(ScrewState.DefaultHoldSeconds);
        Assert.True(screw.IsVisible);
        screw.Hold(ScrewState.DefaultHoldSeconds * PartOfHold);
        Assert.True(screw.IsVisible);
        screw.Hold(ScrewState.DefaultHoldSeconds);
        Assert.False(screw.IsVisible);
        screw.Refit(ScrewState.DefaultHoldSeconds * PartOfHold);
        Assert.True(screw.IsVisible);
    }

    [Fact]
    public void The_turn_in_radians_is_the_turns_times_a_full_circle()
    {
        var screw = new ScrewState(ScrewState.DefaultHoldSeconds);
        screw.Hold(ScrewState.DefaultHoldSeconds * PartOfHold);
        Assert.Equal(screw.Turns * Math.Tau, screw.TurnRadians, Epsilon);
        Assert.True(screw.TurnRadians > 0);
    }

    [Fact]
    public void The_hole_shows_only_for_a_screw_that_is_out_with_the_cover_on()
    {
        var screw = new ScrewState(ScrewState.DefaultHoldSeconds);
        Assert.False(screw.HoleShown(true));
        screw.Hold(ScrewState.DefaultHoldSeconds);
        Assert.True(screw.HoleShown(true));
        Assert.False(screw.HoleShown(false));
    }
}
