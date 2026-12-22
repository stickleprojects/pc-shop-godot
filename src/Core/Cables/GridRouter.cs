using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>
/// Routes ONE new cable round the parts and the cables already laid, which never move (so adding a cable never rearranges the others; change 0038, R8). A 3D A* on a grid whose blocked cells are
/// the parts' boxes and a margin round every laid cable; a cost per bend keeps runs straight, and running beside a laid cable is cheaper, so cables bundle. Plain data in, a route out, on Godot's value
/// types only: it holds no node and no state between calls, so it can run off the main thread.
/// </summary>
public sealed class GridRouter : ICableRouter
{
    /// <summary>The side of a grid cell, in metres: fine enough for a thin lead to lie beside its neighbour, coarse enough for the search to stay quick across the whole case.</summary>
    public const float CellSize = 0.005f;

    /// <summary>Clearance from a part beyond the cable's own radius, so the drawn lead never touches the part's box.</summary>
    public const float PartClearance = 0.002f;

    // Clearance between two cables beyond their radii, so a drawn pair never touch.
    private const float CableGap = 0.003f;

    // How far beside a laid cable still counts as bundled with it.
    private const float BundleReach = 0.010f;

    // What a step beside a laid cable costs against a free step: below 1, so that cables run together instead of apart.
    private const float BundleStepCost = 0.5f;

    // A turn costs this many cells of straight run: high enough for straight runs and few corners, low enough for a detour to be worth a wall.
    private const float BendCost = 2.5f;

    // Climbing costs a little more than running flat: leads lie along the board, not over it.
    private const float RiseCost = 1.3f;

    /// <summary>The plug's straight run out of its part before the search begins, so that a lead leaves square.</summary>
    public const float PlugExitLength = 0.025f;

    /// <summary>A ribbon's straight run out of its plug where there is room for it: long enough for its flat end (<see cref="CablePieces.FlatEnd"/>) and, past that, room to twist before it first turns.</summary>
    public const float RibbonExitLength = 0.035f;

    // How far from a corner the rounding starts; and the share of the shorter neighbouring run it may use, so two rounded corners never overlap.
    private const float CornerReach = 0.006f;
    private const float CornerReachShare = 0.4f;

    // Laid cables that start at the same point (the supply's one hole) run together this far from it.
    private const float SharedStartReach = 0.08f;

    // The first search box: the two ends and their exits, grown by this; a detour that leaves it widens the search by WideningFactor, and the last search takes the whole case.
    private const float SearchMargin = 0.08f;
    private const float WideningFactor = 3f;
    private const float WholeCaseMargin = float.MaxValue / 4;

    // Laid cables farther than this beyond the search box cannot matter to it.
    private const float LaidCableReach = 0.05f;

    /// <summary>
    /// Two ends are in the same plug block when they are this close, in metres: the width of the supply's plug block, where its outlets stand side by side (a few millimetres apart, closer than the room
    /// two cables need beside each other). Cables that start in one block leave together, and part within <c>SharedStartReach</c>.
    /// </summary>
    public const float PlugBlockReach = 0.016f;

    // The spacing of the samples of a route, and the number of steps a rounded corner is drawn in.
    private const float SampleSpacing = 0.006f;
    private const int CornerSteps = 6;

    // In a quadratic curve through three control points the middle one is weighted by this, so that the curve leans towards the corner and starts and ends along the runs.
    private const float BezierMiddleWeight = 2f;

    // A straight run is tried for parts and cables at this share of a cell, so that it cannot slip past the corner of one; and the rounding a right angle is allowed.
    private const float ClearSample = 0.25f;
    private const float RoundingSlack = 0.001f;

    // The step, in metres, in which a longer exit is tried against the parts.
    private const float ExitStep = 0.0005f;

    // The centre of a cell is half a cell from its corner.
    private const float CellCentre = 0.5f;

    // The cells round a plug are free: the plug itself stands there. One cell each way.
    private const int PlugClearCells = 1;

    // The cells of a 3D grid have six neighbours; the search state also remembers the way a cell was entered, so that a turn can cost.
    private static readonly Vector3I[] Moves = [new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)];
    private static readonly int NoMove = Moves.Length;
    private static readonly int Directions = Moves.Length + 1;
    private static readonly float[] SearchMargins = [SearchMargin, SearchMargin * WideningFactor, WholeCaseMargin];

    /// <inheritdoc />
    public RouteResult Route(CableRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // the small box round the two ends first (quick); a detour that leaves it, or no way through it, widens the search, ending with the whole case
        var last = RouteResult.None("no search was made");
        foreach (var margin in SearchMargins)
        {
            last = Search(request, margin);
            if (last.Found)
            {
                return last;
            }
        }

        return last;
    }

    // How far the cable runs straight out of a plug: what is asked for, cut short where a part stands in the way, but never below a lead's own exit. A part whose box, with its clearance, holds the
    // plug itself is the plug's own and does not count.
    private static float ExitLength(CableRequest request, Vector3 plug, Vector3 normal)
    {
        var inTheWay = request.Parts.Select(part => part.Grow(request.Radius + PartClearance)).Where(part => !part.HasPoint(plug)).ToList();
        var length = PlugExitLength;
        while (length < request.ExitLength && !inTheWay.Any(part => part.HasPoint(plug + (normal * Math.Min(length + ExitStep, request.ExitLength)))))
        {
            length = Math.Min(length + ExitStep, request.ExitLength);
        }

        return length;
    }

    private static RouteResult Search(CableRequest request, float searchMargin)
    {
        var from = request.From;
        var to = request.To;
        var radius = request.Radius;
        var exit = from + (request.FromNormal * ExitLength(request, from, request.FromNormal));
        var entry = to + (request.ToNormal * ExitLength(request, to, request.ToNormal));
        var box = new Aabb(from, Vector3.Zero).Expand(to).Expand(exit).Expand(entry).Grow(searchMargin).Intersection(request.Bounds);
        if (box.Size.X <= 0 || box.Size.Y <= 0 || box.Size.Z <= 0)
        {
            return RouteResult.None("the ends are outside the case");
        }

        var grid = new Grid(box);
        foreach (var part in request.Parts)
        {
            if (part.Intersects(box))
            {
                grid.Fill(grid.Blocked, part.Grow(radius + PartClearance));
            }
        }

        foreach (var laid in request.Laid)
        {
            var together = SharesEnd(laid.Path, from);
            foreach (var point in laid.Path)
            {
                if (!box.Grow(LaidCableReach).HasPoint(point) || (together && point.DistanceTo(from) < SharedStartReach))
                {
                    continue;
                }

                var need = radius + laid.Radius + CableGap;
                grid.Fill(grid.ByCables, new Aabb(point, Vector3.Zero).Grow(need));
                grid.Fill(grid.Bundled, new Aabb(point, Vector3.Zero).Grow(need + BundleReach));
            }
        }

        var start = grid.CellOf(exit);
        var goal = grid.CellOf(entry);
        if (!grid.Inside(start) || !grid.Inside(goal))
        {
            return RouteResult.None("an end is outside the search box");
        }

        // unlike a part, a cable is never cleared out of the way at the plug
        if (grid.ByCables[grid.Index(start)])
        {
            return RouteResult.None("the start is inside a laid cable's clearance");
        }

        if (grid.ByCables[grid.Index(goal)])
        {
            return RouteResult.None("the goal is inside a laid cable's clearance");
        }

        // nor is the plug's own straight run out to its first cell: a lead laid across it would be crossed (a loose plug hangs where another lead may already lie)
        if (grid.RunMeetsCables(from, exit))
        {
            return RouteResult.None("the start's run out of its plug crosses a laid cable");
        }

        if (grid.RunMeetsCables(to, entry))
        {
            return RouteResult.None("the goal's run out of its plug crosses a laid cable");
        }

        grid.ClearAround(start);
        grid.ClearAround(goal);
        return grid.Find(start, goal, request.FromNormal, request.ToNormal) is { } cells
            ? RouteResult.Of(Rounded([from, .. grid.Straightened([exit, .. cells.Skip(1).SkipLast(1), entry], request.FromNormal, request.ToNormal), to]))
            : RouteResult.None($"the search ran out (box {grid.Size.X}x{grid.Size.Y}x{grid.Size.Z} cells)");
    }

    /// <summary>True when a laid cable starts or ends at <paramref name="point"/>: a cable that leaves by the same hole, or a plug partway along a lead.</summary>
    private static bool SharesEnd(IReadOnlyList<Vector3> path, Vector3 point) => path[0].DistanceTo(point) < PlugBlockReach || path[^1].DistanceTo(point) < PlugBlockReach;

    // The corner points joined by straight runs with each inner corner rounded by a small quadratic curve. The curve starts and ends on the runs, so it stays inside the clearance.
    private static List<Vector3> Rounded(List<Vector3> corners)
    {
        var result = new List<Vector3> { corners[0] };
        for (var k = 1; k < corners.Count; k++)
        {
            var current = corners[k];
            if (k == corners.Count - 1)
            {
                Straight(result, current);
                continue;
            }

            var before = current - corners[k - 1];
            var after = corners[k + 1] - current;
            var reach = Mathf.Min(CornerReach, Mathf.Min(before.Length(), after.Length()) * CornerReachShare);
            var a = current - (before.Normalized() * reach);
            var b = current + (after.Normalized() * reach);
            Straight(result, a);
            for (var step = 1; step <= CornerSteps; step++)
            {
                var t = step / (float)CornerSteps;
                var u = 1 - t;
                result.Add((u * u * a) + (BezierMiddleWeight * u * t * current) + (t * t * b));
            }
        }

        return result;
    }

    private static void Straight(List<Vector3> result, Vector3 to)
    {
        var from = result[^1];
        var steps = Math.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / SampleSpacing));
        for (var i = 1; i <= steps; i++)
        {
            result.Add(from.Lerp(to, i / (float)steps));
        }
    }

    // The grid of one search: the cells a cable may not enter (parts, other cables), the cells beside a laid cable (cheaper), and the A* over them.
    private sealed class Grid
    {
        private readonly Vector3 _origin;

        public Grid(Aabb box)
        {
            _origin = box.Position;
            Size = new Vector3I(Mathf.CeilToInt(box.Size.X / CellSize), Mathf.CeilToInt(box.Size.Y / CellSize), Mathf.CeilToInt(box.Size.Z / CellSize));
            var count = Size.X * Size.Y * Size.Z;
            Blocked = new bool[count];
            Bundled = new bool[count];
            ByCables = new bool[count];
        }

        public Vector3I Size { get; }

        public bool[] Blocked { get; }

        public bool[] Bundled { get; }

        public bool[] ByCables { get; }

        public int Index(Vector3I c) => c.X + (Size.X * (c.Y + (Size.Y * c.Z)));

        public bool Inside(Vector3I c) => c.X >= 0 && c.Y >= 0 && c.Z >= 0 && c.X < Size.X && c.Y < Size.Y && c.Z < Size.Z;

        public Vector3I CellOf(Vector3 p) => new(Mathf.FloorToInt((p.X - _origin.X) / CellSize), Mathf.FloorToInt((p.Y - _origin.Y) / CellSize), Mathf.FloorToInt((p.Z - _origin.Z) / CellSize));

        public void Fill(bool[] mask, Aabb region)
        {
            var lo = CellOf(region.Position);
            var hi = CellOf(region.End);
            for (var z = Math.Max(lo.Z, 0); z <= Math.Min(hi.Z, Size.Z - 1); z++)
            {
                for (var y = Math.Max(lo.Y, 0); y <= Math.Min(hi.Y, Size.Y - 1); y++)
                {
                    for (var x = Math.Max(lo.X, 0); x <= Math.Min(hi.X, Size.X - 1); x++)
                    {
                        mask[Index(new Vector3I(x, y, z))] = true;
                    }
                }
            }
        }

        // The grid path with its stair-steps taken out (Kieron, 22 Dec 2026: "straighten the steps for now, curves later"): from each point kept, straight on to the farthest point of the path that
        // can be reached directly, clear of parts and laid cables, without turning more than a right angle from the run before or into the run to come at the far plug. The same path always
        // gives the same answer.
        public List<Vector3> Straightened(IReadOnlyList<Vector3> path, Vector3 startNormal, Vector3 goalNormal)
        {
            var kept = new List<Vector3> { path[0] };
            var heading = startNormal;
            var at = 0;
            while (at < path.Count - 1)
            {
                var next = path.Count - 1;
                while (next > at + 1 && !(Turns(heading, path[next] - path[at]) && (next < path.Count - 1 || Turns(path[next] - path[at], -goalNormal)) && IsClear(path[at], path[next])))
                {
                    next--;
                }

                heading = path[next] - path[at];
                kept.Add(path[next]);
                at = next;
            }

            return kept;
        }

        // A turn of no more than a right angle from the one direction to the other, rounding in the sums allowed for.
        private static bool Turns(Vector3 from, Vector3 to) => from.Normalized().Dot(to.Normalized()) >= -RoundingSlack;

        // No cell of a part or a laid cable lies on the straight run from a to b, sampled at a quarter of a cell.
        private bool IsClear(Vector3 a, Vector3 b)
        {
            var steps = Math.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / (CellSize * ClearSample)));
            for (var i = 0; i <= steps; i++)
            {
                var cell = CellOf(a.Lerp(b, i / (float)steps));
                if (!Inside(cell) || Blocked[Index(cell)] || ByCables[Index(cell)])
                {
                    return false;
                }
            }

            return true;
        }

        // Whether the straight run from a to b passes through a cell a laid cable needs, sampled at half a cell.
        public bool RunMeetsCables(Vector3 a, Vector3 b)
        {
            var steps = Math.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / (CellSize * CellCentre)));
            for (var i = 0; i <= steps; i++)
            {
                var cell = CellOf(a.Lerp(b, i / (float)steps));
                if (Inside(cell) && ByCables[Index(cell)])
                {
                    return true;
                }
            }

            return false;
        }

        // The cells round a plug are free of parts: the plug itself stands there.
        public void ClearAround(Vector3I centre)
        {
            for (var dz = -PlugClearCells; dz <= PlugClearCells; dz++)
            {
                for (var dy = -PlugClearCells; dy <= PlugClearCells; dy++)
                {
                    for (var dx = -PlugClearCells; dx <= PlugClearCells; dx++)
                    {
                        var near = centre + new Vector3I(dx, dy, dz);
                        if (Inside(near))
                        {
                            Blocked[Index(near)] = false;
                        }
                    }
                }
            }
        }

        // The centres of the cells of the cheapest path from start to goal; null when there is none.
        public List<Vector3>? Find(Vector3I start, Vector3I goal, Vector3 startNormal, Vector3 goalNormal)
        {
            // a plug nothing can reach is given up on at once, without the search having to try every cell and every way of entering it
            if (!CanReach(start, goal))
            {
                return null;
            }

            var count = Size.X * Size.Y * Size.Z;
            var best = new float[count * Directions];
            Array.Fill(best, float.MaxValue);
            var came = new int[count * Directions];
            var queue = new PriorityQueue<int, float>();

            // the cheapest step is a bundled one, so the guess never overestimates
            float Guess(Vector3I c) => (Math.Abs(c.X - goal.X) + Math.Abs(c.Y - goal.Y) + Math.Abs(c.Z - goal.Z)) * BundleStepCost;

            var first = (Index(start) * Directions) + NoMove;
            best[first] = 0;
            came[first] = -1;
            queue.Enqueue(first, Guess(start));
            var end = -1;
            while (queue.TryDequeue(out var state, out _))
            {
                var at = CellAt(state / Directions);
                var dir = state % Directions;
                if (at == goal)
                {
                    end = state;
                    break;
                }

                for (var m = 0; m < Moves.Length; m++)
                {
                    var next = at + Moves[m];
                    if (!Inside(next) || Blocked[Index(next)] || ByCables[Index(next)])
                    {
                        continue;
                    }

                    // a lead never doubles back on its plug: it does not set off against the plug's direction, and does not arrive moving away from the plug it is going to
                    var heading = (Vector3)Moves[m];
                    if ((dir == NoMove && heading.Dot(startNormal) < 0) || (next == goal && heading.Dot(goalNormal) > 0))
                    {
                        continue;
                    }

                    var step = Moves[m].Y != 0 ? RiseCost : 1f;
                    if (Bundled[Index(next)])
                    {
                        step *= BundleStepCost;
                    }

                    if (dir != NoMove && dir != m)
                    {
                        step += BendCost;
                    }

                    var cost = best[state] + step;
                    var nextState = (Index(next) * Directions) + m;
                    if (cost < best[nextState])
                    {
                        best[nextState] = cost;
                        came[nextState] = state;
                        queue.Enqueue(nextState, cost + Guess(next));
                    }
                }
            }

            if (end < 0)
            {
                return null;
            }

            var cells = new List<Vector3>();
            for (var state = end; state >= 0; state = came[state])
            {
                cells.Add(_origin + (((Vector3)CellAt(state / Directions)) + (Vector3.One * CellCentre)) * CellSize);
            }

            cells.Reverse();
            return cells;
        }

        // Whether the goal can be reached from the start by free cells at all, whatever the turns cost: a flood of the free cells.
        private bool CanReach(Vector3I start, Vector3I goal)
        {
            var seen = new bool[Size.X * Size.Y * Size.Z];
            var pending = new Queue<Vector3I>();
            pending.Enqueue(start);
            seen[Index(start)] = true;
            while (pending.TryDequeue(out var at))
            {
                if (at == goal)
                {
                    return true;
                }

                foreach (var move in Moves)
                {
                    var next = at + move;
                    if (Inside(next) && !seen[Index(next)] && !Blocked[Index(next)] && !ByCables[Index(next)])
                    {
                        seen[Index(next)] = true;
                        pending.Enqueue(next);
                    }
                }
            }

            return false;
        }

        private Vector3I CellAt(int index) => new(index % Size.X, index / Size.X % Size.Y, index / (Size.X * Size.Y));
    }
}
