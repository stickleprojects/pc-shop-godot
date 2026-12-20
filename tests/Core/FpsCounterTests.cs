using System;
using System.Globalization;
using System.Linq;
using PcShop.Core.Audio;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class FpsCounterTests
{
    // A guard on the loops that add frames until a window ends: a counter that never ends one fails instead of hanging.
    private const int MaxFrames = 1000;

    // A frame time that is the window interval split into a number of frames that is a power of two, so it is exact in binary
    // and the frames of a window add up with no rounding.
    private const double FramesPerEvenWindow = 32;
    private const double EvenFrameSeconds = FpsCounter.IntervalSeconds / FramesPerEvenWindow;

    // One slow frame and one short one that together fill a window: the slow one takes most of it, the short one the rest.
    private const double SlowShare = 0.8;
    private const double SlowFrame = FpsCounter.IntervalSeconds * SlowShare;
    private const double ShortFrame = FpsCounter.IntervalSeconds - SlowFrame;

    // A frame rate that does not divide the window interval into a whole number of frames: the rate at which a whole number of
    // frames fills the window, moved off it by an offset, which leaves the window a part of a frame over.
    private const double WholeFramesPerWindow = 30;
    private const double RateOffset = 1;
    private const double OddRate = (WholeFramesPerWindow / FpsCounter.IntervalSeconds) + RateOffset;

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
        Assert.Equal(EvenFrameSeconds * FrameStats.MillisPerSecond, counter.FrameMs, TestValues.Precision);
        Assert.Equal(Shown(1 / EvenFrameSeconds, EvenFrameSeconds * FrameStats.MillisPerSecond), counter.Text);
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
        Assert.Equal(averageFrameSeconds * FrameStats.MillisPerSecond, counter.FrameMs, TestValues.Precision);
        Assert.Equal(Shown(1 / averageFrameSeconds, averageFrameSeconds * FrameStats.MillisPerSecond), counter.Text);
    }

    [Fact]
    public void Each_window_starts_afresh()
    {
        var counter = new FpsCounter();
        var firstWindow = new[] { FpsCounter.IntervalSeconds };
        var secondWindow = new[] { ShortFrame, FpsCounter.IntervalSeconds };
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

        Assert.Equal(Shown(OddRate, FrameStats.MillisPerSecond / OddRate), counter.Text);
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
