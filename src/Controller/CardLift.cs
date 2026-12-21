namespace PcShop.Controller;

/// <summary>When a drag on a seated card has become a lift (R6): it must go up by more than a click's wobble.</summary>
public static class CardLift
{
    /// <summary>How far up a drag must go, in pixels at the game's 640x480 drawing size, to count as lifting the card; less is still a click.</summary>
    public const double Threshold = PointerClick.WobblePixels;

    /// <summary>
    /// How far up a drag must go to lift the case or the motherboard, which fill the view: a left-drag on them also turns the view, so a lift needs a clearly deliberate pull
    /// (four times a click's wobble) and a smaller one stays a turn (change 0036).
    /// </summary>
    public const double LargePartThreshold = Threshold * 4;

    /// <summary>True when a drag of <paramref name="upPixels"/> upward (positive is up) lifts the card.</summary>
    public static bool Lifts(double upPixels) => upPixels > Threshold;

    /// <summary>True when a drag of <paramref name="upPixels"/> upward lifts the case or the motherboard (<see cref="LargePartThreshold"/>).</summary>
    public static bool LiftsLargePart(double upPixels) => upPixels > LargePartThreshold;
}
