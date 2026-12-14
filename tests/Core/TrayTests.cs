using System;
using System.Collections.Generic;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class TrayTests
{
    [Fact]
    public void A_new_tray_is_empty_and_says_so()
    {
        var tray = new Tray(5);
        Assert.Equal(0, tray.Count);
        Assert.Equal(5, tray.Capacity);
        Assert.Equal("Tray: 0", tray.Text);
    }

    [Fact]
    public void Adding_counts_up_to_the_capacity_and_raises_Changed()
    {
        var tray = new Tray(2);
        var seen = new List<int>();
        tray.Changed += seen.Add;
        Assert.True(tray.Add());
        Assert.True(tray.Add());
        Assert.False(tray.Add());
        Assert.Equal(2, tray.Count);
        Assert.Equal("Tray: 2", tray.Text);
        Assert.Equal(new[] { 1, 2 }, seen);
    }

    [Fact]
    public void A_negative_capacity_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tray(-1));
    }

    [Fact]
    public void A_tray_with_no_room_takes_nothing()
    {
        Assert.False(new Tray(0).Add());
    }

    [Fact]
    public void Taking_one_out_counts_down_to_empty_and_raises_Changed()
    {
        var tray = new Tray(3);
        tray.Add();
        tray.Add();
        var seen = new List<int>();
        tray.Changed += seen.Add;
        Assert.True(tray.TryTake());
        Assert.True(tray.TryTake());
        Assert.False(tray.TryTake());
        Assert.Equal(0, tray.Count);
        Assert.Equal("Tray: 0", tray.Text);
        Assert.Equal(new[] { 1, 0 }, seen);
    }
}
