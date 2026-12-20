using System;
using Godot;

namespace PcShop.Presentation;

/// <summary>How the monitor's picture is laid out (R9): the size of the surface the text is drawn on, so it has the shape of the screen it is put on and the text is not stretched.</summary>
public static class ScreenLayout
{
    /// <summary>
    /// The size, in pixels, of a picture that holds <paramref name="columns"/> by <paramref name="rows"/> characters of size
    /// <paramref name="cell"/> and has the shape of a screen <paramref name="face"/> wide and high: as small as it can be, with the
    /// text from its top left corner.
    /// </summary>
    public static Vector2I ViewportSize(int columns, int rows, Vector2 cell, Vector2 face)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        if (cell.X <= 0 || cell.Y <= 0 || face.X <= 0 || face.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(face), "the cell and the face must both have a size");
        }

        var textWidth = (int)Math.Ceiling(columns * cell.X);
        var textHeight = (int)Math.Ceiling(rows * cell.Y);
        var aspect = face.Y / face.X;
        var width = textWidth;
        var height = (int)Math.Ceiling(width * aspect);
        if (height < textHeight)
        {
            height = textHeight;
            width = (int)Math.Ceiling(height / aspect);
        }

        return new Vector2I(width, height);
    }
}
