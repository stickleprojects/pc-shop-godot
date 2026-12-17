using System;
using System.Collections.Generic;
using Godot;

namespace PcShop.Core;

/// <summary>
/// A fitted part in the machine's own space (the case's), as simple boxes: where its origin stands (the holder's slot point times the part's own placement) and the box
/// its model fills there. The same placement the game makes when it puts a model on its slot point, worked out from the models' data and not from nodes.
/// </summary>
/// <param name="Part">The fitted part.</param>
/// <param name="Holder">The placed part it is fitted in; null for the root.</param>
/// <param name="Origin">Where the part's own frame stands in the machine's space.</param>
/// <param name="Box">The box of the part's model there (conservative where a turn is not a quarter turn).</param>
internal sealed record PlacedPart(FittedPart Part, PlacedPart? Holder, Transform3D Origin, Aabb Box)
{
    /// <summary>Every part of the tree from <paramref name="root"/> down, placed; a part with no model, or fitted at a point its holder's model lacks, is left out with the parts in it (the opening rule reports it).</summary>
    public static IReadOnlyList<PlacedPart> Of(FittedPart root, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(conditions);
        var all = new List<PlacedPart>();
        if (conditions.Models(root.Part.Id) is { } model)
        {
            Add(new PlacedPart(root, null, Transform3D.Identity, Transform3D.Identity * model.Box), model, conditions, all);
        }

        return all;
    }

    /// <summary>The part's name in a finding, as <see cref="MachineConditions.NameOf"/> gives it: its id, and where it is fitted.</summary>
    public string Name => Holder is null ? Part.Part.Id : $"{Part.Part.Id} (in {Part.Slot} of {Holder.Part.Part.Id})";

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

    private static void Add(PlacedPart placed, GlbBounds model, MachineConditions conditions, List<PlacedPart> all)
    {
        all.Add(placed);
        foreach (var inside in placed.Part.Parts)
        {
            if (conditions.Models(inside.Part.Id) is { } insideModel && model.Point(inside.Slot) is { } point)
            {
                var origin = placed.Origin * point;
                Add(new PlacedPart(inside, placed, origin, origin * insideModel.Box), insideModel, conditions, all);
            }
        }
    }
}
