using System;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Parts;

/// <summary>The one rule for what goes in a slot: a slot takes a part when the kind of slot it takes is the kind of slot the part fits.</summary>
public static class SlotFit
{
    /// <summary>Why <paramref name="part"/> does not go in a slot that takes <paramref name="slotTakes"/>; null when it does.</summary>
    /// <param name="slotTakes">The kind of part the slot takes (<c>drive-5.25</c>).</param>
    /// <param name="part">The part to put in the slot.</param>
    public static string? Refusal(string slotTakes, Part part)
    {
        ArgumentNullException.ThrowIfNull(slotTakes);
        ArgumentNullException.ThrowIfNull(part);
        if (part.Fits is null)
        {
            return $"the slot takes '{slotTakes}' and {part.Id} fits no slot";
        }

        return slotTakes == part.Fits ? null : $"the slot takes '{slotTakes}' and {part.Id} fits '{part.Fits}'";
    }
}
