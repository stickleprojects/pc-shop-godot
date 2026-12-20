using System;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewStateTests
{
    // The hold time the setting defaults to, and the two ends of its range, in seconds.
    private const double DefaultHold = ScrewState.DefaultHoldSeconds;
    private const double QuickHold = ScrewState.MinHoldSeconds;
    private const double SlowHold = ScrewState.MaxHoldSeconds;

    // A share of a hold that is under a half, so that two of them together still leave the screw in.
    private const double Part = 0.25;

    // Most of a hold: one more Part finishes the removal.
    private const double MostOfHold = 1 - Part;

    // How far outside the allowed hold times a time is, to be refused.
    private const double JustOutside = 0.01;

    // A time held that is short of the whole hold on every screw in these tests: part of the quickest hold there is.
    private const double ShortHold = QuickHold * 0.5;

    // The same time held on a slow and a quick screw: short of the quick hold, so of both, and the two differ in progress.
    private const double SameHeldTime = QuickHold * MostOfHold;

    // A time of a put-back hold, then let go: short of the whole hold, but two of them would be more than a whole one.
    private const double PartialRefit = DefaultHold * MostOfHold;

    [Fact]
    public void The_default_hold_is_inside_the_allowed_range()
    {
        Assert.InRange(ScrewState.DefaultHoldSeconds, ScrewState.MinHoldSeconds, ScrewState.MaxHoldSeconds);
        Assert.True(ScrewState.ParseHold(ScrewState.DefaultHoldSeconds).IsValid);
    }

    [Theory]
    [InlineData(ScrewState.MinHoldSeconds - JustOutside)]
    [InlineData(ScrewState.MaxHoldSeconds + JustOutside)]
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
    [InlineData(ScrewState.MinHoldSeconds)]
    [InlineData(ScrewState.MaxHoldSeconds)]
    public void The_ends_of_the_range_are_allowed(double seconds)
    {
        Assert.Equal(seconds, ScrewState.ParseHold(seconds).Value);
    }

    [Fact]
    public void A_new_screw_is_fully_in()
    {
        var screw = new ScrewState(DefaultHold);
        Assert.Equal(0, screw.Progress);
        Assert.False(screw.IsOut);
        Assert.Equal(0, screw.Turns);
        Assert.Equal(0, screw.Withdrawal);
    }

    [Fact]
    public void Holding_turns_and_withdraws_in_step_with_the_hold()
    {
        var screw = new ScrewState(DefaultHold);
        screw.Hold(Part * DefaultHold);
        Assert.Equal(Part, screw.Progress, TestValues.TightPrecision);
        Assert.Equal(Part * ScrewState.TurnsToRemove, screw.Turns, TestValues.TightPrecision);
        Assert.Equal(Part * ScrewState.WithdrawMetres, screw.Withdrawal, TestValues.TightPrecision);
        screw.Hold(Part * DefaultHold);
        Assert.True(Part + Part < 1);
        Assert.Equal(Part + Part, screw.Progress, TestValues.TightPrecision);
        Assert.False(screw.IsOut);
    }

    [Fact]
    public void A_part_hold_keeps_its_progress_and_the_rest_finishes_it()
    {
        var screw = new ScrewState(DefaultHold);
        screw.Hold(Part * DefaultHold);
        // Letting go is simply not calling Hold: nothing resets.
        Assert.Equal(Part, screw.Progress, TestValues.TightPrecision);
        screw.Hold((1 - Part) * DefaultHold);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Progress);
    }

    [Fact]
    public void The_hold_length_sets_the_speed()
    {
        var slow = new ScrewState(SlowHold);
        var quick = new ScrewState(QuickHold);
        Assert.True(SameHeldTime < QuickHold);
        slow.Hold(SameHeldTime);
        quick.Hold(SameHeldTime);
        Assert.Equal(SameHeldTime / SlowHold, slow.Progress, TestValues.TightPrecision);
        Assert.Equal(SameHeldTime / QuickHold, quick.Progress, TestValues.TightPrecision);
    }

    [Fact]
    public void Removed_is_raised_once_and_progress_stops_at_one()
    {
        var screw = new ScrewState(DefaultHold);
        var times = 0;
        screw.Removed += () => times++;
        screw.Hold(MostOfHold * DefaultHold);
        Assert.Equal(0, times);
        screw.Hold(MostOfHold * DefaultHold);
        screw.Hold(MostOfHold * DefaultHold);
        Assert.Equal(1, times);
        Assert.Equal(1, screw.Progress);
        Assert.Equal(ScrewState.TurnsToRemove, screw.Turns);
    }

    [Fact]
    public void A_hold_of_no_time_or_less_changes_nothing()
    {
        var screw = new ScrewState(DefaultHold);
        screw.Hold(0);
        screw.Hold(-Part * DefaultHold);
        Assert.Equal(0, screw.Progress);
    }

    private static ScrewState Out(double hold = DefaultHold)
    {
        var screw = new ScrewState(hold);
        screw.Hold(hold);
        return screw;
    }

    [Fact]
    public void A_screw_that_is_in_cannot_be_put_back()
    {
        var screw = new ScrewState(DefaultHold);
        screw.Hold(ShortHold);
        screw.Refit(DefaultHold);
        Assert.False(screw.IsRefitting);
        Assert.Equal(ShortHold / DefaultHold, screw.Progress, TestValues.TightPrecision);
    }

    [Fact]
    public void Putting_a_screw_back_winds_it_in_while_held_and_completes_after_a_full_hold()
    {
        var screw = Out();
        var refitted = 0;
        screw.Refitted += () => refitted++;
        screw.Refit(Part * DefaultHold);
        Assert.True(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(1 - Part, screw.Shown, TestValues.TightPrecision);
        Assert.Equal((1 - Part) * ScrewState.TurnsToRemove, screw.Turns, TestValues.TightPrecision);
        Assert.Equal((1 - Part) * ScrewState.WithdrawMetres, screw.Withdrawal, TestValues.TightPrecision);
        Assert.Equal(0, refitted);

        screw.Refit((1 - Part) * DefaultHold);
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
        Assert.True(PartialRefit + PartialRefit > DefaultHold);
        screw.Refit(PartialRefit);
        screw.CancelRefit();
        Assert.False(screw.IsRefitting);
        Assert.True(screw.IsOut);
        Assert.Equal(1, screw.Shown);
        screw.Refit(PartialRefit);
        Assert.Equal(0, refitted);
        Assert.Equal(1 - (PartialRefit / DefaultHold), screw.Shown, TestValues.TightPrecision);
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
        screw.Refit(DefaultHold);
        var removed = 0;
        screw.Removed += () => removed++;
        screw.Hold(DefaultHold);
        Assert.True(screw.IsOut);
        Assert.Equal(1, removed);
    }

    // A hold setting beyond the longest the setting's range allows.
    private const double OutOfRangeHold = ScrewState.MaxHoldSeconds + JustOutside;

    // A fraction of a full hold: more than nothing and short of the screw coming out.
    private const double PartOfHold = 0.5;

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
        Assert.Equal(screw.Turns * Math.Tau, screw.TurnRadians, TestValues.TightPrecision);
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
