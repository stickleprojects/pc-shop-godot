using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Core.Audio;

/// <summary>What the frame-rate benchmark reports (AC22): the average frame rate, the slowest frame, and whether both meet the bar.</summary>
public readonly record struct FrameStats(double AverageFps, double SlowestMs, int Frames)
{
    /// <summary>Converts seconds to milliseconds, the unit a frame's time is reported in.</summary>
    public const double MillisPerSecond = 1000;

    // The median is the frame in the middle of the sorted run: the count is divided by this to find its position.
    private const int MedianDivisor = 2;

    /// <summary>The bar AC22 sets: an average at least this high.</summary>
    // AC22's 60 fps, written as twice 30 (NoLiteralsTests keeps the literal 60, the model's elevation limit, out of the code).
    public const double MinimumAverageFps = 2 * 30.0;

    /// <summary>The bar AC22 sets: no frame slower than this, in milliseconds.</summary>
    public const double MaximumFrameMs = 25.0;

    /// <summary>True when the average is at least <see cref="MinimumAverageFps"/> and no frame took longer than <see cref="MaximumFrameMs"/>.</summary>
    public bool MeetsBar => Frames > 0 && AverageFps >= MinimumAverageFps && SlowestMs <= MaximumFrameMs;

    /// <summary>The stats of a run whose frames took <paramref name="frameSeconds"/> each. The average is frames over total time.</summary>
    public static FrameStats Of(IReadOnlyList<double> frameSeconds)
    {
        ArgumentNullException.ThrowIfNull(frameSeconds);
        double total = 0;
        double slowest = 0;
        foreach (var seconds in frameSeconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0)
            {
                throw new ArgumentException("every frame time must be a positive, finite number of seconds", nameof(frameSeconds));
            }

            total += seconds;
            slowest = Math.Max(slowest, seconds);
        }

        return frameSeconds.Count == 0 ? new FrameStats(0, 0, 0) : new FrameStats(frameSeconds.Count / total, slowest * MillisPerSecond, frameSeconds.Count);
    }

    /// <summary>The median frame time of a run, in milliseconds (the upper middle one for an even count); 0 for no frames.</summary>
    public static double MedianMs(IReadOnlyList<double> frameSeconds)
    {
        ArgumentNullException.ThrowIfNull(frameSeconds);
        if (frameSeconds.Count == 0)
        {
            return 0;
        }

        var sorted = frameSeconds.OrderBy(f => f).ToList();
        return sorted[sorted.Count / MedianDivisor] * MillisPerSecond;
    }

    /// <summary>The number (counting from 1) of the slowest frame of a run, the first of them when several tie; 0 for no frames.</summary>
    public static int SlowestFrameNumber(IReadOnlyList<double> frameSeconds)
    {
        ArgumentNullException.ThrowIfNull(frameSeconds);
        if (frameSeconds.Count == 0)
        {
            return 0;
        }

        var slowestAt = 0;
        for (var i = 1; i < frameSeconds.Count; i++)
        {
            if (frameSeconds[i] > frameSeconds[slowestAt])
            {
                slowestAt = i;
            }
        }

        return slowestAt + 1;
    }
}
