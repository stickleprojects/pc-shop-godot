using System;
using System.Linq;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FrameStatsTests
{
    private const double MillisecondsPerSecond = 1000;

    // How far past the bar's limits a run is, to be just outside them: in frames per second, and in milliseconds.
    private const double JustPastLimit = 0.1;

    // How many times faster than the bar's minimum average rate a quick frame is, and how much longer a longer one is than a quick one.
    private const double Headroom = 2;
    private const double Stretch = 1.5;

    // A quick frame, well inside the bar: its rate is above the minimum with room to spare, and it is under the slowest-frame limit.
    private static readonly double QuickFrame = 1 / (FrameStats.MinimumAverageFps * Headroom);

    // A frame longer than a quick one but still inside the bar, to make a run's frames differ.
    private static readonly double LongerFrame = QuickFrame * Stretch;

    // A frame time whose rate is just under the minimum average, so a run of them misses the bar on its average alone.
    private static readonly double SlowAverageFrame = 1 / (FrameStats.MinimumAverageFps - JustPastLimit);

    // One frame just over the bar's slowest-frame limit.
    private static readonly double OverLimitFrame = (FrameStats.MaximumFrameMs + JustPastLimit) / MillisecondsPerSecond;

    // A long run of quick frames with one over-limit frame at a place inside it.
    private const int LongRun = 100;
    private const int OverLimitIndex = 50;

    // The run length does not matter to the bar.
    private const int AnyRunLength = 10;

    [Fact]
    public void The_average_is_frames_over_total_time_and_the_slowest_is_in_milliseconds()
    {
        var run = new[] { QuickFrame, QuickFrame, LongerFrame };
        var stats = FrameStats.Of(run);
        Assert.Equal(run.Length, stats.Frames);
        Assert.Equal(run.Length / run.Sum(), stats.AverageFps, TestValues.Precision);
        Assert.Equal(run.Max() * MillisecondsPerSecond, stats.SlowestMs, TestValues.Precision);
    }

    [Fact]
    public void A_fast_run_with_no_slow_frame_meets_the_bar()
    {
        Assert.True(FrameStats.Of(new[] { QuickFrame, LongerFrame, QuickFrame }).MeetsBar);
    }

    [Fact]
    public void A_slow_average_misses_the_bar()
    {
        Assert.False(FrameStats.Of(new[] { SlowAverageFrame, SlowAverageFrame, SlowAverageFrame }).MeetsBar);
    }

    [Fact]
    public void One_frame_over_the_limit_misses_the_bar_though_the_average_is_high()
    {
        var frames = new double[LongRun];
        Array.Fill(frames, QuickFrame);
        frames[OverLimitIndex] = OverLimitFrame;
        var stats = FrameStats.Of(frames);
        Assert.True(stats.AverageFps >= FrameStats.MinimumAverageFps);
        Assert.False(stats.MeetsBar);
    }

    [Fact]
    public void A_frame_exactly_at_the_limit_and_an_average_exactly_at_the_minimum_meet_the_bar()
    {
        Assert.True(new FrameStats(FrameStats.MinimumAverageFps, FrameStats.MaximumFrameMs, AnyRunLength).MeetsBar);
        Assert.False(new FrameStats(FrameStats.MinimumAverageFps - JustPastLimit, FrameStats.MaximumFrameMs, AnyRunLength).MeetsBar);
        Assert.False(new FrameStats(FrameStats.MinimumAverageFps, FrameStats.MaximumFrameMs + JustPastLimit, AnyRunLength).MeetsBar);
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
        Assert.Throws<ArgumentException>(() => FrameStats.Of(new[] { QuickFrame, seconds }));
    }

    [Fact]
    public void A_missing_list_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => FrameStats.Of(null!));
    }
}
