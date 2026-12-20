using System;
using System.Linq;
using PcShop.Core;
using PcShop.Core.Audio;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

public class ToneEnvelopeTests
{
    private const int Rate = 1000;
    private const short Loud = 5000;
    private const int ToneSamples = 250; // many times the minimum gap's length, so a pause inside it is a real test
    private const short Quiet = 10; // under the default silence level: noise, not a tone

    private static short[] Samples(params (short Level, int Count)[] parts)
    {
        var list = new System.Collections.Generic.List<short>();
        foreach (var (level, count) in parts)
        {
            list.AddRange(new short[count].Select(_ => level));
        }

        return [.. list];
    }

    [Fact]
    public void Silence_has_no_tones()
    {
        Assert.Empty(ToneEnvelope.Measure(new short[Rate], Rate));
        Assert.Empty(ToneEnvelope.Measure([], Rate));
    }

    [Fact]
    public void Noise_below_the_silence_level_is_not_a_tone()
    {
        Assert.Empty(ToneEnvelope.Measure(Samples((Quiet, Rate)), Rate));
    }

    [Fact]
    public void Two_tones_are_found_with_start_and_length()
    {
        const int Lead = 100, First = 200, Gap = 50, Second = 100;
        var runs = ToneEnvelope.Measure(Samples((0, Lead), (Loud, First), (0, Gap), (-Loud, Second), (0, Lead)), Rate);
        Assert.Equal(
            [new ToneRun((double)Lead / Rate, (double)First / Rate), new ToneRun((double)(Lead + First + Gap) / Rate, (double)Second / Rate)],
            runs);
    }

    [Fact]
    public void A_pause_shorter_than_the_minimum_gap_stays_inside_one_tone()
    {
        var pause = (int)(ToneEnvelope.DefaultMinGapSeconds * Rate) - 1;
        var runs = ToneEnvelope.Measure(Samples((Loud, ToneSamples), (0, pause), (Loud, ToneSamples)), Rate);
        Assert.Single(runs);
    }

    [Fact]
    public void A_tone_running_to_the_end_of_the_buffer_is_closed()
    {
        var runs = ToneEnvelope.Measure(Samples((0, ToneSamples), (Loud, ToneSamples)), Rate);
        Assert.Single(runs);
        Assert.Equal((double)ToneSamples / Rate, runs[0].Seconds, 1.0 / Rate);
    }

    [Fact]
    public void The_most_negative_sample_counts_as_loud()
    {
        Assert.Single(ToneEnvelope.Measure([short.MinValue], Rate));
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentNullException>(() => ToneEnvelope.Measure(null!, Rate));
        Assert.Throws<ArgumentOutOfRangeException>(() => ToneEnvelope.Measure([], 0));
    }
}
