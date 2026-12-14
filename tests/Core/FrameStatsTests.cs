using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FrameStatsTests
{
    // Frame times in seconds, named by their length in milliseconds.
    private const double EightMs = 0.008;
    private const double TenMs = 0.010;
    private const double TwelveMs = 0.012;
    private const double FifteenMs = 0.015;
    private const double EighteenMs = 0.018;
    private const double TwentyMs = 0.020;
    private const double TwentySixMs = 0.026;

    // The first test's run, 10 + 10 + 20 ms: 3 frames in 40 ms is 75 fps, and its slowest frame is 20 ms.
    private const int FramesInFirstRun = 3;
    private const double FirstRunAverageFps = 75.0;
    private const double FirstRunSlowestMs = 20.0;

    // A long run of quick frames with one frame over the 25 ms limit in the middle.
    private const int LongRun = 100;
    private const int SlowFrameIndex = 50;

    // The bar: an average of at least 60 fps and no frame over 25 ms. The run length does not matter to it.
    private const double BarFps = 60.0;
    private const double BarSlowestMs = 25.0;
    private const double JustUnderBarFps = 59.9;
    private const double JustOverBarMs = 25.1;
    private const int RunLength = 10;

    [Fact]
    public void The_average_is_frames_over_total_time_and_the_slowest_is_in_milliseconds()
    {
        var stats = FrameStats.Of(new[] { TenMs, TenMs, TwentyMs });
        Assert.Equal(FramesInFirstRun, stats.Frames);
        Assert.Equal(FirstRunAverageFps, stats.AverageFps, TestValues.Precision);
        Assert.Equal(FirstRunSlowestMs, stats.SlowestMs, TestValues.Precision);
    }

    [Fact]
    public void A_fast_run_with_no_slow_frame_meets_the_bar()
    {
        Assert.True(FrameStats.Of(new[] { TenMs, TwelveMs, FifteenMs }).MeetsBar);
    }

    [Fact]
    public void A_slow_average_misses_the_bar()
    {
        Assert.False(FrameStats.Of(new[] { EighteenMs, EighteenMs, EighteenMs }).MeetsBar);
    }

    [Fact]
    public void One_frame_over_25_ms_misses_the_bar_though_the_average_is_high()
    {
        var frames = new double[LongRun];
        Array.Fill(frames, EightMs);
        frames[SlowFrameIndex] = TwentySixMs;
        var stats = FrameStats.Of(frames);
        Assert.True(stats.AverageFps >= FrameStats.MinimumAverageFps);
        Assert.False(stats.MeetsBar);
    }

    [Fact]
    public void A_frame_of_exactly_25_ms_and_an_average_of_exactly_60_fps_meet_the_bar()
    {
        Assert.True(new FrameStats(BarFps, BarSlowestMs, RunLength).MeetsBar);
        Assert.False(new FrameStats(JustUnderBarFps, BarSlowestMs, RunLength).MeetsBar);
        Assert.False(new FrameStats(BarFps, JustOverBarMs, RunLength).MeetsBar);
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
        Assert.Throws<ArgumentException>(() => FrameStats.Of(new[] { TenMs, seconds }));
    }

    [Fact]
    public void A_missing_list_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => FrameStats.Of(null!));
    }
}
