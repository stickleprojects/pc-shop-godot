namespace PcShop.Controller;

/// <summary>When a drag on a seated card has become a lift (R6): it must go up by more than a click's wobble.</summary>
public static class CardLift
{
    /// <summary>How far up a drag must go, in pixels at the game's 640x480 drawing size, to count as lifting the card; less is still a click.</summary>
    public const double Threshold = PointerClick.WobblePixels;

    /// <summary>True when a drag of <paramref name="upPixels"/> upward (positive is up) lifts the card.</summary>
    public static bool Lifts(double upPixels) => upPixels > Threshold;
}
