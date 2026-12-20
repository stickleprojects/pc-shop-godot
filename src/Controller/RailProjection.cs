using System;
using Godot;

namespace PcShop.Controller;

/// <summary>
/// How far a drag of the pointer moves the cover along its rails (R13): the pointer's motion on the screen
/// is projected on the rails as the eye sees them. The game layer finds where a short ruler laid on the
/// rails starts and ends on the screen, and this turns a motion into metres along it.
/// </summary>
public static class RailProjection
{
    /// <summary>The length of the ruler laid on the rails, in metres, to see which way they run on the screen: long enough to measure a direction in pixels, short enough to stay on the rails in any view.</summary>
    public const float RulerMetres = 0.1f;

    /// <summary>The fewest pixels a metre of rail may be taken to be, so a view almost down the rails does not make the cover fly.</summary>
    public const double MinPixelsPerMetre = 60;

    /// <summary>The shortest ruler, in pixels, that still has a direction: anything shorter is end-on, and its direction is only rounding noise.</summary>
    public const float MinRulerPixels = 0.001f;

    /// <summary>
    /// The drag in metres along the rails (positive is off the case): <paramref name="relative"/> is the pointer's
    /// motion in pixels, <paramref name="rulerStart"/> and <paramref name="rulerEnd"/> are the ends of the
    /// <see cref="RulerMetres"/> ruler on the screen. Zero when the rails are end-on.
    /// </summary>
    public static double MetresAlong(Vector2 relative, Vector2 rulerStart, Vector2 rulerEnd)
    {
        var onScreen = rulerEnd - rulerStart;
        var rulerPixels = onScreen.Length();
        if (rulerPixels < MinRulerPixels)
        {
            return 0;
        }

        var pixelsPerMetre = Math.Max(rulerPixels / RulerMetres, MinPixelsPerMetre);
        return relative.Dot(onScreen / rulerPixels) / pixelsPerMetre;
    }
}
