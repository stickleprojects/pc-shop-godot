using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PcShop.Controller;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC8: routing runs off the main thread, one request at a time, and is applied on the main thread (change 0038, R8; the plan's rules for the first worker thread).</summary>
public class CableLayerTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    [Fact]
    public void A_request_is_built_and_applied_on_the_calling_thread_and_routed_on_another()
    {
        var world = RouterWorld.Load("side-by-side");
        var caller = Environment.CurrentManagedThreadId;
        int? builtOn = null;
        int? appliedOn = null;
        IReadOnlyList<LaidJob>? got = null;
        using var layer = new CableLayer(new GridRouter());

        layer.Request(() => { builtOn = Environment.CurrentManagedThreadId; return world.Work("near plug", "far plug"); }, results => { appliedOn = Environment.CurrentManagedThreadId; got = results; });
        Assert.True(layer.WaitUntilIdle(Patience));

        Assert.Equal(caller, builtOn);
        Assert.Equal(caller, appliedOn);
        Assert.NotEqual(caller, layer.LastWorkerThread);
        Assert.NotNull(got);
        Assert.All(got!, job => Assert.True(job.Found));
    }

    [Fact]
    public void The_route_on_a_worker_is_the_route_on_the_main_thread()
    {
        var world = RouterWorld.Load("first-job");
        var names = world.Cables.Select(wire => wire.Name).ToArray();
        var direct = CableLaying.Lay(new GridRouter(), world.Work(names));
        IReadOnlyList<LaidJob>? onWorker = null;
        using var layer = new CableLayer(new GridRouter());

        layer.Request(() => world.Work(names), results => onWorker = results);
        Assert.True(layer.WaitUntilIdle(Patience));

        Assert.Equal(direct.Select(job => job.Path), onWorker!.Select(job => job.Path));
    }

    [Fact]
    public void Requests_run_one_at_a_time_in_the_order_asked_and_each_is_built_when_its_turn_comes()
    {
        var world = RouterWorld.Load("beside");
        var log = new List<string>();
        using var layer = new CableLayer(new GridRouter());

        layer.Request(() => { log.Add("build first"); return world.Work("first"); }, _ => log.Add("apply first"));
        layer.Request(() => { log.Add("build second"); return world.Work("second, a finger's width over"); }, _ => log.Add("apply second"));
        Assert.True(layer.IsBusy);
        Assert.True(layer.WaitUntilIdle(Patience));

        Assert.Equal(["build first", "apply first", "build second", "apply second"], log);
    }

    [Fact]
    public void A_cancel_drops_what_waits_and_the_answer_of_what_runs()
    {
        var world = RouterWorld.Load("stress");
        var names = world.Cables.Select(wire => wire.Name).ToArray();
        var applied = 0;
        using var layer = new CableLayer(new GridRouter());

        layer.Request(() => world.Work(names), _ => applied++);
        layer.Pump();
        layer.Request(() => world.Work(names), _ => applied++);
        layer.Cancel();

        Assert.True(layer.WaitUntilIdle(Patience));
        Assert.Equal(0, applied);
    }

    [Fact]
    public void A_cancel_with_nothing_running_leaves_the_layer_idle_and_it_still_works_after()
    {
        var world = RouterWorld.Load("open");
        var applied = 0;
        using var layer = new CableLayer(new GridRouter());

        layer.Cancel();
        Assert.False(layer.IsBusy);
        layer.Request(() => world.Work(world.Cables[0].Name), _ => applied++);
        Assert.True(layer.WaitUntilIdle(Patience));

        Assert.Equal(1, applied);
    }

    [Fact]
    public void A_router_that_throws_gives_every_cable_no_route_with_the_reason_and_the_layer_goes_on()
    {
        var world = RouterWorld.Load("open");
        IReadOnlyList<LaidJob>? got = null;
        using var layer = new CableLayer(new Failing());

        layer.Request(() => world.Work(world.Cables[0].Name), results => got = results);
        Assert.True(layer.WaitUntilIdle(Patience));

        Assert.False(got!.Single().Found);
        Assert.Contains("the router broke", got!.Single().Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Arguments_are_checked_and_an_idle_layer_with_a_short_timeout_is_idle()
    {
        using var layer = new CableLayer(new GridRouter());

        Assert.Throws<ArgumentNullException>(() => new CableLayer(null!));
        Assert.Throws<ArgumentNullException>(() => layer.Request(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => layer.Request(() => null!, null!));
        Assert.True(layer.WaitUntilIdle(TimeSpan.Zero) || !layer.IsBusy);
    }

    private sealed class Failing : ICableRouter
    {
        public RouteResult Route(CableRequest request) => throw new InvalidOperationException("the router broke");
    }
}
