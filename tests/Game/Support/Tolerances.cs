namespace PcShop.Tests;

/// <summary>How close two measured values must be to count as equal, and what counts as black, with the reason for each.</summary>
internal static class Tolerances
{
    /// <summary>Metres: for a position that should not have moved at all (float arithmetic on values around 1 metre leaves about 1e-6).</summary>
    public const float Unmoved = 0.0001f;

    /// <summary>Metres: for a position that is computed another way than it is read back (a parent transform in between adds a little error).</summary>
    public const float Computed = 0.0005f;

    /// <summary>Metres (a millimetre): for a thing that must sit on a named point or surface, or a size scaled by a whole factor; the models are not exact to more than that.</summary>
    public const float Placed = 0.001f;

    /// <summary>The highest value of a colour channel, 0 to 255, that still counts as black: the renderer's dark shading is never quite 0.</summary>
    public const int NearBlack = 24;
}
