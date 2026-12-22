using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The grid router (change 0038, AC7 and AC8 in core): round a wall, beside a laid cable, a boxed-in plug, no turn over the limit, the same route on a worker thread.</summary>
public class GridRouterTests
{
    private static readonly GridRouter Router = new();

    // The straight run of the open scenario is 35 cm between the plugs; the plugs' exits and a little give make up the rest.
    private const float OpenRunLength = 0.35f;
    private const float OpenRunGive = 0.05f;

    // A wall in the middle of the case, with the cable round its end: the way round is longer than the way across by far.
    private const float RoundTheWallLength = 0.45f;

    // How many routings run at once on worker threads.
    private const int Workers = 8;

    // The run's ends are on their plugs to within a millimetre.
    private const float EndTolerance = 0.001f;

    // Chosen, not derived: a diagonal across the open case, a slim lead, what rounding its corners may take off or add to its length, and how far a corner's rounding reaches back along a run.
    private static readonly Vector3 Aslant = new(0.2f, 0.06f, 0.2f);
    private const float Half = 0.5f;
    private const float SlimRadius = 0.002f;
    private const float StraightGive = 0.008f;
    private const float CornerRounding = 0.006f;
    private const float WallAt = 0.031f;

    private static List<Vector3> Lay(RouterWorld world, string cable, IReadOnlyList<LaidCable>? laid = null)
    {
        var wire = world.Cables.Single(w => w.Name == cable);
        var result = Router.Route(world.Request(wire, laid ?? []));
        Assert.True(result.Found, result.Reason);
        return result.Path!.ToList();
    }

    [Fact]
    public void Open_space_gives_a_route_from_end_to_end_the_length_of_the_run()
    {
        var world = RouterWorld.Load("open");
        var wire = world.Cables.Single();
        var path = Lay(world, wire.Name);
        Assert.True(path[0].DistanceTo(wire.From) < EndTolerance);
        Assert.True(path[^1].DistanceTo(wire.To) < EndTolerance);
        Assert.InRange(CableCheck.Length(path), OpenRunLength, OpenRunLength + OpenRunGive);
    }

    // Kieron, 22 Dec 2026: "straighten the steps for now, curves later". Two plugs at a diagonal across open space: the route leaves each along its plug and runs straight between, not in steps.
    [Fact]
    public void Across_open_space_the_route_is_one_direct_run_between_the_plugs_exits_and_not_stair_steps()
    {
        var world = RouterWorld.Load("open");
        var from = world.Bounds.GetCenter() - (Aslant * Half);
        var to = world.Bounds.GetCenter() + (Aslant * Half);
        var request = new CableRequest(from, Vector3.Right, to, Vector3.Left, SlimRadius, [], [], world.Bounds);

        var path = Router.Route(request).Path!;

        var direct = from.DistanceTo(from + (Vector3.Right * GridRouter.PlugExitLength)) + (from + (Vector3.Right * GridRouter.PlugExitLength)).DistanceTo(to + (Vector3.Left * GridRouter.PlugExitLength)) + GridRouter.PlugExitLength;
        Assert.InRange(CableCheck.Length(path), direct - StraightGive, direct + StraightGive);
    }

    [Theory]
    [InlineData(GridRouter.PlugExitLength)]
    [InlineData(GridRouter.RibbonExitLength)]
    public void A_route_leaves_and_arrives_straight_along_each_plug_for_its_exit_length(float exit)
    {
        var world = RouterWorld.Load("open");
        var from = world.Bounds.GetCenter() - (Aslant * Half);
        var to = world.Bounds.GetCenter() + (Aslant * Half);

        var path = Router.Route(new CableRequest(from, Vector3.Back, to, Vector3.Up, SlimRadius, [], [], world.Bounds, exit)).Path!.ToList();

        AssertStraightOut(path, from, Vector3.Back, exit);
        AssertStraightOut([.. Enumerable.Reverse(path)], to, Vector3.Up, exit);
    }

    [Fact]
    public void A_part_close_in_front_of_a_plug_cuts_a_long_exit_short_of_it()
    {
        var world = RouterWorld.Load("open");
        var from = world.Bounds.GetCenter() - (Aslant * Half);
        var to = world.Bounds.GetCenter() + (Aslant * Half);
        // a wall a finger's width in front of the first plug, farther than a lead's exit and nearer than a ribbon's
        var wall = new Aabb(from + new Vector3(WallAt, -Aslant.Y, -Aslant.Z), new Vector3(SlimRadius, Aslant.Y + Aslant.Y, Aslant.Z + Aslant.Z));

        var path = Router.Route(new CableRequest(from, Vector3.Right, to, Vector3.Up, SlimRadius, [wall], [], world.Bounds, GridRouter.RibbonExitLength)).Path!;

        Assert.All(path, point => Assert.False(wall.HasPoint(point), $"{point} is in the wall"));
    }

    // Every sample within the exit length of the end, less the rounding of the first corner, lies on the line out of the plug.
    private static void AssertStraightOut(IReadOnlyList<Vector3> path, Vector3 plug, Vector3 normal, float exit)
    {
        var straight = path.TakeWhile(point => point.DistanceTo(plug) <= exit - CornerRounding).ToList();
        Assert.True(straight.Count > 1, "no samples along the exit");
        Assert.All(straight, point => Assert.True(point.DistanceTo(plug + (normal * point.DistanceTo(plug))) < EndTolerance, $"{point} is off the line out of the plug"));
    }

    [Fact]
    public void A_wall_between_the_ends_is_gone_round_and_never_through()
    {
        var world = RouterWorld.Load("wall");
        var path = Lay(world, world.Cables.Single().Name);
        Assert.True(CableCheck.Evaluate([new LaidCable(path, world.Cables.Single().Radius)], world.Parts, world.Bounds).IsClean);
        Assert.True(CableCheck.Length(path) > RoundTheWallLength, "it has to go round the end of the wall");
    }

    [Fact]
    public void A_plug_boxed_in_has_no_route_and_says_why()
    {
        var world = RouterWorld.Load("boxed-in");
        var result = Router.Route(world.Alone(world.Cables.Single().Name));
        Assert.False(result.Found);
        Assert.Null(result.Path);
        Assert.Contains("ran out", result.Reason);
    }

    [Fact]
    public void A_second_cable_goes_beside_the_first_and_not_through_it()
    {
        var world = RouterWorld.Load("beside");
        var laid = world.LayAll(Router);
        var report = CableCheck.Evaluate(laid, world.Parts, world.Bounds);
        Assert.Equal(0, report.CableOverlaps);
        Assert.True(report.MinCableGap >= 0, report.ToString());
        Assert.True(report.Lengths[^1] < report.Lengths[0] + OpenRunGive, "it lies close beside the first and does not wander off");
    }

    [Fact]
    public void Cables_that_leave_by_one_hole_run_together_there_and_then_part()
    {
        var world = RouterWorld.Load("one-hole");
        var report = CableCheck.Evaluate(world.LayAll(Router), world.Parts, world.Bounds);
        Assert.Equal(0, report.CableOverlaps);
        Assert.Equal(0, report.OutOfBounds);
    }

    [Fact]
    public void A_plug_inside_a_laid_cables_clearance_is_refused_and_says_so()
    {
        var world = RouterWorld.Load("end-on-a-cable");
        var first = Lay(world, world.Cables[0].Name);
        var result = Router.Route(world.Request(world.Cables[^1], [new LaidCable(first, world.Cables[0].Radius)]));
        Assert.False(result.Found);
        Assert.Contains("laid cable", result.Reason);
    }

    [Fact]
    public void Laying_a_cable_leaves_the_laid_ones_as_they_were()
    {
        var world = RouterWorld.Load("stress");
        var laid = new List<LaidCable>();
        foreach (var wire in world.Cables.SkipLast(1))
        {
            laid.Add(new LaidCable(Router.Route(world.Request(wire, laid)).Path!, wire.Radius));
        }

        var before = laid.Select(cable => cable.Path.ToList()).ToList();
        var extra = Router.Route(world.Request(world.Cables[^1], laid));
        Assert.True(extra.Found, extra.Reason);
        for (var i = 0; i < before.Count; i++)
        {
            Assert.Equal(before[i], laid[i].Path);
        }
    }

    [Theory]
    [InlineData("wall")]
    [InlineData("across-the-case")]
    [InlineData("first-job")]
    [InlineData("stress")]
    public void No_turn_between_samples_is_over_the_limit(string scenario)
    {
        var world = RouterWorld.Load(scenario);
        foreach (var (cable, wire) in world.LayAll(Router).Zip(world.Cables))
        {
            var turn = CableCheck.SharpestTurnDegrees(cable.Path);
            Assert.True(turn <= CableCheck.TurnLimitDegrees, $"'{wire.Name}' turns {turn} degrees between samples, over the limit of {CableCheck.TurnLimitDegrees}");
        }
    }

    [Fact]
    public void The_same_request_gives_the_same_route()
    {
        var world = RouterWorld.Load("first-job");
        var request = world.Alone(world.Cables[0].Name);
        Assert.Equal(Router.Route(request).Path, Router.Route(request).Path);
    }

    [Fact]
    public async Task The_same_request_gives_the_same_route_on_worker_threads_as_on_the_main_thread()
    {
        var world = RouterWorld.Load("stress");
        var requests = world.Cables.Select(wire => world.Request(wire, [])).ToList();
        var mainThread = requests.Select(request => Router.Route(request)).ToList();

        // all of them at once, several times over each, on the thread pool
        var workers = await Task.WhenAll(Enumerable.Range(0, Workers).SelectMany(_ => requests).Select(request => Task.Run(() => Router.Route(request))));
        for (var i = 0; i < workers.Length; i++)
        {
            var expected = mainThread[i % mainThread.Count];
            Assert.Equal(expected.Found, workers[i].Found);
            Assert.Equal(expected.Reason, workers[i].Reason);
            Assert.Equal(expected.Path, workers[i].Path);
        }
    }

    [Fact]
    public async Task Two_failures_on_two_threads_keep_their_own_reasons()
    {
        var world = RouterWorld.Load("boxed-in");
        var boxedIn = world.Alone(world.Cables.Single().Name);
        var outside = boxedIn with { From = new Vector3(world.Bounds.End.X + 1, 0, 0), To = new Vector3(world.Bounds.End.X + 1, 1, 0) };
        var expected = new[] { Router.Route(boxedIn).Reason, Router.Route(outside).Reason };
        Assert.NotEqual(expected[0], expected[^1]);
        var results = await Task.WhenAll(Enumerable.Range(0, Workers).Select(i => Task.Run(() => Router.Route(i % expected.Length == 0 ? boxedIn : outside))));
        for (var i = 0; i < results.Length; i++)
        {
            Assert.False(results[i].Found);
            Assert.Equal(expected[i % expected.Length], results[i].Reason);
        }
    }

    [Fact]
    public void Ends_outside_the_case_have_no_route_and_say_so()
    {
        var world = RouterWorld.Load("open");
        var wire = world.Cables.Single();
        var far = world.Request(wire, []) with { From = world.Bounds.End + Vector3.One, To = world.Bounds.End + Vector3.One + Vector3.Up };
        var result = Router.Route(far);
        Assert.False(result.Found);
        Assert.False(string.IsNullOrEmpty(result.Reason));
    }
}
