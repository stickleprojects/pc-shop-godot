using System;
using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>How long the tones and the gaps between them last, in milliseconds (from the data, so the codes can be retuned without code).</summary>
/// <param name="LongMs">A long tone.</param>
/// <param name="ShortMs">A short tone.</param>
/// <param name="GapMs">The silence between two tones.</param>
public sealed record BeepTimings(int LongMs, int ShortMs, int GapMs);

/// <summary>Builds the audio of a beep code (R5, R9): one PCM16 mono buffer per code.</summary>
public static class BeepCode
{
    /// <summary>The pattern symbol for a long tone.</summary>
    public const char LongSymbol = '-';

    /// <summary>The pattern symbol for a short tone.</summary>
    public const char ShortSymbol = '.';

    private const int MillisPerSecond = 1000;

    /// <summary>True when <paramref name="pattern"/> is one or more long and short symbols and nothing else.</summary>
    public static bool IsValidPattern(string pattern) =>
        !string.IsNullOrEmpty(pattern) && pattern.AsSpan().IndexOfAnyExcept(LongSymbol, ShortSymbol) < 0;

    /// <summary>
    /// Renders <paramref name="pattern"/>: for each symbol the <paramref name="tone"/> loop, restarted each time, for the symbol's length;
    /// between symbols a gap of silence. No gap follows the last tone, so the buffer ends when the code does.
    /// </summary>
    public static short[] Render(IReadOnlyList<short> tone, string pattern, int sampleRate, BeepTimings timings)
    {
        ArgumentNullException.ThrowIfNull(tone);
        ArgumentNullException.ThrowIfNull(timings);
        if (tone.Count == 0)
        {
            throw new ArgumentException("the tone has no samples", nameof(tone));
        }

        if (!IsValidPattern(pattern))
        {
            throw new ArgumentException($"'{pattern}' is not a pattern of '{LongSymbol}' and '{ShortSymbol}'", nameof(pattern));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        var buffer = new List<short>();
        for (var i = 0; i < pattern.Length; i++)
        {
            if (i > 0)
            {
                buffer.AddRange(new short[Samples(timings.GapMs, sampleRate)]);
            }

            var length = Samples(pattern[i] == LongSymbol ? timings.LongMs : timings.ShortMs, sampleRate);
            for (var s = 0; s < length; s++)
            {
                buffer.Add(tone[s % tone.Count]);
            }
        }

        return [.. buffer];
    }

    private static int Samples(int milliseconds, int sampleRate) =>
        checked((int)((long)milliseconds * sampleRate / MillisPerSecond));
}
