using System;
using System.Linq;
using PcShop.Core.Audio;
using PcShop.Core;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

public class WhirrCheckTests
{
    private const int Rate = 8000;
    private const int LoopSamples = Rate / 2; // a loop of half a second
    private const short Amplitude = 500; // the hum's level, and so its RMS
    private const int SamplesPerHalfCycle = 2; // the square hum: two samples up, two down
    private const int Phases = 2; // up and down
    private const int Halves = 2; // a recording is made of two halves, the second changed
    private const int ShortenedBy = 8; // an eighth of a loop: too little to hold a window
    private const int GapMs = 30;
    private const int MillisPerSecond = 1000;
    private const double LoudStepFactor = 2; // a doubled level is 6 dB
    private const int PadMs = 300; // quiet either side of the whirr in a recording
    private static readonly WavAudio Whirr = new(Rate, Loop(Amplitude));

    // A loop of a square hum: its RMS is its amplitude, and it never rests near zero long enough to count as a gap.
    private static short[] Loop(short amplitude) => [.. Enumerable.Range(0, LoopSamples).Select(i => (short)(i / SamplesPerHalfCycle % Phases == 0 ? amplitude : -amplitude))];

    private static short[] Silence(int milliseconds) => new short[milliseconds * Rate / MillisPerSecond];

    private static short[] Loops(int count, short amplitude = Amplitude) => [.. Enumerable.Range(0, count).SelectMany(_ => Loop(amplitude))];

    private static WavAudio Recording(params short[][] parts) => new(Rate, [.. Silence(PadMs), .. parts.SelectMany(part => part), .. Silence(PadMs)]);

    [Fact]
    public void Several_loops_of_the_whirr_pass_and_are_measured()
    {
        var result = WhirrCheck.Check(Recording(Loops(WhirrCheck.Loops)), Whirr);
        Assert.Empty(result.Problems);
        Assert.Equal(WhirrCheck.Loops * (double)LoopSamples / Rate, result.RunSeconds, TestValues.Precision);
        Assert.True(result.Windows > 0);
        Assert.True(result.MaxDeviationDecibels < WhirrCheck.SteadyToleranceDecibels);
        Assert.Empty(WhirrCheck.Verify(Recording(Loops(WhirrCheck.Loops)), Whirr));
    }

    [Fact]
    public void A_gap_where_the_loop_starts_again_fails()
    {
        var broken = Recording(Loops(WhirrCheck.Loops / Halves), Silence(GapMs), Loops(WhirrCheck.Loops / Halves));
        Assert.Contains(WhirrCheck.Verify(broken, Whirr), p => p.Contains("a gap of", StringComparison.Ordinal));
    }

    [Fact]
    public void A_step_in_loudness_fails_and_names_where()
    {
        var stepped = Recording(Loops(WhirrCheck.Loops / Halves), Loops(WhirrCheck.Loops / Halves, (short)(Amplitude * LoudStepFactor)));
        var problems = WhirrCheck.Verify(stepped, Whirr);
        Assert.Contains(problems, p => p.Contains("dB from its level", StringComparison.Ordinal));
    }

    [Fact]
    public void A_recording_that_is_too_short_fails()
    {
        Assert.Contains(WhirrCheck.Verify(Recording(Loops(WhirrCheck.Loops - 1)), Whirr), p => p.Contains("wanted at least", StringComparison.Ordinal));
    }

    [Fact]
    public void A_whirr_too_short_to_hold_a_window_fails()
    {
        var problems = WhirrCheck.Verify(Recording(Loop(Amplitude)[..(LoopSamples / ShortenedBy)]), Whirr);
        Assert.Contains(problems, p => p.Contains("too short to measure", StringComparison.Ordinal));
    }

    [Fact]
    public void A_silent_recording_fails()
    {
        var result = WhirrCheck.Check(new WavAudio(Rate, Silence(PadMs * Halves)), Whirr);
        Assert.Contains(result.Problems, p => p == "heard no whirr");
        Assert.Equal(0, result.Windows);
    }

    [Fact]
    public void Missing_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentNullException>(() => WhirrCheck.Check(null!, Whirr));
        Assert.Throws<ArgumentNullException>(() => WhirrCheck.Check(Whirr, null!));
    }
}
