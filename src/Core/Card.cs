namespace PcShop.Core;

/// <summary>Which kind of expansion card it is. The first change has only the video card.</summary>
public enum CardKind
{
    /// <summary>An ISA VGA card: without a working one fitted the machine fails POST with the video code.</summary>
    Vga,
}

/// <summary>An expansion card, working or dead (the one fault of the first job is a dead video card).</summary>
/// <param name="Kind">What the card is.</param>
/// <param name="IsWorking">False for a dead card.</param>
public sealed record Card(CardKind Kind, bool IsWorking) : IPart
{
    /// <summary>A video card that works.</summary>
    public static Card WorkingVga { get; } = new(CardKind.Vga, true);

    /// <summary>A video card that is dead.</summary>
    public static Card DeadVga { get; } = new(CardKind.Vga, false);
}
