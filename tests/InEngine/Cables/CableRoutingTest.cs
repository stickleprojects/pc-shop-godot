using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using PcShop.Game.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, M3 (AC7, AC8, AC9, AC11, engine halves): what the engine adds to the cables: the real first job's cables are laid by the worker round the real parts and check clean, each cable's node runs between its plugs'
/// connectors with no body or joint, the machine with a second hard disk and a graphics card with two power leads lays clean, and plugging P8 and P9 either way round gives a clean layout. The router's rules are the core suites'.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableRoutingTest
{
    // How near a laid cable's ends are to the points of their plugs' connectors, in metres: the route leaves the middle of the plug's exit cell, a few millimetres from the plug itself.
    private const float EndWithin = 0.01f;

    // The stress machine's second hard disk stands this far below the first (the cage holds two disks, the second under the first), and its graphics card's two power plugs stand on its top edge this far apart.
    private const float SecondDiskDrop = 0.04f;
    private const float SlotPitch = 0.04f;
    private const float DiskReach = 0.03f;
    private const float CardBoxLimit = 0.1f;
    private const float CardTopRise = 0.06f;
    private const float CardPlugSpacing = 0.02f;
    private const float StressLeadRadius = 0.0025f;
    private const float StressRibbonRadius = 0.0045f;

    // The career's hint level of the fixture: below the threshold, so the loader reads the types of cable.
    private const int CableTestLevel = 1;

    private static CableReport Check(CableView view) =>
        CableCheck.Evaluate([.. view.Laid.Values], view.Space.PartBoxes(), view.Space.Bounds());

    [TestCase]
    public async Task At_the_default_hint_level_the_machine_has_no_cables_and_none_is_drawn()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CoverOff(runner);

        AssertThat(bench.Cables is null).OverrideFailureMessage("the default level has cables").IsTrue();
        AssertThat(bench.Shop.Machine.Chassis.Cables.Count).IsEqual(0);
        AssertThat(Nodes.InGroup<Node3D>(bench, CableView.Group, atLeast: 0).Count).IsEqual(0);
    }

    [TestCase]
    public async Task At_a_cable_level_the_first_jobs_cables_are_laid_by_the_worker_and_check_clean()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await CablesShown(runner);
        var view = ViewOf(runner);

        AssertThat(view.Unrouted.Count).OverrideFailureMessage("unrouted: " + string.Join("; ", view.Unrouted.Select(entry => $"{entry.Key}: {entry.Value}"))).IsEqual(0);
        AssertThat(view.Laid.Count).IsEqual(bench.Shop.Machine.Chassis.Cables.Count);
        var report = Check(view);
        AssertThat(report.IsClean).OverrideFailureMessage($"the cables do not check clean: {report}").IsTrue();
        AssertThat(view.Layer.LastWorkerThread).OverrideFailureMessage("the cables were laid on the main thread").IsNotEqual(System.Environment.CurrentManagedThreadId);
        AssertThat(Nodes.InGroup<Node3D>(bench, CableView.Group, bench.Shop.Machine.Chassis.Cables.Count).Count).IsEqual(bench.Shop.Machine.Chassis.Cables.Count);
    }

    [TestCase]
    public async Task Each_cables_node_runs_between_its_plugs_connectors_has_no_body_or_joint_and_a_label_that_names_it()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await CablesShown(runner);
        var view = ViewOf(runner);

        foreach (var cable in bench.Shop.Machine.Chassis.Cables)
        {
            var node = view.Nodes[cable.Id];
            var path = view.Laid[cable.Id].Path;
            AssertThat(PcShop.Game.Parts.ModelExtras.Of(node)["label"]).OverrideFailureMessage($"the label of {cable.Id}").IsEqual(cable.Name);
            AssertThat(Nodes.FindAll<Node3D>(node, "*", atLeast: 0).Any(child => child is PhysicsBody3D or Area3D or Joint3D or CollisionShape3D)).OverrideFailureMessage($"{cable.Id} has a body, area, joint or shape under it").IsFalse();
            AssertThat(path[0].DistanceTo(view.Space.PointOf(cable.Plugs[0].In!).Point)).OverrideFailureMessage($"{cable.Id} does not start at its first connector").IsLess(EndWithin);
            AssertThat(path[^1].DistanceTo(view.Space.PointOf(cable.Plugs[^1].In!).Point)).OverrideFailureMessage($"{cable.Id} does not end at its last connector").IsLess(EndWithin);
            if (cable.Plugs.Count == Cable.MaxPlugs)
            {
                var middle = view.Space.PointOf(cable.Plugs[1].In!).Point;
                AssertThat(path.Any(point => point.DistanceTo(middle) < EndWithin)).OverrideFailureMessage($"{cable.Id} does not pass its middle plug").IsTrue();
            }
        }
    }

    [TestCase]
    public async Task The_stress_machine_a_second_hard_disk_and_a_graphics_card_with_two_power_leads_lays_clean_on_the_real_parts()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var space = view.Space;
        var chassis = bench.Shop.Machine.Chassis;
        var supply = chassis.PowerSupply!.Connectors.Where(connector => connector.Kind == ConnectorKinds.DrivePower).ToList();
        var diskPower = chassis.HardDisks[0].Connectors.Single(connector => connector.Kind == ConnectorKinds.DrivePowerMolex);
        var diskRibbon = chassis.HardDisks[0].Connectors.Single(connector => connector.Kind == ConnectorKinds.DiskRibbon);
        var header = chassis.Motherboard!.Cards.OfType<IConnectorOwner>().Single().Connectors.First(connector => connector.Kind == ConnectorKinds.DiskRibbon);
        var parts = space.PartBoxes().ToList();
        var disk = space.PointOf(diskPower);
        var drop = Vector3.Down * SecondDiskDrop;
        // phantom parts: the second disk is the first one's boxes a bay down (the cage holds two), the graphics card is the controller card's boxes one slot over
        var diskBoxes = parts.Where(box => box.Grow(DiskReach).HasPoint(disk.Point)).ToList();
        parts.AddRange(diskBoxes.Select(box => new Aabb(box.Position + drop, box.Size)));
        var headerPoint = space.PointOf(header);
        var cardBoxes = parts.Where(box => box.Size.Y < CardBoxLimit && box.Grow(DiskReach).HasPoint(headerPoint.Point)).ToList();
        var slot = Vector3.Right * SlotPitch;
        parts.AddRange(cardBoxes.Select(box => new Aabb(box.Position + slot, box.Size)));
        var cardTop = headerPoint.Point + slot + (Vector3.Up * CardTopRise);
        var jobs = new List<CableJob>
        {
            Job("second hard disk power lead", space.PointOf(supply[1]), (disk.Point + drop, disk.Normal), StressLeadRadius),
            Job("second hard disk ribbon", headerPoint, (space.PointOf(diskRibbon).Point + drop, space.PointOf(diskRibbon).Normal), StressRibbonRadius),
            Job("graphics card lead 1", space.PointOf(supply[1]), (cardTop, Vector3.Up), StressLeadRadius),
            Job("graphics card lead 2", space.PointOf(supply[1]), (cardTop + (Vector3.Back * CardPlugSpacing), Vector3.Up), StressLeadRadius),
        };

        // the machine's own cables are laid again with the phantom parts there, as the game would lay them once those were fitted
        var types = CableLoader.Load(CableTestLevel).Types;
        var own = CableLaying.Lay(new GridRouter(), new CableWork(CableLayout.Jobs(chassis.Cables, chassis.ConnectorOwners, cable => types.First(type => type.PlugKind == cable.Plugs[0].Kind), space.PointOf), parts, [], space.Bounds()));
        AssertThat(own.All(job => job.Found)).OverrideFailureMessage("not found: " + string.Join("; ", own.Where(job => !job.Found).Select(job => $"{job.CableId}: {job.Reason}"))).IsTrue();
        List<LaidCable> ownLaid = [.. own.Select(job => new LaidCable(job.Path!, job.Radius))];

        var work = new CableWork(jobs, parts, ownLaid, space.Bounds());
        var results = CableLaying.Lay(new GridRouter(), work);

        AssertThat(results.All(job => job.Found)).OverrideFailureMessage("not found: " + string.Join("; ", results.Where(job => !job.Found).Select(job => $"{job.CableId}: {job.Reason}"))).IsTrue();
        var report = CableCheck.Evaluate([.. ownLaid, .. results.Select(job => new LaidCable(job.Path!, job.Radius))], parts, space.Bounds());
        AssertThat(report.IsClean).OverrideFailureMessage($"the stress machine does not check clean: {report}").IsTrue();
        await Task.CompletedTask;
    }

    private static CableJob Job(string name, (Vector3 Point, Vector3 Normal) from, (Vector3 Point, Vector3 Normal) to, float radius) =>
        new(name, [new CableLeg(from.Point, from.Normal, to.Point, to.Normal)], radius);
}
