using Godot;
using PcShop.Presentation;

namespace PcShop.Tests.Support;

/// <summary>The size of the game's frame and how many frames a test lets pass for something to settle.</summary>
public static class TestFrames
{
    /// <summary>The width of the frame the game draws, in pixels, read from the project setting the game uses.</summary>
    public static readonly int Width = (int)ProjectSettings.GetSetting("display/window/size/viewport_width");

    /// <summary>The height of the frame the game draws, in pixels, read from the project setting the game uses.</summary>
    public static readonly int Height = (int)ProjectSettings.GetSetting("display/window/size/viewport_height");

    /// <summary>The frame as a size, for the checks that clip to it or read its pixels.</summary>
    public static readonly Vector2I Size = new(Width, Height);

    /// <summary>
    /// The middle of a range, as a share of it: where the far side (right or bottom) of the frame or of a rectangle
    /// begins, and where the median of a sorted list sits.
    /// </summary>
    public const float Middle = 0.5f;

    /// <summary>
    /// Frames let pass after input, so the node it acted on has run its <c>_Process</c> with it. One is not enough:
    /// input is handled at the start of a frame and the node reacts in the next.
    /// </summary>
    public const int SettleFrames = 2;

    /// <summary>
    /// Frames let pass before reading what was drawn: the settle frames, and one more for the renderer to have
    /// presented what they drew.
    /// </summary>
    public const int CaptureFrames = SettleFrames + 1;

    /// <summary>Frames let pass after a scene is loaded before anything in it is waited for against a time limit: the picker's load frames, and one more.</summary>
    public const int LoadFrames = PrimeCountdown.Frames + 1;
}
