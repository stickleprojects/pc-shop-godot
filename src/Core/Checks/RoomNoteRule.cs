using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// The notes about room (R10), never an error: a fitted part that sticks out of the case's box, by how much (a hole in a wall is fine, so this is only a note: the parts
/// are not checked against the case's real walls); and a slot whose standard-size room has no free space, so that a standard-size part fitted there would run into
/// another fitted part or stick out of the case (a case too tight for a standard power supply). Like <see cref="CollisionRule"/> it is asked of the root.
/// A part larger than the standard size that fits is <see cref="SizeNoteRule"/>'s note.
/// </summary>
public sealed class RoomNoteRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "room";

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
        if (placed.Count == 0)
        {
            return [];
        }

        var found = new List<MachineProblem>();
        foreach (var inside in placed.Skip(1))
        {
            if (Beyond(inside.Box, placed[0].Box, conditions.Rules.TouchAllowance) is { } by)
            {
                found.Add(new MachineProblem(inside.Name, Kind, $"sticks out of the case's box by {MachineText.Metres(by)}", Severity.Note));
            }
        }

        foreach (var holder in placed)
        {
            found.AddRange(TightSlots(holder, placed, conditions));
        }

        return found;
    }

    // How far the box is outside the container's, the most along any axis; null when it is within it, give or take the allowance.
    private static double? Beyond(Aabb box, Aabb container, double touch)
    {
        var over = new[]
        {
            container.Position.X - box.Position.X, box.End.X - container.End.X,
            container.Position.Y - box.Position.Y, box.End.Y - container.End.Y,
            container.Position.Z - box.Position.Z, box.End.Z - container.End.Z,
        }.Max();
        return over > touch ? over : null;
    }

    // The notes for the slots of one part: the room a standard-size part would need in each slot that has a standard size, against the case's box and everything fitted
    // outside that slot. The part that holds the slot may be overlapped by the depth the slot type says a part sits in it; a container holding the slot is not compared.
    private static IEnumerable<MachineProblem> TightSlots(PlacedPart holder, IReadOnlyList<PlacedPart> placed, MachineConditions conditions)
    {
        var touch = conditions.Rules.TouchAllowance;
        foreach (var slot in holder.Part.Part.OwnSlots)
        {
            if (conditions.Rules.SlotType(slot.Takes) is not { Standard.Count: > 0 } type || holder.Model.Point(slot.Point) is not { } point)
            {
                continue;
            }

            var room = holder.Origin * point * SlotBoxes.Room(type, touch);
            var none = $"has no room for a standard-size part in '{slot.Point}'";
            if (Beyond(room, placed[0].Box, touch) is { } by)
            {
                yield return new MachineProblem(holder.Name, Kind, $"{none}: it would stick out of the case's box by {MachineText.Metres(by)}", Severity.Note);
            }

            var occupant = placed.FirstOrDefault(other => ReferenceEquals(other.Holder, holder) && other.Part.Slot == slot.Point);
            foreach (var other in placed.Where(other => !(occupant?.Holds(other) ?? false) && !Contains(other, holder, conditions)))
            {
                var allowed = ReferenceEquals(other, holder) ? Math.Max(touch, type.SitIn) : touch;
                var shared = room.Intersection(other.Box).Size;
                if (shared.X > allowed && shared.Y > allowed && shared.Z > allowed)
                {
                    yield return new MachineProblem(holder.Name, Kind, $"{none}: it would run into {other.Name}", Severity.Note);
                }
            }
        }
    }

    // True when <container> is a container (a kind in the rules) that holds <part>, or is the part itself: such a box is not compared with what is in it.
    private static bool Contains(PlacedPart container, PlacedPart part, MachineConditions conditions) =>
        conditions.Rules.Containers.Contains(container.Part.Part.Kind) && container.Holds(part);
}
