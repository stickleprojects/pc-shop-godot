using System;
using Xunit;

namespace PcShop.Core.Tests;

public class ScrewDropTests
{
    [Fact]
    public void Does_nothing_until_started()
    {
        var drop = new ScrewDrop();
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Advance(10);
        Assert.False(drop.IsFalling);
        Assert.Equal(0, landed);
        Assert.Equal(0, drop.Along);
    }

    [Fact]
    public void Falls_slowly_then_faster_and_lands_once_when_its_time_is_up()
    {
        var drop = new ScrewDrop(0.4);
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        Assert.True(drop.IsFalling);
        drop.Advance(0.2);
        Assert.Equal(0.25, drop.Along, 6);
        Assert.Equal(0, landed);
        drop.Advance(0.1);
        Assert.Equal(0.5625, drop.Along, 6);
        Assert.True(drop.IsFalling);
        drop.Advance(0.5);
        Assert.False(drop.IsFalling);
        Assert.Equal(1, drop.Along);
        Assert.Equal(1, landed);
        drop.Advance(1);
        Assert.Equal(1, landed);
    }

    [Fact]
    public void Starting_again_during_a_fall_changes_nothing_and_a_new_fall_can_follow_a_landing()
    {
        var drop = new ScrewDrop(0.4);
        var landed = 0;
        drop.Landed += () => landed++;
        drop.Start();
        drop.Advance(0.2);
        drop.Start();
        Assert.Equal(0.5, drop.Elapsed, 6);
        drop.Advance(0.4);
        drop.Start();
        Assert.True(drop.IsFalling);
        Assert.Equal(0, drop.Along);
        drop.Advance(0.4);
        Assert.Equal(2, landed);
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
