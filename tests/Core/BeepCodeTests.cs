using System;
using System.Linq;
using PcShop.Core.Audio;
using Xunit;
using PcShop.Tools;

namespace PcShop.Core.Tests;

public class BeepCodeTests
{
    private const int Rate = 8000;

    // Timings of a test's own, in whole sample multiples at Rate so lengths are exact; not the shipped data's.
    private static readonly BeepTimings Timings = new(LongMs: 400, ShortMs: 120, GapMs: 80);

    // A loud square wave (never inside the silence band), a few samples long, so looping it is visible.
    private static readonly short[] Tone = [20000, 20000, -20000, -20000];

    private static double Seconds(int milliseconds) => milliseconds / FrameStats.MillisPerSecond;

    private static void AssertRuns(string pattern, params int[] lengthsMs)
    {
        var runs = ToneEnvelope.Measure(BeepCode.Render(Tone, pattern, Rate, Timings), Rate);
        Assert.Equal(lengthsMs.Length, runs.Count);
        for (var i = 0; i < lengthsMs.Length; i++)
        {
            Assert.Equal(Seconds(lengthsMs[i]), runs[i].Seconds, 1.0 / Rate);
        }
    }

    [Fact]
    public void One_long_two_short_has_those_tones_with_the_data_s_lengths()
    {
        AssertRuns("-..", Timings.LongMs, Timings.ShortMs, Timings.ShortMs);
    }

    [Fact]
    public void One_short_is_one_short_tone()
    {
        AssertRuns(".", Timings.ShortMs);
    }

    [Fact]
    public void Tones_are_separated_by_exactly_the_gap_and_the_buffer_ends_with_the_last_tone()
    {
        var buffer = BeepCode.Render(Tone, "..", Rate, Timings);
        var runs = ToneEnvelope.Measure(buffer, Rate);
        var gap = runs[1].StartSeconds - (runs[0].StartSeconds + runs[0].Seconds);
        Assert.Equal(Seconds(Timings.GapMs), gap, 1.0 / Rate);
        Assert.Equal(runs[1].StartSeconds + runs[1].Seconds, (double)buffer.Length / Rate, 1.0 / Rate);
    }

    [Fact]
    public void The_tone_loop_is_restarted_for_every_symbol()
    {
        var buffer = BeepCode.Render(Tone, "..", Rate, Timings);
        var secondStart = buffer.Length - (int)(Seconds(Timings.ShortMs) * Rate);
        Assert.Equal(Tone[0], buffer[0]);
        Assert.Equal(Tone[0], buffer[secondStart]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-x.")]
    [InlineData("- .")]
    public void A_bad_pattern_is_refused(string pattern)
    {
        Assert.False(BeepCode.IsValidPattern(pattern));
        Assert.Throws<ArgumentException>(() => BeepCode.Render(Tone, pattern, Rate, Timings));
    }

    [Fact]
    public void Patterns_of_long_and_short_are_valid()
    {
        Assert.All(new[] { "-", ".", "-..", "...-" }, p => Assert.True(BeepCode.IsValidPattern(p)));
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentException>(() => BeepCode.Render([], ".", Rate, Timings));
        Assert.Throws<ArgumentNullException>(() => BeepCode.Render(null!, ".", Rate, Timings));
        Assert.Throws<ArgumentNullException>(() => BeepCode.Render(Tone, ".", Rate, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => BeepCode.Render(Tone, ".", 0, Timings));
    }

    [Fact]
    public void A_pattern_renders_the_same_every_time()
    {
        Assert.True(BeepCode.Render(Tone, "-..", Rate, Timings).SequenceEqual(BeepCode.Render(Tone, "-..", Rate, Timings)));
    }
}
