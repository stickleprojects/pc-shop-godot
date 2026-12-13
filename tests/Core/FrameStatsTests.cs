using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FrameStatsTests
{
    [Fact]
    public void The_average_is_frames_over_total_time_and_the_slowest_is_in_milliseconds()
    {
        var stats = FrameStats.Of(new[] { 0.010, 0.010, 0.020 });
        Assert.Equal(3, stats.Frames);
        Assert.Equal(75.0, stats.AverageFps, 6);
        Assert.Equal(20.0, stats.SlowestMs, 6);
    }

    [Fact]
    public void A_fast_run_with_no_slow_frame_meets_the_bar()
    {
        Assert.True(FrameStats.Of(new[] { 0.010, 0.012, 0.015 }).MeetsBar);
    }

    [Fact]
    public void A_slow_average_misses_the_bar()
    {
        Assert.False(FrameStats.Of(new[] { 0.018, 0.018, 0.018 }).MeetsBar);
    }

    [Fact]
    public void One_frame_over_25_ms_misses_the_bar_though_the_average_is_high()
    {
        var frames = new double[100];
        Array.Fill(frames, 0.008);
        frames[50] = 0.026;
        var stats = FrameStats.Of(frames);
        Assert.True(stats.AverageFps >= FrameStats.MinimumAverageFps);
        Assert.False(stats.MeetsBar);
    }

    [Fact]
    public void A_frame_of_exactly_25_ms_and_an_average_of_exactly_60_fps_meet_the_bar()
    {
        Assert.True(new FrameStats(60.0, 25.0, 10).MeetsBar);
        Assert.False(new FrameStats(59.9, 25.0, 10).MeetsBar);
        Assert.False(new FrameStats(60.0, 25.1, 10).MeetsBar);
    }

    [Fact]
    public void No_frames_is_an_empty_run_that_does_not_meet_the_bar()
    {
        var stats = FrameStats.Of(Array.Empty<double>());
        Assert.Equal(0, stats.Frames);
        Assert.False(stats.MeetsBar);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_frame_time_that_is_not_a_positive_number_is_rejected(double seconds)
    {
        Assert.Throws<ArgumentException>(() => FrameStats.Of(new[] { 0.01, seconds }));
    }

    [Fact]
    public void A_missing_list_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => FrameStats.Of(null!));
    }
}
