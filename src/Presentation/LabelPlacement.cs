using Godot;

namespace PcShop.Presentation;

/// <summary>Where the hover label goes: beside the pointer, and kept inside the frame.</summary>
public static class LabelPlacement
{
    /// <summary>Just below and to the right of the pointer, in pixels, so the pointer does not cover the label.</summary>
    public static readonly Vector2 Offset = new(14, 18);

    /// <summary>
    /// The top-left corner for a label of <paramref name="size"/> pixels at <paramref name="cursor"/> in a frame of
    /// <paramref name="frame"/> pixels. The label flips to the other side of the pointer on an axis where it would run
    /// off the frame, and is never placed above or left of the frame's own corner.
    /// </summary>
    public static Vector2 Place(Vector2 cursor, Vector2 size, Vector2 frame)
    {
        var at = cursor + Offset;
        if (at.X + size.X > frame.X)
        {
            at.X = cursor.X - Offset.X - size.X;
        }

        if (at.Y + size.Y > frame.Y)
        {
            at.Y = cursor.Y - Offset.Y - size.Y;
        }

        return new Vector2(Mathf.Max(0, at.X), Mathf.Max(0, at.Y));
    }
}
