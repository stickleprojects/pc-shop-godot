using System;
using System.Collections.Generic;
using System.Globalization;
using PcShop.Core;
using PcShop.Core.Audio;

namespace PcShop.Tools;

/// <summary>
/// What the audio check decides about the whirr alone (AC14b): whether a recording of the fan loop playing for <see cref="Loops"/> loops
/// is one unbroken sound, as long as that, and as loud as the whirr file in every window of it. The loop's own joins fall inside it, so a
/// gap or a step where the loop starts again fails.
/// </summary>
public static class WhirrCheck
{
    /// <summary>How many times the loop is played in the check's recording: several, so that the joins between loops are in it.</summary>
    public const int Loops = 4;

    /// <summary>
    /// How far a window's loudness may be from the whirr file's, in decibels. Chosen, not derived: a window of half a second holds
    /// many cycles of the hum and the noise, so a steady whirr varies by a fraction of a decibel; a step of this size is heard as a change.
    /// </summary>
    public const double SteadyToleranceDecibels = 1.5;

    /// <summary>How long the windows are that loudness is measured in, in seconds. Chosen, not derived: many cycles of the lowest hum, and several windows to every loop.</summary>
    public const double WindowSeconds = 0.5;

    /// <summary>How much shorter than <see cref="Loops"/> loops the recording may be, in seconds: the sound server's mix buffer, as the tone checks' tolerance.</summary>
    public const double LengthToleranceSeconds = 0.1;

    /// <summary>The start and the end of the whirr left out of the windows, in seconds: the sound server starts and stops it in steps of its buffer.</summary>
    public const double EdgeSeconds = 0.1;

    // Chosen, not derived: a silence this long inside the whirr is a gap anyone could hear; a zero crossing is far shorter.
    private const double GapSeconds = 0.01;

    /// <summary>What <see cref="Check"/> measured and found.</summary>
    /// <param name="Problems">What is wrong, none when the recording passes.</param>
    /// <param name="RunSeconds">How long the whirr was heard, from the first sound to the last.</param>
    /// <param name="Windows">How many windows its loudness was measured in.</param>
    /// <param name="MaxDeviationDecibels">The largest distance of any window from the whirr file's loudness.</param>
    public sealed record Result(IReadOnlyList<string> Problems, double RunSeconds, int Windows, double MaxDeviationDecibels);

    /// <summary>The problems found in <paramref name="recording"/> of the loop <paramref name="whirr"/> played <see cref="Loops"/> times; none when it passes.</summary>
    public static IReadOnlyList<string> Verify(WavAudio recording, WavAudio whirr) => Check(recording, whirr).Problems;

    /// <summary>The problems found and what was measured.</summary>
    public static Result Check(WavAudio recording, WavAudio whirr)
    {
        ArgumentNullException.ThrowIfNull(recording);
        ArgumentNullException.ThrowIfNull(whirr);
        var problems = new List<string>();
        var rate = recording.SampleRate;
        var runs = ToneEnvelope.Measure(recording.Samples, rate, minGapSeconds: GapSeconds);
        if (runs.Count == 0)
        {
            problems.Add("heard no whirr");
            return new Result(problems, 0, 0, 0);
        }

        var (start, end) = (runs[0].StartSeconds, runs[^1].StartSeconds + runs[^1].Seconds);
        for (var i = 1; i < runs.Count; i++)
        {
            var gapStart = runs[i - 1].StartSeconds + runs[i - 1].Seconds;
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"the whirr has a gap of {runs[i].StartSeconds - gapStart:0.000} s at {gapStart - start:0.000} s into it"));
        }

        var wanted = (Loops * whirr.Samples.Length / (double)whirr.SampleRate) - LengthToleranceSeconds;
        if (end - start < wanted)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"the whirr lasted {end - start:0.000} s, wanted at least {wanted:0.000} s ({Loops} loops)"));
        }

        var (windows, worst) = Windows(recording, whirr, (int)(start * rate), (int)(end * rate), problems);
        return new Result(problems, end - start, windows, worst);
    }

    // Measures every whole window between the trimmed edges against the whirr file's RMS, and says which ones are off.
    private static (int Windows, double Worst) Windows(WavAudio recording, WavAudio whirr, int first, int last, List<string> problems)
    {
        var rate = recording.SampleRate;
        var size = (int)(WindowSeconds * rate);
        var edge = (int)(EdgeSeconds * rate);
        var reference = Loudness.Rms(whirr.Samples);
        var count = 0;
        var worst = 0.0;
        for (var at = first + edge; at + size <= last - edge; at += size)
        {
            var off = Loudness.Decibels(Loudness.Rms(recording.Samples, at, size), reference);
            count++;
            worst = Math.Max(worst, Math.Abs(off));
            if (Math.Abs(off) > SteadyToleranceDecibels)
            {
                problems.Add(string.Create(CultureInfo.InvariantCulture, $"the whirr at {(double)(at - first) / rate:0.000} s is {off:+0.0;-0.0} dB from its level (within {SteadyToleranceDecibels:0.0} dB)"));
            }
        }

        if (count == 0)
        {
            problems.Add("the whirr is too short to measure its loudness");
        }

        return (count, worst);
    }
}
