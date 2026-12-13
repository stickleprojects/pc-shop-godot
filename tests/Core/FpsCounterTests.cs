using System;
using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class FpsCounterTests
{
    [Fact]
    public void It_reads_zero_before_the_first_window_ends()
    {
        var counter = new FpsCounter();
        Assert.False(counter.Add(0.1));
        Assert.Equal(0, counter.Fps);
        Assert.Equal("0 fps 0.0 ms", counter.Text);
    }

    [Fact]
    public void It_averages_the_frames_of_a_window()
    {
        var counter = new FpsCounter();
        var renewed = false;
        for (var i = 0; i < 40; i++)
        {
            renewed = counter.Add(FpsCounter.IntervalSeconds / 40);
        }

        Assert.True(renewed);
        Assert.Equal(80, counter.Fps, 6);
        Assert.Equal(12.5, counter.FrameMs, 6);
        Assert.Equal("80 fps 12.5 ms", counter.Text);
    }

    [Fact]
    public void One_slow_frame_is_averaged_not_shown_alone()
    {
        var counter = new FpsCounter();
        counter.Add(0.4);
        Assert.True(counter.Add(0.1));
        Assert.Equal(4, counter.Fps, 6);
        Assert.Equal("4 fps 250.0 ms", counter.Text);
    }

    [Fact]
    public void Each_window_starts_afresh()
    {
        var counter = new FpsCounter();
        counter.Add(FpsCounter.IntervalSeconds);
        Assert.False(counter.Add(0.01));
        Assert.Equal(2, counter.Fps, 6);
        Assert.True(counter.Add(FpsCounter.IntervalSeconds));
        Assert.Equal(2 / 0.51, counter.Fps, 6);
    }

    [Fact]
    public void The_rate_is_rounded_to_a_whole_number()
    {
        var counter = new FpsCounter();
        counter.Add(FpsCounter.IntervalSeconds * 2 / 163);
        for (var i = 0; i < 162; i++)
        {
            counter.Add(FpsCounter.IntervalSeconds * 2 / 163);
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
