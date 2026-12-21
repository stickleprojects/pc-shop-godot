using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Cables;
using PcShop.Game.Chassis;

namespace PcShop.Game.Workbench;

/// <summary>
/// What a picked node is (R2): the one mapping from a node to its <see cref="ThingKind"/>, by the groups and names the game already uses.
/// Hover and every action use it, then ask <see cref="ToolUse"/>; nothing else decides what a tool may touch.
/// </summary>
public static class Things
{
    /// <summary>The group every card model is in (the slot's, the rest place's and the carried one).</summary>
    public const string CardGroup = "cards";

    /// <summary>The group the parts box is in.</summary>
    public const string PartsBoxGroup = "parts_box";

    // Group to kind, in the order they are looked for on one node.
    private static readonly (string Group, ThingKind Kind)[] ByGroup =
    {
        (ScrewView.HoleGroup, ThingKind.ScrewHole),
        (Bench.ScrewGroup, ThingKind.Screw),
        (BenchProps.BracketScrewGroup, ThingKind.Screw),
        (Bench.CoverGroup, ThingKind.Cover),
        (CardGroup, ThingKind.Card),
        (PartsBoxGroup, ThingKind.PartsBox),
        (MainsCable.Group, ThingKind.MainsCable),
        (CableView.Group, ThingKind.Cable),
    };

    /// <summary>
    /// The kind of the picked part <paramref name="part"/>: that of the nearest node at or above it that is in one of the kind groups (a screw
    /// in a card's bracket is a screw, not a card) or is the power switch; any other labelled node is dressing.
    /// </summary>
    public static ThingKind KindOf(Node part)
    {
        for (Node? at = part; at is not null; at = at.GetParent())
        {
            if (KindAt(at) is { } kind)
            {
                return kind;
            }
        }

        return ThingKind.Dressing;
    }

    private static ThingKind? KindAt(Node node)
    {
        if (node.Name == PowerSwitch.PartName)
        {
            return ThingKind.PowerSwitch;
        }

        foreach (var (group, kind) in ByGroup)
        {
            if (node.IsInGroup(group))
            {
                return kind;
            }
        }

        return null;
    }
}
