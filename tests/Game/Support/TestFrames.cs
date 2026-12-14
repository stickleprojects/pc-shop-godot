using Godot;

namespace PcShop.Tests;

/// <summary>The size of the game's frame and how many frames a test lets pass for something to settle.</summary>
internal static class TestFrames
{
    /// <summary>The width of the frame the game draws, in pixels: the viewport width in <c>project.godot</c>.</summary>
    public const int Width = 640;

    /// <summary>The height of the frame the game draws, in pixels: the viewport height in <c>project.godot</c>.</summary>
    public const int Height = 480;

    /// <summary>The frame as a size, for the checks that clip to it or read its pixels.</summary>
    public static readonly Vector2I Size = new(Width, Height);

    /// <summary>
    /// Frames let pass after input, so the node it acted on has run its <c>_Process</c> with it. One is not enough:
    /// input is handled at the start of a frame and the node reacts in the next.
    /// </summary>
    public const int SettleFrames = 2;

    /// <summary>
    /// Frames let pass before reading what was drawn: the frame the input reached, the one that drew it, and one
    /// more for the renderer to have presented it.
    /// </summary>
    public const int CaptureFrames = 3;
}
