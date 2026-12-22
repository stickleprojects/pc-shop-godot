using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>
/// Lays the cables of a <see cref="CableWork"/> one after another with a router (change 0038, R8), each round the parts and the cables laid before it, which never move. The order matters
/// when two plugs stand side by side (closer than about 15 mm): the first cable's run can pass over the second's exit and close it. So a cable that finds no route is laid first, and the
/// whole is laid again, until every cable has its route or no new order is left to try; the best layout found is the answer. Holds no state, so it runs the same on a worker thread as on the main one.
/// </summary>
public static class CableLaying
{
    /// <summary>The most arrangements tried before the best layout found is given: each costs a laying of every cable.</summary>
    public const int MostArrangements = 12;

    /// <summary>The results for the jobs of <paramref name="work"/>, in the order of its jobs.</summary>
    public static IReadOnlyList<LaidJob> Lay(ICableRouter router, CableWork work)
    {
        ArgumentNullException.ThrowIfNull(router);
        ArgumentNullException.ThrowIfNull(work);
        var first = Enumerable.Range(0, work.Jobs.Count).ToList();
        var waiting = new Queue<List<int>>();
        var seen = new HashSet<string> { string.Join(',', first) };
        waiting.Enqueue(first);
        List<LaidJob>? best = null;
        for (var tried = 0; tried < MostArrangements && waiting.Count > 0; tried++)
        {
            var arrangement = waiting.Dequeue();
            var results = Attempt(router, work, arrangement);
            if (best is null || results.Count(job => job.Found) > best.Count(job => job.Found))
            {
                best = results;
            }

            if (results.All(job => job.Found))
            {
                break;
            }

            // each cable that found no room is tried first, ahead of the others in the order just tried
            foreach (var failed in Enumerable.Range(0, results.Count).Where(index => !results[index].Found))
            {
                var next = arrangement.Where(index => index != failed).Prepend(failed).ToList();
                if (seen.Add(string.Join(',', next)))
                {
                    waiting.Enqueue(next);
                }
            }
        }

        return best ?? [];
    }

    private static List<LaidJob> Attempt(ICableRouter router, CableWork work, IReadOnlyList<int> arrangement)
    {
        var laid = work.Laid.ToList();
        var results = new LaidJob[work.Jobs.Count];
        foreach (var index in arrangement)
        {
            var job = work.Jobs[index];
            // the runs out of the plugs of the cables still to lay are kept clear, as if laid: a lead laid across one would close that plug's way out, whatever order is tried
            var waiting = arrangement.Where(other => other != index && results[other] is null).SelectMany(other => ExitRuns(work.Jobs[other]));
            var result = LayJob(router, work, job, [.. laid, .. waiting]);
            results[index] = result;
            if (result.Path is { } path)
            {
                laid.Add(new LaidCable(path, job.Radius));
            }
        }

        return [.. results];
    }

    private static LaidJob LayJob(ICableRouter router, CableWork work, CableJob job, List<LaidCable> laid)
    {
        var path = new List<Vector3>();
        foreach (var leg in job.Legs)
        {
            // the run before this one is laid too, so that this one starts at a plug partway along it and goes round it
            var among = path.Count > 0 ? [.. laid, new LaidCable(path, job.Radius)] : laid;
            var routed = router.Route(new CableRequest(leg.From, leg.FromNormal, leg.To, leg.ToNormal, job.Radius, work.Parts, among, work.Bounds));
            if (routed.Path is not { } run)
            {
                return new LaidJob(job.CableId, null, routed.Reason, job.Radius);
            }

            path.AddRange(path.Count > 0 && run.Count > 0 && path[^1].DistanceTo(run[0]) < JoinTolerance ? run.Skip(1) : run);
        }

        return new LaidJob(job.CableId, path, string.Empty, job.Radius);
    }

    // The straight run out of each plug of the job, sampled finely enough that a laid lead's clearance round each sample covers the run between them.
    private static IEnumerable<LaidCable> ExitRuns(CableJob job)
    {
        var ends = job.Legs.SelectMany(leg => new[] { (leg.From, leg.FromNormal), (leg.To, leg.ToNormal) }).DistinctBy(end => end.Item1);
        var steps = (int)MathF.Ceiling(GridRouter.PlugExitLength / GridRouter.CellSize);
        return ends.Select(end => new LaidCable([.. Enumerable.Range(0, steps + 1).Select(step => end.Item1 + (end.Item2 * GridRouter.PlugExitLength * step / steps))], job.Radius));
    }

    // Two runs meet at their plug: the second's first sample is the first's last, and is kept once.
    private const float JoinTolerance = 0.001f;
}
