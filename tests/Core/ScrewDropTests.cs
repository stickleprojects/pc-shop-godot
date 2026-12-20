using System;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewDropTests
{
    // How long a fall takes in these tests: the length a fall has unless one is given, passed in so that the tests set it themselves.
    private const double FallSeconds = ScrewDrop.DefaultSeconds;

    // A time well past a fall, for the drop that has nothing falling.
    private const double LongTime = FallSeconds * TestValues.WellPast;

    // Shares of the fall's time, one after the other: together they stay short of the whole fall.
    private const double FirstShare = 0.5;
    private const double FurtherShare = 0.25;

    [Fact]
    public void Does_nothing_until_started()
    {
        var drop = new ScrewDrop();
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Advance(LongTime);
        Assert.False(drop.IsFalling);
        Assert.Equal(0, landed);
        Assert.Equal(0, drop.Along);
    }

    [Fact]
    public void Falls_slowly_then_faster_and_lands_once_when_its_time_is_up()
    {
        var drop = new ScrewDrop(FallSeconds);
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        Assert.True(drop.IsFalling);
        drop.Advance(FallSeconds * FirstShare);
        // The fall speeds up: the distance is the square of the share of the time taken.
        Assert.Equal(FirstShare * FirstShare, drop.Along, TestValues.Precision);
        Assert.Equal(0, landed);
        drop.Advance(FallSeconds * FurtherShare);
        Assert.Equal((FirstShare + FurtherShare) * (FirstShare + FurtherShare), drop.Along, TestValues.Precision);
        Assert.True(drop.IsFalling);
        // More than the fall has left.
        drop.Advance(FallSeconds);
        Assert.False(drop.IsFalling);
        Assert.Equal(1, drop.Along);
        Assert.Equal(1, landed);
        drop.Advance(FallSeconds);
        Assert.Equal(1, landed);
    }

    [Fact]
    public void Starting_again_during_a_fall_changes_nothing_and_a_new_fall_can_follow_a_landing()
    {
        var drop = new ScrewDrop(FallSeconds);
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        drop.Advance(FallSeconds * FirstShare);
        drop.Start();
        Assert.Equal(FirstShare, drop.Elapsed, TestValues.Precision);
        drop.Advance(FallSeconds);
        var landedByFirstFall = landed;
        Assert.Equal(1, landedByFirstFall);
        drop.Start();
        Assert.True(drop.IsFalling);
        Assert.Equal(0, drop.Along);
        drop.Advance(FallSeconds);
        Assert.Equal(landedByFirstFall + 1, landed);
    }

    [Fact]
    public void Ignores_non_positive_time_and_refuses_a_non_positive_duration()
    {
        var drop = new ScrewDrop();
        drop.Start();
        drop.Advance(0);
        drop.Advance(-1);
        Assert.Equal(0, drop.Elapsed);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScrewDrop(0));
    }

    [Fact]
    public void With_nowhere_to_fly_to_the_screw_lands_at_once_and_never_falls()
    {
        var drop = new ScrewDrop();
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start(hasTarget: false);
        Assert.Equal(1, landed);
        Assert.False(drop.IsFalling);
        Assert.Equal(0, drop.Along);
    }

    [Fact]
    public void With_nowhere_to_fly_to_a_fall_already_under_way_carries_on()
    {
        var drop = new ScrewDrop();
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        drop.Start(hasTarget: false);
        Assert.Equal(0, landed);
        Assert.True(drop.IsFalling);
    }
}
