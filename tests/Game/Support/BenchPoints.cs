using Godot;

namespace PcShop.Tests;

/// <summary>Where and how far the tests move the mouse, and how hard they zoom, on the main scene's bench.</summary>
internal static class BenchPoints
{
    /// <summary>
    /// A point in the frame, in pixels, that is empty bench in every view the tests use: the bottom-left corner,
    /// clear of the case, the parts and the tool bar. A press here turns the case instead of grabbing anything.
    /// </summary>
    public static readonly Vector2 EmptyBench = new(4, 475);

    /// <summary>How many degrees a left drag turns the case for each pixel it moves (<c>CameraRig</c>'s drag scale).</summary>
    public const float DegreesPerPixel = 0.4f;

    /// <summary>
    /// A drag, in pixels, far enough to push the eye against its limit (up or down), whatever the start:
    /// at <see cref="DegreesPerPixel"/> it is many times the span the eye may move.
    /// </summary>
    public const int ClampDrag = 400;

    /// <summary>
    /// Wheel presses that carry the zoom to its limit from anywhere: each press zooms a fraction of the range,
    /// and this is many times more than the range needs.
    /// </summary>
    public const int ZoomLimitPresses = 200;
}
