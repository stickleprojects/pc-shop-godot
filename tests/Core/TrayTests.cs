using System;
using System.Collections.Generic;
using PcShop.Core.Workbench;
using Xunit;

namespace PcShop.Core.Tests;

public class TrayTests
{
    // A tray's capacity, a small one that a test fills, and a larger one, with room for the two parts the test puts in.
    private const int Capacity = 5;
    private const int SmallCapacity = 2;
    private const int LargerCapacity = 3;

    [Fact]
    public void A_new_tray_is_empty_and_says_so()
    {
        var tray = new Tray(Capacity);
        Assert.Equal(0, tray.Count);
        Assert.Equal(Capacity, tray.Capacity);
        Assert.Equal("Tray: 0", tray.Text);
    }

    [Fact]
    public void Adding_counts_up_to_the_capacity_and_raises_Changed()
    {
        var tray = new Tray(SmallCapacity);
        var seen = new List<int>();
        tray.Changed += seen.Add;
        Assert.True(tray.Add());
        Assert.True(tray.Add());
        Assert.False(tray.Add());
        Assert.Equal(SmallCapacity, tray.Count);
        Assert.Equal("Tray: 2", tray.Text);
        Assert.Equal(new[] { 1, SmallCapacity }, seen);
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
        var tray = new Tray(LargerCapacity);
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
