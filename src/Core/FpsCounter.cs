using System;
using System.Globalization;

namespace PcShop.Core;

/// <summary>
/// The on-screen frame rate: it averages the frames of each half second, so the number is steady
/// and does not jitter with every frame.
/// </summary>
public sealed class FpsCounter
{
    /// <summary>How long a window of frames is, in seconds, before the reading is renewed.</summary>
    public const double IntervalSeconds = 0.5;

    private const double MillisPerSecond = 1000;

    private double _seconds;
    private int _frames;

    /// <summary>The average frame rate of the last full window; 0 before the first one ends.</summary>
    public double Fps { get; private set; }

    /// <summary>The average frame time of the last full window, in milliseconds; 0 before the first one ends.</summary>
    public double FrameMs { get; private set; }

    /// <summary>Counts a frame that took <paramref name="seconds"/>. Returns true when this frame ended a window and the reading changed.</summary>
    public bool Add(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0)
        {
            throw new ArgumentException("a frame time must be a positive, finite number of seconds", nameof(seconds));
        }

        _seconds += seconds;
        _frames++;
        if (_seconds < IntervalSeconds)
        {
            return false;
        }

        Fps = _frames / _seconds;
        FrameMs = _seconds / _frames * MillisPerSecond;
        _seconds = 0;
        _frames = 0;
        return true;
    }

    /// <summary>The text shown: the rate rounded to a whole number and the frame time to a tenth, such as "81 fps 12.3 ms".</summary>
    public string Text => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(Fps):0} fps {FrameMs:0.0} ms");
}
