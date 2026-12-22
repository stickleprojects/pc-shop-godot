using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>One straight stretch a cable is drawn as (change 0038): a box from <paramref name="From"/> to <paramref name="To"/> whose width runs along <paramref name="Across"/> (a unit vector at right angles to the stretch).</summary>
public readonly record struct CablePiece(Vector3 From, Vector3 To, Vector3 Across);

/// <summary>
/// What a laid cable is drawn as: the straight stretches the game turns into boxes (Kieron's playtest, 21 Dec 2026). A stretch follows the route to within <see cref="Tolerance"/>, so a corner is never cut
/// across. A flat ribbon bends only across its thickness, as a real one does: at a bend its width lies along the axis of the bend, and between two bends of different axes it twists. Plain geometry on
/// Godot's value types, so that the rules a drawn cable must keep are tested here.
/// </summary>
public static class CablePieces
{
    /// <summary>How far, in metres, a drawn stretch may lie from the route it follows: inside the router's clearance from a part beyond a lead's radius.</summary>
    public const float Tolerance = 0.0015f;

    /// <summary>How much of a ribbon at each plug lies flat, along the way the plug points with its width along the connector's long side, before it may twist or turn (Kieron, 22 Dec 2026: "its vertical as it nears the floppy to fold at rightangles").</summary>
    public const float FlatEnd = 0.018f;

    private const float SteepRun = 0.95f;

    // Two runs whose directions differ by less than this (the length of their cross product, about 3 degrees) are one straight run, with no bend axis.
    private const float NoBend = 0.05f;

    // The widest twist a single piece of a ribbon is left with, in radians (about 25 degrees): a longer twist is spread over more pieces, up to the most.
    private const float TwistStep = 0.44f;
    private const int MostTwistPieces = 4;

    // A width this short after being taken at right angles to a run was along the run: it has no way across.
    private const float NoWay = 0.001f;

    private const float Half = 0.5f;

    /// <summary>The way across a plug block pointing along <paramref name="normal"/> (out of its connector): the block's width, which a ribbon leaves the plug across.</summary>
    public static Vector3 PlugAcross(Vector3 normal) => Basis.LookingAt(-normal, Math.Abs(normal.Y) > SteepRun ? Vector3.Right : Vector3.Up).X;

    /// <summary>The pieces of a round lead along <paramref name="path"/>: one for each straight stretch of the route.</summary>
    public static IReadOnlyList<CablePiece> Lead(IReadOnlyList<Vector3> path)
    {
        var corners = Corners(path);
        return [.. Enumerable.Range(1, Math.Max(0, corners.Count - 1)).Select(index => new CablePiece(corners[index - 1], corners[index], Level(corners[index] - corners[index - 1])))];
    }

    /// <summary>
    /// The pieces of a flat ribbon along <paramref name="path"/>, whose ends lie across <paramref name="startAcross"/> and <paramref name="endAcross"/> (the plug blocks' widths). Its width lies along the
    /// axis of each bend; between bends it twists from the one to the next. Its first and last <see cref="FlatEnd"/> lie flat across the plug's width.
    /// </summary>
    public static IReadOnlyList<CablePiece> Ribbon(IReadOnlyList<Vector3> path, Vector3 startAcross, Vector3 endAcross)
    {
        var (corners, flatStart, flatEnd) = RibbonCorners(path);
        var pieces = new List<CablePiece>();
        if (corners.Count <= 1)
        {
            return pieces;
        }

        var runs = corners.Zip(corners.Skip(1), (from, to) => (to - from).Normalized()).ToList();
        var axes = new Vector3?[runs.Count + 1];
        for (var corner = 1; corner < runs.Count; corner++)
        {
            var cross = runs[corner - 1].Cross(runs[corner]);
            axes[corner] = cross.Length() > NoBend ? cross.Normalized() : null;
        }

        axes[0] = startAcross;
        axes[runs.Count] = endAcross;
        // the flat end's far side: the width is still the plug's there, so that the stretch from the plug has no twist
        if (flatStart)
        {
            axes[1] = startAcross;
        }

        if (flatEnd)
        {
            axes[runs.Count - 1] = endAcross;
        }
        var before = (Vector3?)null;
        for (var run = 0; run < runs.Count; run++)
        {
            var along = runs[run];
            var start = AcrossRun(axes[run] ?? before, along);
            if (before is { } previous && start.Dot(previous) < 0)
            {
                start = -start;
            }

            var end = AcrossRun(axes[run + 1] ?? start, along);
            if (end.Dot(start) < 0)
            {
                end = -end;
            }

            var twist = Mathf.Atan2(along.Dot(start.Cross(end)), start.Dot(end));
            var parts = Math.Clamp(Mathf.CeilToInt(Math.Abs(twist) / TwistStep), 1, MostTwistPieces);
            for (var part = 0; part < parts; part++)
            {
                var across = start.Rotated(along, twist * (part + Half) / parts);
                pieces.Add(new CablePiece(corners[run].Lerp(corners[run + 1], part / (float)parts), corners[run].Lerp(corners[run + 1], (part + 1) / (float)parts), across));
            }

            before = end;
        }

        return pieces;
    }

    // The corners of a ribbon: as a lead's, with a corner kept where each flat end stops, whether or not the route turns there; true for each end that has one (a route too short for both has none).
    private static (List<Vector3> Corners, bool FlatStart, bool FlatEnd) RibbonCorners(IReadOnlyList<Vector3> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count == 0 || CableCheck.Length(path) <= FlatEnd + FlatEnd)
        {
            return (Corners(path), false, false);
        }

        var (head, rest) = Cut(path, FlatEnd);
        var (tail, middle) = Cut([.. rest.Reverse()], FlatEnd);
        var corners = new List<Vector3> { head[0], head[^1] };
        corners.AddRange(Corners([.. middle.Reverse()]).Skip(1));
        corners.Add(tail[0]);
        return (corners, true, true);
    }

    // The route cut at the distance along it: what comes before the cut and what comes after, each ending or starting at the cut.
    private static (IReadOnlyList<Vector3> Before, IReadOnlyList<Vector3> After) Cut(IReadOnlyList<Vector3> path, float at)
    {
        var walked = 0f;
        for (var index = 1; index < path.Count; index++)
        {
            var step = path[index - 1].DistanceTo(path[index]);
            if (step > 0 && walked + step >= at)
            {
                var cut = path[index - 1].Lerp(path[index], (at - walked) / step);
                return ([.. path.Take(index), cut], [cut, .. path.Skip(index)]);
            }

            walked += step;
        }

        return (path, [path[^1]]);
    }

    // The corners of the route: the points of it that a straight stretch between neighbours would stray more than the tolerance from.
    private static List<Vector3> Corners(IReadOnlyList<Vector3> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var kept = new List<Vector3>();
        if (path.Count == 0)
        {
            return kept;
        }

        kept.Add(path[0]);
        Simplify(path, 0, path.Count - 1, kept);
        return kept;
    }

    private static void Simplify(IReadOnlyList<Vector3> path, int first, int last, List<Vector3> kept)
    {
        var worst = 0f;
        var at = -1;
        for (var index = first + 1; index < last; index++)
        {
            var away = Away(path[index], path[first], path[last]);
            if (away > worst)
            {
                (worst, at) = (away, index);
            }
        }

        if (at >= 0 && worst > Tolerance)
        {
            Simplify(path, first, at, kept);
            Simplify(path, at, last, kept);
        }
        else if (path[last].DistanceTo(kept[^1]) > 0)
        {
            kept.Add(path[last]);
        }
    }

    private static float Away(Vector3 point, Vector3 from, Vector3 to)
    {
        var along = to - from;
        var share = along.LengthSquared() > 0 ? Math.Clamp((point - from).Dot(along) / along.LengthSquared(), 0f, 1f) : 0f;
        return point.DistanceTo(from + (along * share));
    }

    // A width across a run: the way wanted, taken to be at right angles to the run; a run flat to the board or up and down has a way of its own when none is wanted.
    private static Vector3 AcrossRun(Vector3? wanted, Vector3 along)
    {
        if (wanted is { } way)
        {
            var across = way - (along * way.Dot(along));
            if (across.Length() > NoWay)
            {
                return across.Normalized();
            }
        }

        return Level(along);
    }

    private static Vector3 Level(Vector3 run)
    {
        var along = run.Normalized();
        return Basis.LookingAt(along, Math.Abs(along.Y) > SteepRun ? Vector3.Right : Vector3.Up).X;
    }
}
