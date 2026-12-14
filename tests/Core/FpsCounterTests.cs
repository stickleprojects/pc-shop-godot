using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FpsCounterTests
{
    // A window of 40 equal frames: its average, 40 frames in the interval (half a second), is 80 fps and 12.5 ms a frame.
    private const int FramesInWindow = 40;
    private const double FullWindowFps = 80;
    private const double FrameMsInWindow = 12.5;

    // One slow frame and one short one fill a window: 2 frames in half a second is 4 fps.
    private const double SlowFrame = 0.4;
    private const double ShortFrame = 0.1;
    private const double SlowWindowFps = 4;

    // One frame, then a little more time: the new window holds the frame times since the last one ended.
    private const double JustAfterWindow = 0.01;
    private const double OneFrameFps = 2;
    private const int TwoFrames = 2;

    // 163 frames in a second is not a whole number of frames per interval; the interval is half a second.
    private const int OddRate = 163;
    private const int IntervalsPerSecond = 2;

    [Fact]
    public void It_reads_zero_before_the_first_window_ends()
    {
        var counter = new FpsCounter();
        Assert.False(counter.Add(ShortFrame));
        Assert.Equal(0, counter.Fps);
        Assert.Equal("0 fps 0.0 ms", counter.Text);
    }

    [Fact]
    public void It_averages_the_frames_of_a_window()
    {
        var counter = new FpsCounter();
        var renewed = false;
        for (var i = 0; i < FramesInWindow; i++)
        {
            renewed = counter.Add(FpsCounter.IntervalSeconds / FramesInWindow);
        }

        Assert.True(renewed);
        Assert.Equal(FullWindowFps, counter.Fps, TestValues.Precision);
        Assert.Equal(FrameMsInWindow, counter.FrameMs, TestValues.Precision);
        Assert.Equal("80 fps 12.5 ms", counter.Text);
    }

    [Fact]
    public void One_slow_frame_is_averaged_not_shown_alone()
    {
        var counter = new FpsCounter();
        counter.Add(SlowFrame);
        Assert.True(counter.Add(ShortFrame));
        Assert.Equal(SlowWindowFps, counter.Fps, TestValues.Precision);
        Assert.Equal("4 fps 250.0 ms", counter.Text);
    }

    [Fact]
    public void Each_window_starts_afresh()
    {
        var counter = new FpsCounter();
        counter.Add(FpsCounter.IntervalSeconds);
        Assert.False(counter.Add(JustAfterWindow));
        Assert.Equal(OneFrameFps, counter.Fps, TestValues.Precision);
        Assert.True(counter.Add(FpsCounter.IntervalSeconds));
        Assert.Equal(TwoFrames / (FpsCounter.IntervalSeconds + JustAfterWindow), counter.Fps, TestValues.Precision);
    }

    [Fact]
    public void The_rate_is_rounded_to_a_whole_number()
    {
        var counter = new FpsCounter();
        counter.Add(FpsCounter.IntervalSeconds * IntervalsPerSecond / OddRate);
        for (var i = 0; i < OddRate - 1; i++)
        {
            counter.Add(FpsCounter.IntervalSeconds * IntervalsPerSecond / OddRate);
        }

        Assert.Equal("163 fps 6.1 ms", counter.Text);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_bad_frame_time_is_refused(double seconds)
    {
        Assert.Throws<ArgumentException>(() => new FpsCounter().Add(seconds));
    }
}
