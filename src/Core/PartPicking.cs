using System;
using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>Where a pointer ray met one mesh: which mesh, how far along the ray, and its part's label (null for an unnamed part).</summary>
/// <param name="Id">The caller's identifier for the mesh.</param>
/// <param name="Distance">Distance along the ray, in metres.</param>
/// <param name="Label">The name shown for the part, or null when it has none (the case body).</param>
public sealed record PartHit(int Id, double Distance, string? Label);

/// <summary>Decides which of the meshes a pointer ray met is the one under the pointer.</summary>
public static class PartPicking
{
    /// <summary>
    /// How far behind the nearest hit a labelled part may be and still win: a part set flush into
    /// a face of the case (a vent grille, a button) and that face are the same surface for the eye.
    /// </summary>
    public const double FlushTolerance = 0.002;

    /// <summary>
    /// The hit under the pointer, or null when nothing was hit or the nearest thing is an unnamed
    /// part with nothing named flush with it. Of the hits within <see cref="FlushTolerance"/> of the
    /// nearest, a labelled one wins (the nearest of them when several are).
    /// </summary>
    public static PartHit? Choose(IEnumerable<PartHit> hits)
    {
        ArgumentNullException.ThrowIfNull(hits);
        var all = new List<PartHit>(hits);
        PartHit? nearest = null;
        foreach (var hit in all)
        {
            if (nearest is null || hit.Distance < nearest.Distance)
            {
                nearest = hit;
            }
        }

        if (nearest is null)
        {
            return null;
        }

        PartHit? best = null;
        foreach (var hit in all)
        {
            if (hit.Label is not null
                && hit.Distance <= nearest.Distance + FlushTolerance
                && (best is null || hit.Distance < best.Distance))
            {
                best = hit;
            }
        }

        var chosen = best ?? nearest;
        return chosen.Label is null ? null : chosen;
    }
}
