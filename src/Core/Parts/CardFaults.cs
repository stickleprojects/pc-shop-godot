using System;

namespace PcShop.Core.Parts;

/// <summary>The card faults the game knows, by the id the data uses (docs/shop-data.md).</summary>
public static class CardFaults
{
    /// <summary>The fault with the id <paramref name="id"/>, or null when the game knows none.</summary>
    public static CardFault? FromId(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id == DeadCardFault.Id ? new DeadCardFault() : null;
    }

    /// <summary>The id the data uses for <paramref name="fault"/>: the inverse of <see cref="FromId"/>.</summary>
    /// <exception cref="ArgumentException">The game has no id for this fault.</exception>
    public static string IdOf(CardFault fault)
    {
        ArgumentNullException.ThrowIfNull(fault);
        return fault is DeadCardFault ? DeadCardFault.Id : throw new ArgumentException("the game has no id for this fault", nameof(fault));
    }
}
