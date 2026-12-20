using Godot;

namespace PcShop.Presentation;

/// <summary>
/// What the window manager has put around the window's client area: <paramref name="TopLeft"/> is how far the client area
/// sits in from the outer window's top-left corner (the title bar's height and the left border), and <paramref name="Total"/>
/// is how much bigger the outer window is than the client area. A <paramref name="Total"/> height of 0 means the window
/// manager has not reported a title bar yet.
/// </summary>
public readonly record struct WindowDecorations(Vector2I TopLeft, Vector2I Total);

/// <summary>How big the game's window may be and how it opens (R6 to R8): never under the 640x480 frame, opening at twice it where the screen has room, else the largest 4:3 size that fits.</summary>
public static class WindowFit
{
    /// <summary>The window opens at the frame times this, where the screen has room.</summary>
    public const int OpeningScale = 2;

    /// <summary>The title bar's height, in pixels, to allow for when the window manager has reported none: enough for Windows at 150% display scaling.</summary>
    public const int TitleBarAllowance = 48;

    /// <summary>The border width, in pixels, to allow for on each side when the window manager has reported no title bar: enough for Windows at 150% display scaling.</summary>
    public const int BorderAllowance = 12;

    // A 4:3 size has a width in steps of 4, so its height is a whole number too.
    private const int WidthStep = 4;
    private const int BothSides = 2;
    private const int WidthParts = 4;
    private const int HeightParts = 3;

    /// <summary>The smallest window the game allows for a frame of <paramref name="frame"/> pixels: the frame itself.</summary>
    public static Vector2I MinimumSize(Vector2I frame) => frame;

    /// <summary>The window's size when it opens on a screen with room for it, for a frame of <paramref name="frame"/> pixels.</summary>
    public static Vector2I OpeningSize(Vector2I frame) => frame * OpeningScale;

    /// <summary>The decorations to plan with: the reported ones, or the allowance when the window manager has reported no title bar.</summary>
    public static WindowDecorations Allow(WindowDecorations reported)
    {
        if (reported.Total.Y > 0)
        {
            return reported;
        }

        return new WindowDecorations(
            new Vector2I(BorderAllowance, TitleBarAllowance),
            new Vector2I(BorderAllowance * BothSides, TitleBarAllowance + BorderAllowance));
    }

    /// <summary>
    /// Where the window's client area opens and how big it is, for a screen whose usable area (clear of the taskbar, with its
    /// offset on the desktop) is <paramref name="usable"/>. It is the opening size where that, with the decorations, fits in
    /// the usable area, otherwise the largest 4:3 size that does, never under the frame. The outer window is centred in the
    /// usable area and never starts outside it, so the title bar stays in view.
    /// </summary>
    public static Rect2I Opening(Rect2I usable, WindowDecorations reported, Vector2I frame)
    {
        var decorations = Allow(reported);
        var room = usable.Size - decorations.Total;
        var size = OpeningSize(frame);
        if (size.X > room.X || size.Y > room.Y)
        {
            size = LargestFourByThree(room, frame);
        }

        var outer = size + decorations.Total;
        var outerPosition = new Vector2I(
            usable.Position.X + Mathf.Max(0, (usable.Size.X - outer.X) / BothSides),
            usable.Position.Y + Mathf.Max(0, (usable.Size.Y - outer.Y) / BothSides));
        return new Rect2I(outerPosition + decorations.TopLeft, size);
    }

    private static Vector2I LargestFourByThree(Vector2I room, Vector2I frame)
    {
        var width = Mathf.Min(room.X, room.Y * WidthParts / HeightParts);
        width = width / WidthStep * WidthStep;
        var size = new Vector2I(width, width / WidthParts * HeightParts);
        return new Vector2I(Mathf.Max(size.X, frame.X), Mathf.Max(size.Y, frame.Y));
    }
}
