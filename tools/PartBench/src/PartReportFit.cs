using System;
using System.Collections.Generic;
using System.Linq;

using PcShop.Core.Parts;
using PcShop.Domain.Chassis;

namespace PcShop.Tools;

/// <summary>A part fitted into a copy of the pretend PC: the PC with it in, the part as fitted, and the part it is fitted in (rebuilt with it).</summary>
/// <param name="Root">The pretend PC's case, as it is with the part in.</param>
/// <param name="Node">The part, fitted.</param>
/// <param name="Holder">The part it is fitted in.</param>
public sealed record PretendFit(FittedPart Root, FittedPart Node, FittedPart Holder);

/// <summary>
/// Where a part that the pretend PC does not hold is put for the report: the first slot, looking at the case's own slots and then at those of the parts in it, that
/// takes the part. Whether a slot takes it is <see cref="SlotFit"/>'s answer; this only finds the first place. The slot's other occupant, if any, is replaced in the copy.
/// </summary>
public static class PartReportFit
{
    /// <summary>The pretend PC with <paramref name="part"/> in the first slot of <paramref name="holder"/> (or of a part in it) that takes it; null when no slot does.</summary>
    public static PretendFit? Into(FittedPart holder, Part part)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentNullException.ThrowIfNull(part);
        foreach (var own in holder.Part.Slots)
        {
            if (SlotFit.Refusal(own.Takes, part) is null)
            {
                var node = new FittedPart(part, own.Point, [], []);
                var rebuilt = holder with { Parts = [.. holder.Parts.Where(child => child.Slot != own.Point), node] };
                return new PretendFit(rebuilt, node, rebuilt);
            }
        }

        for (var index = 0; index < holder.Parts.Count; index++)
        {
            if (Into(holder.Parts[index], part) is { } inner)
            {
                var parts = holder.Parts.ToList();
                parts[index] = inner.Root;
                return new PretendFit(holder with { Parts = parts }, inner.Node, inner.Holder);
            }
        }

        return null;
    }

    /// <summary>The part with the id <paramref name="id"/> in the tree under <paramref name="root"/>, with the part it is fitted in (null for the root); null when the tree has none.</summary>
    public static (FittedPart Node, FittedPart? Holder)? Find(FittedPart root, string id, FittedPart? holder = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root.Part.Id == id)
        {
            return (root, holder);
        }

        foreach (var child in root.Parts)
        {
            if (Find(child, id, root) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
