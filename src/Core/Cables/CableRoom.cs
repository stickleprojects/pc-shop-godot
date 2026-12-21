using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>
/// The room a loose plug may hang in (change 0038): inside the case, clear of every part's box by <paramref name="Clearance"/>, and clear of every connector's run (the straight start of the lead
/// a plug in it has, <see cref="GridRouter.PlugExitLength"/> long) by twice that, room for a lead each side. The game gives the boxes, the inside of the case and the connectors (CableSpace); the
/// clearance is the widest any cable needs beside a part, so that a plug hanging there leaves room for its lead whatever the cable.
/// </summary>
/// <param name="Parts">The boxes of the parts.</param>
/// <param name="Bounds">The inside of the case.</param>
/// <param name="Clearance">How far from every part's box a point must be, in metres.</param>
/// <param name="Connectors">Every connector's point and the way a plug in it points.</param>
public sealed record CableRoom(IReadOnlyList<Aabb> Parts, Aabb Bounds, float Clearance, IReadOnlyList<(Vector3 Point, Vector3 Normal)> Connectors)
{
    // A connector's run needs room for a lead beside it and for the loose plug's own.
    private const float RunsEachSide = 2f;

    /// <summary>The room among <paramref name="parts"/> inside <paramref name="bounds"/>, with <paramref name="connectors"/>, for the cables of <paramref name="types"/>: the widest clearance of them beside a part.</summary>
    public static CableRoom For(IReadOnlyList<Aabb> parts, Aabb bounds, IEnumerable<CableType> types, IReadOnlyList<(Vector3 Point, Vector3 Normal)> connectors)
    {
        ArgumentNullException.ThrowIfNull(types);
        return new CableRoom(parts, bounds, types.Select(type => type.ClearanceRadius).DefaultIfEmpty(0f).Max() + GridRouter.PartClearance, connectors);
    }

    /// <summary>
    /// True when <paramref name="point"/> is inside the case, clear of every part (by <see cref="Clearance"/>, or only outside it when <paramref name="touching"/>: the router clears the cells
    /// round a lead's first cell, so its start may touch a part), and clear of the run of every connector but the one at <paramref name="home"/>.
    /// </summary>
    public bool IsClear(Vector3 point, Vector3 home, bool touching = false)
    {
        var clearance = touching ? 0f : Clearance;
        if (!Bounds.HasPoint(point) || Parts.Any(part => part.Grow(clearance).HasPoint(point)))
        {
            return false;
        }

        return Connectors.Where(connector => connector.Point != home).All(connector => FromRun(point, connector.Point, connector.Point + (connector.Normal * GridRouter.PlugExitLength)) >= Clearance * RunsEachSide);
    }

    // How far the point is from the run from a to b.
    private static float FromRun(Vector3 point, Vector3 a, Vector3 b)
    {
        var run = b - a;
        var along = Math.Clamp((point - a).Dot(run) / run.LengthSquared(), 0f, 1f);
        return point.DistanceTo(a + (run * along));
    }
}
