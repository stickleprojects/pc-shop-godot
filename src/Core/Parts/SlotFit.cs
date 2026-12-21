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
        ArgumentNullException.ThrowIfNull(part);
        return Refusal(slotTakes, part.Id, part.Fits);
    }

    /// <summary>Why a part of the model <paramref name="partId"/>, which fits <paramref name="fits"/>, does not go in a slot that takes <paramref name="slotTakes"/>; null when it does. A unit in the hand is asked this way (<see cref="PcShop.Domain.Parts.IPart"/>).</summary>
    /// <param name="slotTakes">The kind of part the slot takes (<c>isa</c>).</param>
    /// <param name="partId">The part's model id, which the reason names.</param>
    /// <param name="fits">The kind of slot the part fits; null when it fits none.</param>
    public static string? Refusal(string slotTakes, string partId, string? fits)
    {
        ArgumentNullException.ThrowIfNull(slotTakes);
        ArgumentNullException.ThrowIfNull(partId);
        if (fits is null)
        {
            return $"the slot takes '{slotTakes}' and {partId} fits no slot";
        }

        return slotTakes == fits ? null : $"the slot takes '{slotTakes}' and {partId} fits '{fits}'";
    }
}
