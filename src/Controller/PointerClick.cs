using Godot;

namespace PcShop.Controller;

/// <summary>What counts as a click of the mouse and not a drag (R1): the press and the release are about the same place.</summary>
public static class PointerClick
{
    /// <summary>How far, in pixels at the game's 640x480 drawing size, the pointer may move between the press and the release and still be a click.</summary>
    public const double WobblePixels = 12.0;

    /// <summary>True when a button pressed at <paramref name="pressAt"/> and released at <paramref name="releaseAt"/> was a click.</summary>
    public static bool IsClick(Vector2 pressAt, Vector2 releaseAt) => pressAt.DistanceTo(releaseAt) <= WobblePixels;

    /// <summary>
    /// True when the pointer, now at <paramref name="now"/>, has wandered since the press at <paramref name="pressAt"/>: it is past the wobble
    /// now, or <paramref name="hadWandered"/> already. Once wandered, a press stays a drag even if the pointer comes back.
    /// </summary>
    public static bool HasWandered(bool hadWandered, Vector2 pressAt, Vector2 now) => hadWandered || !IsClick(pressAt, now);

    /// <summary>True when a press that <paramref name="wandered"/> or not, released at <paramref name="releaseAt"/>, was a click: it never left the wobble, and ends inside it.</summary>
    public static bool IsClick(bool wandered, Vector2 pressAt, Vector2 releaseAt) => !wandered && IsClick(pressAt, releaseAt);
}
