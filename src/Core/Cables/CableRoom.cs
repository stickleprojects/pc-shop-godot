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

    /// <summary>The farthest from a drop point a dropped plug is moved to find room, in metres.</summary>
    public const float MostSnap = 0.1f;

    /// <summary>
    /// Where a plug dropped at <paramref name="point"/> is put down (Kieron, 21 Dec 2026: a drop on an invalid spot "snaps to the nearest safe spot"): the point itself, kept inside the case, when a
    /// plug lying there with its lead rising (<see cref="Vector3.Up"/>) has room; else the nearest point with room on a grid of <see cref="GridRouter.CellSize"/> round it, within
    /// <see cref="MostSnap"/>; null when there is none. <paramref name="home"/> is the plug's own connector, whose run it may lie on.
    /// </summary>
    public Vector3? NearestClear(Vector3 point, Vector3 home)
    {
        var inside = point.Clamp(Bounds.Position, Bounds.End);
        var steps = Mathf.CeilToInt(MostSnap / GridRouter.CellSize);
        for (var shell = 0; shell <= steps; shell++)
        {
            Vector3? best = null;
            for (var x = -shell; x <= shell; x++)
            {
                for (var y = -shell; y <= shell; y++)
                {
                    for (var z = -shell; z <= shell; z++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z))) != shell)
                        {
                            continue;
                        }

                        var candidate = inside + (new Vector3(x, y, z) * GridRouter.CellSize);
                        if ((best is null || candidate.DistanceTo(inside) < best.Value.DistanceTo(inside)) && IsClear(candidate, home) && IsColumnClear(candidate, Vector3.Up, home))
                        {
                            best = candidate;
                        }
                    }
                }
            }

            if (best is not null)
            {
                return best;
            }
        }

        return null;
    }

    /// <summary>True when the straight run of <see cref="GridRouter.PlugExitLength"/> from <paramref name="point"/> along <paramref name="way"/> is inside the case and outside every part (the router clears the cells round its first cell, so the run may touch one), all along it and not only at its end.</summary>
    public bool IsColumnClear(Vector3 point, Vector3 way, Vector3 home)
    {
        var steps = (int)Math.Ceiling(GridRouter.PlugExitLength / GridRouter.CellSize);
        return Enumerable.Range(1, steps).All(step => IsClear(point + (way * GridRouter.PlugExitLength * step / steps), home, touching: true));
    }

    // How far the point is from the run from a to b.
    private static float FromRun(Vector3 point, Vector3 a, Vector3 b)
    {
        var run = b - a;
        var along = Math.Clamp((point - a).Dot(run) / run.LengthSquared(), 0f, 1f);
        return point.DistanceTo(a + (run * along));
    }
}
