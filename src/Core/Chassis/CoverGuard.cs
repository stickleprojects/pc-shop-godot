using PcShop.Domain.Chassis;

namespace PcShop.Core.Chassis;

/// <summary>What a press on the cover says when the tool in hand does not move it.</summary>
public static class CoverGuard
{
    /// <summary>
    /// The refusal a press with <paramref name="tool"/> gets, or null when it says nothing: the hand moves the cover, and the tool that works on cables says nothing about it
    /// (change 0038, R3: it acts on cables only). The press moves nothing for any tool but the hand.
    /// </summary>
    public static Refusal? GuardPress(Tool tool) =>
        ToolUse.Acts(tool, ThingKind.Cover) || ToolUse.Acts(tool, ThingKind.Cable) ? null : Refusal.HandForCover;
}
