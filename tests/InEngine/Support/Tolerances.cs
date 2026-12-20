namespace PcShop.Tests.Support;

/// <summary>How close two measured values must be to count as equal, and what counts as black, with the reason for each.</summary>
public static class Tolerances
{
    /// <summary>Metres: for a position that should not have moved at all, so only float rounding may separate the two.</summary>
    public const float Unmoved = 0.0001f;

    /// <summary>Metres: for a position that is computed another way than it is read back, where a parent transform in between adds a little error.</summary>
    public const float Computed = 0.0005f;

    /// <summary>Metres: for a thing that must sit on a named point or surface, or a size scaled by a whole factor; the models are not exact to more than that.</summary>
    public const float Placed = 0.001f;

    /// <summary>Metres: how far a thing must have gone to count as moved at all, well above float rounding and the other tolerances.</summary>
    public const float Moved = 0.01f;

    /// <summary>Pixels: the least a glyph of the hover label may be high and still be read at the game's frame size.</summary>
    public const int MinGlyphHeight = 8;

    /// <summary>Degrees: how far the camera's view direction may be from the middle of the case and still count as facing it; the eye sits on an arc and looks at a point, so only the easing of a frame leaves any error.</summary>
    public const double FacingDegrees = 2.0;

    /// <summary>Seconds: how far a tone measured in a beep buffer may be from the length the data gives it; the tone starts and ends at a zero crossing, so its first and last few samples fall under the silence level.</summary>
    public const double ToneLength = 0.002;

    /// <summary>The highest value of a colour channel that still counts as black: the renderer's dark shading is never quite zero.</summary>
    public const int NearBlack = 24;

    /// <summary>How far a window's scale (screen pixels per frame pixel) may be from the window's size over the frame's: the transform is a float, so only rounding separates them.</summary>
    public const float Scale = 0.001f;
}
