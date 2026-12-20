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
}
