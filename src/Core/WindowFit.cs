using Godot;

namespace PcShop.Core;

/// <summary>How big the game's window may be and how it opens (R6 to R8): never under the 640x480 frame, and opening at twice it.</summary>
public static class WindowFit
{
    /// <summary>The window opens at the frame times this, where the screen has room.</summary>
    public const int OpeningScale = 2;

    /// <summary>The smallest window the game allows for a frame of <paramref name="frame"/> pixels: the frame itself.</summary>
    public static Vector2I MinimumSize(Vector2I frame) => frame;

    /// <summary>The window's size when it opens on a screen with room for it, for a frame of <paramref name="frame"/> pixels.</summary>
    public static Vector2I OpeningSize(Vector2I frame) => frame * OpeningScale;
}
