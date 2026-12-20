using System;
using System.Collections.Generic;
using PcShop.Core;
using PcShop.Core.Audio;

namespace PcShop.Tools;

/// <summary>One tone found in a buffer.</summary>
/// <param name="StartSeconds">When it starts.</param>
/// <param name="Seconds">How long it lasts.</param>
public sealed record ToneRun(double StartSeconds, double Seconds);

/// <summary>Finds the tones in a PCM16 buffer, so a test (and the AudioJudge command) can check the lengths of what was played or recorded.</summary>
public static class ToneEnvelope
{
    /// <summary>The loudest sample still counted as silence: just above the noise floor of a quiet recording, far below a tone.</summary>
    public const int DefaultSilenceLevel = 256;

    /// <summary>The shortest silence that ends a tone: longer than the zero crossings inside one, shorter than any gap between tones.</summary>
    public const double DefaultMinGapSeconds = 0.01;

    /// <summary>The tones in <paramref name="samples"/>: each run of sound, split where silence lasts at least <paramref name="minGapSeconds"/>.</summary>
    public static IReadOnlyList<ToneRun> Measure(
        IReadOnlyList<short> samples,
        int sampleRate,
        int silenceLevel = DefaultSilenceLevel,
        double minGapSeconds = DefaultMinGapSeconds)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        var minGap = Math.Max(1, (int)(minGapSeconds * sampleRate));
        var runs = new List<ToneRun>();
        var start = -1;
        var lastLoud = -1;
        for (var i = 0; i < samples.Count; i++)
        {
            if (Math.Abs((int)samples[i]) <= silenceLevel)
            {
                continue;
            }

            if (start >= 0 && i - lastLoud > minGap)
            {
                runs.Add(Run(start, lastLoud, sampleRate));
                start = -1;
            }

            if (start < 0)
            {
                start = i;
            }

            lastLoud = i;
        }

        if (start >= 0)
        {
            runs.Add(Run(start, lastLoud, sampleRate));
        }

        return runs;
    }

    private static ToneRun Run(int first, int last, int sampleRate) =>
        new((double)first / sampleRate, (double)(last - first + 1) / sampleRate);
}
