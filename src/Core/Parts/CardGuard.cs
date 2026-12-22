using System;
using PcShop.Core.Chassis;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Parts;

/// <summary>The decisions about when a card can be touched: by a press with a tool in hand, and by the screwdriver's reach.</summary>
public static class CardGuard
{
    /// <summary>
    /// What a press on a card says when a tool is in hand (a card is not moved with a tool), or null when it says nothing:
    /// with the hands empty there is nothing to refuse, and a slot card with the cover on is left to the screwdriver's own "cover must be off".
    /// The tool that works on cables says nothing about a card (change 0038, R3: it acts on cables only).
    /// </summary>
    public static Refusal? GuardPress(CarryOrigin origin, Tool tool, IChassis chassis)
    {
        if (ToolUse.Acts(tool, ThingKind.Card) || ToolUse.Acts(tool, ThingKind.Cable))
        {
            return null;
        }

        ArgumentNullException.ThrowIfNull(chassis);
        return origin != CarryOrigin.Slot || chassis.Reach() is null ? Refusal.ToolInHand : null;
    }

    /// <summary>
    /// Whether the screwdriver can reach what it points at: only the slot card (<paramref name="onSlotCard"/>, a visible card in the slot)
    /// has to be reached through the cover; anything else is not a card matter, so null.
    /// </summary>
    public static Refusal? Reach(bool onSlotCard, IChassis chassis)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        return onSlotCard ? chassis.Reach() : null;
    }
}
