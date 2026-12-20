using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Checks;

/// <summary>
/// Whether a part can physically go in its slot (R4): it is the right type for the slot, it is no larger than the slot type's opening in each measurement the
/// type fixes (a drive bay fixes the width, and leaves the height and the depth free), and a part that has slots of its own is no smaller than the opening of the
/// type each takes (a 1-inch cage with a 5.25-inch slot). A part that runs into something is the room check's business, not this one's.
/// </summary>
public sealed class OpeningRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "opening";

    // The models hold their sizes as 32-bit floats: a part drawn exactly as wide as the opening can measure a hair over it. 10 micrometres is far below any size drawn.
    private const double ModelRounding = 0.00001;

    /// <inheritdoc />
    public bool Applies(FittedPart part) => true;

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);
        var name = conditions.NameOf(part);
        MachineProblem Error(string message) => new(name, Kind, message, Severity.Error);
        var found = new List<MachineProblem>();
        var model = conditions.ModelOf(part.Part);
        if (model is null)
        {
            return conditions.Holder is null && part.Part.Slots.Count == 0 ? found : [Error("has no model (model.glb) to measure: its size cannot be checked")];
        }

        if (conditions.Holder is not null)
        {
            found.AddRange(CheckSlotItGoesIn(part, conditions, model).Select(Error));
        }

        foreach (var own in part.Part.Slots)
        {
            found.AddRange(CheckOwnSlot(part, own, conditions, model).Select(Error));
        }

        return found;
    }

    // What is wrong with the part going in the slot of its holder.
    private static IEnumerable<string> CheckSlotItGoesIn(FittedPart part, MachineConditions conditions, GlbBounds model)
    {
        var holder = conditions.Holder!.Part.Id;
        var takes = conditions.SlotTakes(part);
        if (takes is null)
        {
            yield return $"is fitted in '{part.Slot}', which {holder} does not have";
            yield break;
        }

        if (SlotFit.Refusal(takes, part.Part) is { } refusal)
        {
            yield return $"cannot go in '{part.Slot}': {refusal}";
            yield break;
        }

        var type = conditions.Rules.SlotType(takes);
        if (type is null)
        {
            yield return $"is fitted in a '{takes}' slot, which the machine rules have no data for";
            yield break;
        }

        foreach (var (measurement, allowed) in type.Opening)
        {
            var found = Measurements.Of(model.Size, measurement);
            if (found > allowed + ModelRounding)
            {
                yield return $"is too big for '{part.Slot}': its {type.Label(measurement)} is {MachineText.Metres(found)}, and the opening of a '{takes}' slot allows {MachineText.Metres(allowed)}";
            }
        }
    }

    // What is wrong with one slot the part has: the part must be at least as big as the opening of the type the slot takes, in each measurement the type fixes.
    private static IEnumerable<string> CheckOwnSlot(FittedPart part, PartSlot own, MachineConditions conditions, GlbBounds model)
    {
        var type = conditions.Rules.SlotType(own.Takes);
        if (type is null)
        {
            yield return $"has the slot '{own.Point}' for '{own.Takes}' parts, which the machine rules have no data for";
            yield break;
        }

        if (type.Opening.Count == 0)
        {
            yield break;
        }

        if (model.Point(own.Point) is not { } place)
        {
            yield return $"has the slot '{own.Point}' in its data but its model has no such point";
            yield break;
        }

        // A slot of a piece is measured against the piece, whose box is its node's; any other against the part's own model.
        var size = part.Part.PieceHolding(own.Point) is { } piece && conditions.Models(part.Part.Id)?.NodeBox(piece.Node) is { } pieceBox ? pieceBox.Size : model.Size;
        foreach (var (measurement, needed) in type.Opening)
        {
            // The opening's axis, turned by the slot's own placement, is along an axis of the part: the part must reach as far along it. A turn that is not a quarter turn makes the axis a mix, and the nearest one is used.
            var (along, share) = Measurements.AlongPart(place.Basis, measurement);
            var required = needed * share;
            var found = size[along];
            if (found + ModelRounding < required)
            {
                yield return $"is too small for its own slot '{own.Point}': its model is {MachineText.Metres(found)} along the {type.Label(measurement)} of the '{own.Takes}' opening, which is {MachineText.Metres(required)}";
            }
        }
    }
}
