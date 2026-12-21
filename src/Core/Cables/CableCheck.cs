using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>
/// Judges laid cables (change 0038, R8): do they pass through each other, through a part, or out of the case. The same figures serve the tests, the machine check and a log line when a cable
/// is added. It works on samples, so it is exact only to the spacing of the samples; the router's clearances are wider than that.
/// </summary>
public static class CableCheck
{
    /// <summary>The sharpest turn the centre line may make between two runs of samples, in degrees: sharper looks like a kink in a thin lead (plan, after its review of the routes).</summary>
    public const float TurnLimitDegrees = 30f;

    // Near a cable's own two ends its plug enters its part, so a sample there is no hit. A plug and its housing are a few centimetres long.
    private const float EndReach = 0.03f;

    // Near a start that two cables share (the supply's one hole), they may touch. The leads leave together and part within about a hand's width.
    private const float SharedReach = 0.08f;

    // Two ends are the same hole when they are this close: far below a grid cell, so no two different holes count.
    private const float SameEndTolerance = 0.002f;

    // A sample inside a part's box by less than this is on its skin, not through it (the box edges are rounded off by the sampling).
    private const float PartSkin = 0.001f;

    /// <summary>The overlaps, part hits and out-of-case samples of <paramref name="cables"/> among <paramref name="parts"/> inside <paramref name="bounds"/>.</summary>
    public static CableReport Evaluate(IReadOnlyList<LaidCable> cables, IReadOnlyList<Aabb> parts, Aabb bounds)
    {
        ArgumentNullException.ThrowIfNull(cables);
        ArgumentNullException.ThrowIfNull(parts);
        var hits = 0;
        var outside = 0;
        foreach (var path in cables.Select(cable => cable.Path))
        {
            foreach (var point in path)
            {
                if (!bounds.HasPoint(point))
                {
                    outside++;
                }

                if (point.DistanceTo(path[0]) < EndReach || point.DistanceTo(path[^1]) < EndReach)
                {
                    continue;
                }

                if (parts.Any(part => part.Grow(-PartSkin).HasPoint(point)))
                {
                    hits++;
                }
            }
        }

        var overlaps = 0;
        var gap = float.PositiveInfinity;
        var worst = "";
        for (var i = 0; i < cables.Count; i++)
        {
            for (var j = i + 1; j < cables.Count; j++)
            {
                var need = cables[i].Radius + cables[j].Radius;
                var shared = SharedPoints(cables[i].Path, cables[j].Path);
                foreach (var p in cables[i].Path.Where(p => !shared.Any(m => p.DistanceTo(m) < SharedReach)))
                {
                    foreach (var q in cables[j].Path)
                    {
                        var d = p.DistanceTo(q) - need;
                        gap = Math.Min(gap, d);
                        if (d < 0)
                        {
                            overlaps++;
                        }

                        if (d <= gap)
                        {
                            worst = string.Create(CultureInfo.InvariantCulture, $"cables {i} and {j} at ({p.X:0.000}, {p.Y:0.000}, {p.Z:0.000})");
                        }
                    }
                }
            }
        }

        return new CableReport(overlaps, gap, hits, outside, cables.Select(cable => Length(cable.Path)).ToList(), worst);
    }

    /// <summary>The length of <paramref name="path"/> in metres.</summary>
    public static float Length(IReadOnlyList<Vector3> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var total = 0f;
        for (var i = 1; i < path.Count; i++)
        {
            total += path[i - 1].DistanceTo(path[i]);
        }

        return total;
    }

    /// <summary>The sharpest turn in degrees between two successive runs of samples of <paramref name="path"/>; 0 for a path of fewer than three samples or a straight one.</summary>
    public static float SharpestTurnDegrees(IReadOnlyList<Vector3> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var sharpest = 0f;
        for (var i = 1; i + 1 < path.Count; i++)
        {
            var before = path[i] - path[i - 1];
            var after = path[i + 1] - path[i];
            if (before.LengthSquared() > 0 && after.LengthSquared() > 0)
            {
                sharpest = Math.Max(sharpest, Mathf.RadToDeg(before.AngleTo(after)));
            }
        }

        return sharpest;
    }

    // The points where the two cables share an end: the same hole, or one's plug partway along the other.
    private static List<Vector3> SharedPoints(IReadOnlyList<Vector3> a, IReadOnlyList<Vector3> b)
    {
        var shared = new List<Vector3>();
        foreach (var end in new[] { a[0], a[^1] })
        {
            if (b[0].DistanceTo(end) < SameEndTolerance || b[^1].DistanceTo(end) < SameEndTolerance)
            {
                shared.Add(end);
            }
        }

        return shared;
    }
}
