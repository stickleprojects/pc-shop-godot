using System;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewDropTests
{
    // A fall that takes 0.4 s, and a long time with nothing falling.
    private const double FallSeconds = 0.4;
    private const double LongTime = 10;

    // Half the fall, then 0.1 s more (three quarters of it), then more than the fall has left.
    private const double HalfFallSeconds = 0.2;
    private const double ThenSeconds = 0.1;
    private const double PastTheEnd = 0.5;

    // The fall speeds up, so the distance is the square of the time taken: half the time is a quarter of the way,
    // three quarters of the time is 9/16 of it.
    private const double ElapsedAtHalf = 0.5;
    private const double AlongAtHalf = 0.25;
    private const double AlongAtThreeQuarters = 0.5625;

    // Two falls that each land.
    private const int TwoLandings = 2;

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
        drop.Advance(HalfFallSeconds);
        Assert.Equal(AlongAtHalf, drop.Along, TestValues.Precision);
        Assert.Equal(0, landed);
        drop.Advance(ThenSeconds);
        Assert.Equal(AlongAtThreeQuarters, drop.Along, TestValues.Precision);
        Assert.True(drop.IsFalling);
        drop.Advance(PastTheEnd);
        Assert.False(drop.IsFalling);
        Assert.Equal(1, drop.Along);
        Assert.Equal(1, landed);
        drop.Advance(1);
        Assert.Equal(1, landed);
    }

    [Fact]
    public void Starting_again_during_a_fall_changes_nothing_and_a_new_fall_can_follow_a_landing()
    {
        var drop = new ScrewDrop(FallSeconds);
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        drop.Advance(HalfFallSeconds);
        drop.Start();
        Assert.Equal(ElapsedAtHalf, drop.Elapsed, TestValues.Precision);
        drop.Advance(FallSeconds);
        drop.Start();
        Assert.True(drop.IsFalling);
        Assert.Equal(0, drop.Along);
        drop.Advance(FallSeconds);
        Assert.Equal(TwoLandings, landed);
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
}
