using System.Linq;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// AC8 (core): laying the cables of a job one after another, in an order that works (change 0038, R8). Two plugs side by side close each other's exit when the wrong one is laid first;
/// the laying finds the order, so plugging P8 then P9 or P9 then P8 gives the same clean layout.
/// </summary>
public class CableLayingTests
{
    private const string Far = "far plug";
    private const string Near = "near plug";

    // A run meets its plug within a millimetre, and begins and ends within a centimetre of its plugs (the route leaves the middle of the plug's exit cell).
    private const float AtPlug = 0.001f;
    private const float NearPlug = 0.01f;

    private static readonly GridRouter Router = new();

    private static bool Clean(RouterWorld world, CableWork work, System.Collections.Generic.IReadOnlyList<LaidJob> results) =>
        results.All(job => job.Found) && CableCheck.Evaluate([.. results.Select(job => new LaidCable(job.Path!, job.Radius))], world.Parts, world.Bounds).IsClean;

    [Fact]
    public void The_wrong_cable_first_closes_the_other_ones_exit_when_laid_one_by_one()
    {
        var world = RouterWorld.Load("side-by-side");

        var first = Router.Route(world.Request(world.Cables.Single(wire => wire.Name == Far), []));
        var second = Router.Route(world.Request(world.Cables.Single(wire => wire.Name == Near), [new LaidCable(first.Path!, world.Cables.Single(wire => wire.Name == Far).Radius)]));

        Assert.False(second.Found);
    }

    [Theory]
    [InlineData(Far, Near)]
    [InlineData(Near, Far)]
    public void Two_plugs_side_by_side_are_laid_clean_whichever_is_asked_for_first(string first, string second)
    {
        var world = RouterWorld.Load("side-by-side");
        var work = world.Work(first, second);

        var results = CableLaying.Lay(Router, work);

        Assert.True(Clean(world, work, results), string.Join("; ", results.Select(job => $"{job.CableId}: {job.Reason}")));
        Assert.Equal([first, second], results.Select(job => job.CableId));
    }

    [Fact]
    public void A_cable_that_has_no_route_is_reported_with_its_reason_and_the_others_are_still_laid()
    {
        var world = RouterWorld.Load("boxed-in-and-free");
        var work = world.Work(world.Cables[0].Name, world.Cables[1].Name);

        var results = CableLaying.Lay(Router, work);

        Assert.False(results[0].Found);
        Assert.False(string.IsNullOrEmpty(results[0].Reason));
        Assert.True(results[1].Found);
    }

    [Fact]
    public void A_cable_with_three_plugs_is_laid_in_two_runs_that_meet_at_the_middle_plug()
    {
        var world = RouterWorld.Load("first-job");
        var hole = world.Cables.Single(wire => wire.Name == "drive lead, to the hard disk");
        var onward = world.Cables.Single(wire => wire.Name == "drive lead, on to the floppy drive");
        var job = new CableJob("drive-power", [new CableLeg(hole.From, hole.FromNormal, hole.To, hole.ToNormal), new CableLeg(onward.From, onward.FromNormal, onward.To, onward.ToNormal)], hole.Radius);

        var result = CableLaying.Lay(Router, new CableWork([job], world.Parts, [], world.Bounds)).Single();

        Assert.True(result.Found, result.Reason);
        Assert.Equal(1, result.Path!.Count(point => point.DistanceTo(hole.To) < AtPlug));
        Assert.True(result.Path![0].DistanceTo(hole.From) < NearPlug);
        Assert.True(result.Path![^1].DistanceTo(onward.To) < NearPlug);
    }

    [Fact]
    public void The_cables_already_laid_are_not_moved_by_laying_more()
    {
        var world = RouterWorld.Load("beside");
        var alone = CableLaying.Lay(Router, world.Work("first")).Single();
        var withLaid = new CableWork(world.Work("second, a finger's width over").Jobs, world.Parts, [new LaidCable(alone.Path!, alone.Radius)], world.Bounds);

        var results = CableLaying.Lay(Router, withLaid);

        Assert.True(results.Single().Found);
        Assert.Equal(alone.Path, CableLaying.Lay(Router, world.Work("first")).Single().Path);
    }

    [Fact]
    public void A_work_with_no_jobs_gives_no_results()
    {
        var world = RouterWorld.Load("open");

        Assert.Empty(CableLaying.Lay(Router, world.Work()));
    }
}
