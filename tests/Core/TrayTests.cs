using System.Collections.Generic;
using PcShop.Core.Workbench;
using Xunit;

namespace PcShop.Core.Tests;

public class TrayTests
{
    // More screws than any case has (a case has about a dozen): the tray has no limit for now (Kieron, 21 Dec 2026).
    private const int ManyScrews = 50;
    private const int TwoScrews = 2;
    private const int ThreeScrews = 3;

    [Fact]
    public void A_new_tray_is_empty_and_says_so()
    {
        var tray = new Tray();
        Assert.Equal(0, tray.Count);
        Assert.Equal("Tray: 0", tray.Text);
    }

    [Fact]
    public void Adding_counts_up_with_no_limit_and_raises_Changed()
    {
        var tray = new Tray();
        var seen = new List<int>();
        tray.Changed += seen.Add;
        for (var n = 0; n < ManyScrews; n++)
        {
            tray.Add();
        }

        Assert.Equal(ManyScrews, tray.Count);
        Assert.Equal($"Tray: {ManyScrews}", tray.Text);
        Assert.Equal(ManyScrews, seen.Count);
        Assert.Equal(ManyScrews, seen[^1]);
    }

    [Fact]
    public void Taking_one_out_counts_down_to_empty_and_raises_Changed()
    {
        var tray = new Tray();
        for (var n = 0; n < TwoScrews; n++)
        {
            tray.Add();
        }

        var seen = new List<int>();
        tray.Changed += seen.Add;
        Assert.True(tray.TryTake());
        Assert.True(tray.TryTake());
        Assert.False(tray.TryTake());
        Assert.Equal(0, tray.Count);
        Assert.Equal("Tray: 0", tray.Text);
        Assert.Equal(new[] { 1, 0 }, seen);
    }

    [Fact]
    public void A_screw_beyond_the_old_count_can_be_taken_back_out()
    {
        var tray = new Tray();
        for (var n = 0; n < ThreeScrews; n++)
        {
            tray.Add();
        }

        Assert.True(tray.TryTake());
        Assert.Equal(TwoScrews, tray.Count);
    }
}
