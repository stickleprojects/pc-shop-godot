using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// A fitted part in the machine's own space (the case's), as simple boxes: where its origin stands (the holder's slot point times the part's own placement) and the box
/// its model fills there. The same placement the game makes when it puts a model on its slot point, worked out from the models' data and not from nodes. A part's box is
/// its model without its pieces; each piece is placed as a part of its own, held by its parent, with the box of its node, and holds the parts fitted in its slots.
/// </summary>
/// <param name="Part">The fitted part; for a piece, a part made of it with the parts fitted in its slots (<see cref="Core.Part.OfPiece"/>).</param>
/// <param name="Holder">The placed part it is fitted in; null for the root; a piece's is its parent.</param>
/// <param name="Origin">Where the part's own frame stands in the machine's space; a piece's is its parent's, since its node's place is already in its box.</param>
/// <param name="Box">The box of the part's model there (conservative where a turn is not a quarter turn).</param>
/// <param name="Model">The model whose points hold the slots of the parts fitted in this one: the part's own model, and a piece's parent's.</param>
public sealed record PlacedPart(FittedPart Part, PlacedPart? Holder, Transform3D Origin, Aabb Box, GlbBounds Model)
{
    /// <summary>Every part of the tree from <paramref name="root"/> down, placed, each piece after its parent; a part with no model, or fitted at a point its holder's model lacks, is left out with the parts in it (the opening rule reports it).</summary>
    public static IReadOnlyList<PlacedPart> Of(FittedPart root, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(conditions);
        var all = new List<PlacedPart>();
        if (conditions.Models(root.Part.Id) is { } model)
        {
            Add(Place(root, null, Transform3D.Identity, model), conditions, all);
        }

        return all;
    }

    /// <summary>The part's name in a finding, as <see cref="MachineConditions.NameOf"/> gives it: its id, and where it is fitted; a piece's is its own id.</summary>
    public string Name => Holder is null || Part.Part.IsPiece ? Part.Part.Id : $"{Part.Part.Id} (in {Part.Slot} of {Holder.Part.Part.Id})";

    /// <summary>True when this is a piece held by <paramref name="parent"/>.</summary>
    public bool IsPieceOf(PlacedPart parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return Part.Part.IsPiece && ReferenceEquals(Holder, parent);
    }

    /// <summary>True when <paramref name="other"/> is this part, or is fitted in it, at any depth.</summary>
    public bool Holds(PlacedPart other)
    {
        ArgumentNullException.ThrowIfNull(other);
        for (var at = other; at is not null; at = at.Holder)
        {
            if (ReferenceEquals(at, this))
            {
                return true;
            }
        }

        return false;
    }

    // The part placed at <origin>: its box is that of its model without its pieces.
    private static PlacedPart Place(FittedPart part, PlacedPart? holder, Transform3D origin, GlbBounds model) =>
        new(part, holder, origin, origin * model.Without(part.Part.PieceNodes).Box, model);

    private static void Add(PlacedPart placed, MachineConditions conditions, List<PlacedPart> all)
    {
        all.Add(placed);
        foreach (var piece in placed.Part.Part.Pieces)
        {
            if (placed.Model.NodeBox(piece.Node) is { } box)
            {
                var held = placed.Part.Parts.Where(inside => piece.Slots.Any(slot => slot.Point == inside.Slot)).ToList();
                var asPart = new FittedPart(placed.Part.Part.OfPiece(piece), piece.Node, held, []);
                Add(new PlacedPart(asPart, placed, placed.Origin, placed.Origin * box, placed.Model), conditions, all);
            }
        }

        foreach (var inside in placed.Part.Parts.Where(inside => placed.Part.Part.PieceHolding(inside.Slot) is null))
        {
            if (conditions.Models(inside.Part.Id) is { } insideModel && placed.Model.Point(inside.Slot) is { } point)
            {
                Add(Place(inside, placed, placed.Origin * point, insideModel), conditions, all);
            }
        }
    }
}
