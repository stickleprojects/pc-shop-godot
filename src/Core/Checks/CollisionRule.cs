using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// Fitted parts that run into each other (R6), compared as simple boxes in the machine's own space (an L-shaped part counts as its full box). Every pair is compared
/// except a container (a kind in the rules' <c>containers</c>, the case) with what is fitted in it, at any depth, and a part with its own pieces (they are parts of it). Two boxes run into each other when they overlap by
/// more than the allowance along every axis: the touch allowance, or for a part and the part it is fitted in, the depth the slot type says it sits in the slot. The rule
/// is asked of the root and sees the whole machine; asked of any other part it has nothing to say, so a card on its own is not checked against a machine it is not in.
/// One error for each pair.
/// </summary>
public sealed class CollisionRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "collision";

    /// <inheritdoc />
    public bool Applies(FittedPart part) => true;

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);
        if (conditions.Holder is not null)
        {
            return [];
        }

        var placed = PlacedPart.Of(part, conditions);
        var found = new List<MachineProblem>();
        for (var first = 0; first < placed.Count; first++)
        {
            for (var second = first + 1; second < placed.Count; second++)
            {
                if (Finding(placed[first], placed[second], conditions) is { } finding)
                {
                    found.Add(finding);
                }
            }
        }

        return found;
    }

    private static MachineProblem? Finding(PlacedPart first, PlacedPart second, MachineConditions conditions)
    {
        if (IsContainerOf(first, second, conditions) || IsContainerOf(second, first, conditions) || first.IsPieceOf(second) || second.IsPieceOf(first))
        {
            return null;
        }

        var allowed = Math.Max(conditions.Rules.TouchAllowance, SitIn(first, second, conditions));
        var shared = first.Box.Intersection(second.Box).Size;
        if (!(shared.X > allowed && shared.Y > allowed && shared.Z > allowed))
        {
            return null;
        }

        var amount = $"{MachineText.Metres(shared.X)} by {MachineText.Metres(shared.Y)} by {MachineText.Metres(shared.Z)}";
        return new MachineProblem(first.Name, Kind, $"runs into {second.Name}: their boxes overlap by {amount}, and at most {MachineText.Metres(allowed)} is allowed", Severity.Error);
    }

    private static bool IsContainerOf(PlacedPart holder, PlacedPart other, MachineConditions conditions) =>
        conditions.Rules.Containers.Contains(holder.Part.Part.Kind) && holder.Holds(other);

    // The depth a part may sit in the part it is fitted in, from the type of the slot it is fitted in; 0 for two parts that are not holder and held.
    private static double SitIn(PlacedPart first, PlacedPart second, MachineConditions conditions)
    {
        var (holder, held) = ReferenceEquals(second.Holder, first) ? (first, second) : ReferenceEquals(first.Holder, second) ? (second, first) : (null, null);
        var takes = holder?.Part.Part.Slots.FirstOrDefault(slot => slot.Point == held!.Part.Slot)?.Takes;
        return takes is not null && conditions.Rules.SlotType(takes) is { } type ? type.SitIn : 0;
    }
}
