namespace PcShop.Domain.Parts;

/// <summary>
/// A part that can be taken out of the machine and put in the parts box (R8): the box is not tied to cards, so it holds this and nothing more. Each unit has
/// its own hidden id (R1) and says which model it is and what kind of slot it fits, which is what a drop asks.
/// </summary>
public interface IPart
{
    /// <summary>The hidden id of this one physical part; two parts of one model differ.</summary>
    UnitId Unit { get; }

    /// <summary>The id of the part's model (<c>base/graphics-card/vga16</c>), which says what the player sees it as.</summary>
    string ModelId { get; }

    /// <summary>The kind of slot the part fits (<c>isa</c>), as its data says; null for a part that fits no slot.</summary>
    string? Fits { get; }
}
