using Godot;

namespace PcShop.Core;

/// <summary>What counts as a click of the mouse and not a drag (R1): the press and the release are about the same place.</summary>
public static class PointerClick
{
    /// <summary>How far, in pixels at the game's 640x480 drawing size, the pointer may move between the press and the release and still be a click.</summary>
    public const double WobblePixels = 12.0;

    /// <summary>True when a button pressed at <paramref name="pressAt"/> and released at <paramref name="releaseAt"/> was a click.</summary>
    public static bool IsClick(Vector2 pressAt, Vector2 releaseAt) => pressAt.DistanceTo(releaseAt) <= WobblePixels;
}
