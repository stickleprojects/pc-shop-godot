using System;
using Godot;
using PcShop.Controller;
using PcShop.Core.Parts;

namespace PcShop.Tests.Support;

/// <summary>Where and how far the tests move the mouse, and how hard they zoom, on the main scene's bench, and what the bench has on it.</summary>
public static class BenchPoints
{
    // Chosen, not derived: how far in from the frame's corner the empty-bench point sits, so it is inside the frame.
    private const int CornerInset = 5;

    // Chosen, not derived: how many times over the whole elevation range a clamp-reaching drag goes, so the limit
    // is what stops the eye whatever its start.
    private const double RangesPerClampDrag = 2;

    // The extra press that makes up for the rounding of the count that is just enough.
    private const int SparePress = 1;

    /// <summary>How many screws the case has: one at each screw point of the case model.</summary>
    public const int ScrewsOnCase = 5;

    /// <summary>
    /// How far through a hold, in progress (0 is in, 1 is out), a screw must be to count as turning visibly: early
    /// enough that a frame taken just after still shows it in the case.
    /// </summary>
    public const double EarlyHoldShare = 0.3;

    /// <summary>The share of a full hold that leaves a screw still in the case: a screw held this long is part way out, not out.</summary>
    public const double PartialHoldShare = 0.5;

    /// <summary>
    /// A point in the frame, in pixels, that is empty bench in every view the tests use: the bottom-left corner,
    /// clear of the case, the parts and the tool bar. A press here turns the case instead of grabbing anything.
    /// </summary>
    public static readonly Vector2 EmptyBench = new(CornerInset, TestFrames.Height - CornerInset);

    /// <summary>
    /// A drag, in pixels, far enough to push the eye against its elevation limit (up or down), whatever the start:
    /// it crosses the whole elevation range of <paramref name="limits"/>, at the camera's own tilt scale, over again.
    /// </summary>
    /// <param name="limits">The view limits of the case the test drags on.</param>
    /// <returns>The distance to drag, in pixels.</returns>
    public static float ClampDrag(ViewLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return (float)((limits.ElevationMax - limits.ElevationMin) / OrbitView.DegreesPerPixelTilt * RangesPerClampDrag);
    }

    /// <summary>
    /// Wheel presses that carry the zoom from one limit to the other, and so to its limit from anywhere: a press
    /// zooms out by the camera's own step, and the whole range is crossed in as many presses as it takes.
    /// </summary>
    /// <param name="limits">The view limits of the case the test zooms on.</param>
    /// <returns>The number of presses.</returns>
    public static int ZoomLimitPresses(ViewLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var presses = Math.Log(limits.ZoomOut / limits.ZoomIn) / Math.Log(1 + OrbitView.ZoomPerStep);
        return (int)Math.Ceiling(presses) + SparePress;
    }
}
