using System;
using System.Globalization;
using System.Linq;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FpsCounterTests
{
    private const double MillisecondsPerSecond = 1000;

    // A guard on the loops that add frames until a window ends: a counter that never ends one fails instead of hanging.
    private const int MaxFrames = 1000;

    // A frame time that is a whole fraction of the window interval and exact in binary, so the frames of a window add up with no rounding.
    private const double EvenFrameSeconds = 1.0 / 64;

    // One slow frame and one short one that together fill a window.
    private const double SlowFrame = 0.4;
    private const double ShortFrame = 0.1;

    // A little more time, to start the next window with.
    private const double JustAfterWindow = 0.01;

    // A frame rate that does not divide the window interval into a whole number of frames: a known rate (the bar's minimum)
    // moved off it by an offset, which leaves the window a part of a frame over.
    private const int RateOffset = 1;
    private const int OddRate = (int)FrameStats.MinimumAverageFps + RateOffset;

    // What the counter's text says for a rate and a frame time: the rate rounded, the frame time to a tenth of a millisecond.
    private static string Shown(double fps, double frameMs)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Math.Round(fps):0} fps {frameMs:0.0} ms");
    }

    // Adds frames of this length until a window ends; returns how many it took.
    private static int FillWindow(FpsCounter counter, double frameSeconds)
    {
        var frames = 0;
        bool renewed;
        do
        {
            renewed = counter.Add(frameSeconds);
            frames++;
        }
        while (!renewed && frames < MaxFrames);

        Assert.True(renewed);
        return frames;
    }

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
        var frames = FillWindow(counter, EvenFrameSeconds);

        // The window ended on the frame that reached the interval, so it holds that many frames of this length.
        Assert.Equal(frames / (frames * EvenFrameSeconds), counter.Fps, TestValues.Precision);
        Assert.Equal(EvenFrameSeconds * MillisecondsPerSecond, counter.FrameMs, TestValues.Precision);
        Assert.Equal(Shown(1 / EvenFrameSeconds, EvenFrameSeconds * MillisecondsPerSecond), counter.Text);
    }

    [Fact]
    public void One_slow_frame_is_averaged_not_shown_alone()
    {
        var counter = new FpsCounter();
        var window = new[] { SlowFrame, ShortFrame };
        var renewed = false;
        foreach (var frame in window)
        {
            renewed = counter.Add(frame);
        }

        Assert.True(renewed);
        var averageFrameSeconds = window.Sum() / window.Length;
        Assert.Equal(1 / averageFrameSeconds, counter.Fps, TestValues.Precision);
        Assert.Equal(averageFrameSeconds * MillisecondsPerSecond, counter.FrameMs, TestValues.Precision);
        Assert.Equal(Shown(1 / averageFrameSeconds, averageFrameSeconds * MillisecondsPerSecond), counter.Text);
    }

    [Fact]
    public void Each_window_starts_afresh()
    {
        var counter = new FpsCounter();
        var firstWindow = new[] { FpsCounter.IntervalSeconds };
        var secondWindow = new[] { JustAfterWindow, FpsCounter.IntervalSeconds };
        counter.Add(firstWindow[0]);
        Assert.False(counter.Add(secondWindow[0]));
        // The reading stays that of the window that ended.
        Assert.Equal(firstWindow.Length / firstWindow.Sum(), counter.Fps, TestValues.Precision);
        Assert.True(counter.Add(secondWindow[1]));
        Assert.Equal(secondWindow.Length / secondWindow.Sum(), counter.Fps, TestValues.Precision);
    }

    [Fact]
    public void The_rate_is_rounded_to_a_whole_number()
    {
        var counter = new FpsCounter();
        FillWindow(counter, 1.0 / OddRate);

        Assert.Equal(Shown(OddRate, MillisecondsPerSecond / OddRate), counter.Text);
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
