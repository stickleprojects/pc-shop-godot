using System;
using System.Collections.Generic;

namespace PcShop.Core.Audio;

/// <summary>How loud a sound is: the RMS of its samples, and the difference of two levels in decibels. The audio check judges the whirr and the beep with it.</summary>
public static class Loudness
{
    // Amplitude ratios take 20 times the base-10 logarithm: a power is the square of an amplitude.
    private const double AmplitudeDecibelsPerDecade = 20;
    private const double LogBase = 10; // decibels are on a base-10 scale

    /// <summary>The root mean square of <paramref name="samples"/>, in sample units (0 to 32768); 0 for no samples.</summary>
    public static double Rms(IReadOnlyList<short> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        return Rms(samples, 0, samples.Count);
    }

    /// <summary>The RMS of the <paramref name="count"/> samples from <paramref name="start"/>; 0 for none.</summary>
    public static double Rms(IReadOnlyList<short> samples, int start, int count)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(start + count, samples.Count);
        if (count == 0)
        {
            return 0;
        }

        var sum = 0.0;
        for (var i = start; i < start + count; i++)
        {
            sum += (double)samples[i] * samples[i];
        }

        return Math.Sqrt(sum / count);
    }

    /// <summary>The largest absolute sample of <paramref name="samples"/>; 0 for none.</summary>
    public static int Peak(IReadOnlyList<short> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var peak = 0;
        foreach (var sample in samples)
        {
            peak = Math.Max(peak, Math.Abs((int)sample));
        }

        return peak;
    }

    /// <summary>
    /// How many decibels <paramref name="level"/> is above <paramref name="reference"/> (negative when below). Two silences are equal (0);
    /// a sound over silence is infinitely louder and silence under a sound infinitely quieter, never NaN.
    /// </summary>
    public static double Decibels(double level, double reference)
    {
        if (level <= 0)
        {
            return reference <= 0 ? 0 : double.NegativeInfinity;
        }

        return reference <= 0 ? double.PositiveInfinity : AmplitudeDecibelsPerDecade * Math.Log10(level / reference);
    }

    /// <summary>The amplitude ratio that <paramref name="decibels"/> stands for: the inverse of <see cref="Decibels"/>.</summary>
    public static double Ratio(double decibels) => Math.Pow(LogBase, decibels / AmplitudeDecibelsPerDecade);
}
