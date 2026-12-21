using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0038, M3 (Kieron's playthrough, 21 Dec 2026): the first job's cables on the real parts' places. Each cable runs between the parts it belongs to, and with any one plug pulled out and
/// left hanging, every cable is still laid round the parts and checks clean. The places are the shipped models' (<c>first_job_layout.json</c>, written by
/// <c>tools/cable_layout/src/first_job_layout.py</c> from the <c>.glb</c> files): the boxes of every mesh of every fitted part, each connector's point and the way its plug points, and the inside of the case.
/// </summary>
public class FirstJobLayoutTests
{
    private const string FileName = "first_job_layout.json";

    private sealed record Layout(Aabb Bounds, IReadOnlyList<Aabb> Parts, Dictionary<Connector, (Vector3 Point, Vector3 Normal)> Points, Dictionary<Connector, string> PartOf);

    private static Vector3 VectorOf(JsonElement element)
    {
        var axes = element.EnumerateArray().Select(axis => axis.GetSingle()).ToArray();
        return new Vector3(axes[0], axes[1], axes[^1]);
    }

    private static Aabb BoxOf(JsonElement element) => new(VectorOf(element.GetProperty("position")), VectorOf(element.GetProperty("size")));

    // The layout file, with each of the machine's connectors matched to its part as the game matches them (ConnectorBinding, as CableSpace does).
    private static Layout Load(Shop shop)
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "Cables", FileName)));
        var root = file.RootElement;
        var fitted = new List<FittedPart>();
        void Walk(FittedPart part)
        {
            foreach (var child in part.Parts)
            {
                fitted.Add(child);
                Walk(child);
            }
        }

        Walk(shop.Data.Parts.Build);
        var owners = shop.Machine.Chassis.ConnectorOwners;
        var claimed = ConnectorBinding.Claim(owners, [.. fitted.Select(part => part.Part.Connectors)]);
        var points = new Dictionary<Connector, (Vector3, Vector3)>();
        var partOf = new Dictionary<Connector, string>();
        for (var index = 0; index < fitted.Count; index++)
        {
            if (claimed[index] < 0)
            {
                continue;
            }

            foreach (var (spec, connector) in fitted[index].Part.Connectors.Zip(owners[claimed[index]].Connectors))
            {
                var place = root.GetProperty("connectors").GetProperty(fitted[index].Part.Id + "/" + spec.Id);
                points[connector] = (VectorOf(place.GetProperty("point")), VectorOf(place.GetProperty("normal")));
                partOf[connector] = fitted[index].Part.Id;
            }
        }

        return new Layout(BoxOf(root.GetProperty("bounds")), [.. root.GetProperty("parts").EnumerateArray().Select(BoxOf)], points, partOf);
    }

    private static float RadiusOf(Cable cable) => CableTestData.Types.First(type => type.PlugKind == cable.Plugs[0].Kind).ClearanceRadius;

    // Every cable of the machine laid as its plugs are now, all together, as the view does when a cable finds no room among those laid: none left unlaid, and the check clean.
    private static CableRoom RoomOf(Layout layout) => CableRoom.For(layout.Parts, layout.Bounds, CableTestData.Types, [.. layout.Points.Values]);

    private static void AssertAllLaidClean(Shop shop, Layout layout, string state, Dictionary<Plug, Vector3>? dropped = null)
    {
        var room = RoomOf(layout);
        var cables = shop.Machine.Chassis.Cables;
        Vector3? DroppedAt(Plug plug) => dropped is not null && dropped.TryGetValue(plug, out var at) ? at : null;
        var jobs = cables.Select(cable => CablePlace.JobFor(cable, RadiusOf(cable), connector => layout.Points[connector], room, DroppedAt)!).ToList();
        var laid = CableLaying.Lay(new GridRouter(), new CableWork(jobs, layout.Parts, [], layout.Bounds));

        var unlaid = laid.Where(job => !job.Found).Select(job => $"{job.CableId}: {job.Reason}").ToList();
        Assert.True(unlaid.Count == 0, $"{state}: not laid: {string.Join("; ", unlaid)}");
        var report = CableCheck.Evaluate([.. laid.Select(job => new LaidCable(job.Path!, job.Radius))], layout.Parts, layout.Bounds);
        Assert.True(report.IsClean, $"{state}: {report}");
    }

    [Theory]
    [InlineData("p8", "base/power-supply/abc1", "base/motherboard/mb386")]
    [InlineData("p9", "base/power-supply/abc1", "base/motherboard/mb386")]
    [InlineData("drive-power", "base/power-supply/abc1", "base/hard-disk/hd40", "base/floppy-drive/fd35")]
    [InlineData("floppy-ribbon", "base/drive-controller/dc16", "base/floppy-drive/fd35")]
    [InlineData("disk-ribbon", "base/drive-controller/dc16", "base/hard-disk/hd40")]
    public void Each_cable_runs_from_its_source_part_to_the_parts_it_serves(string cable, params string[] parts)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);

        Assert.Equal(parts, shop.Machine.CableOf(cable).Plugs.Select(plug => layout.PartOf[plug.In!]));
    }

    [Fact]
    public void With_every_cable_plugged_in_every_cable_is_laid_clean()
    {
        var shop = CableTestData.Wired();

        AssertAllLaidClean(shop, Load(shop), "all plugged in");
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void Any_one_plug_of_the_cable_pulled_out_hangs_clear_of_the_parts_and_every_cable_is_laid_clean_before_and_after_it_goes_back(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var machine = shop.Machine;
        machine.OpenChassis();
        foreach (var plug in machine.CableOf(id).Plugs)
        {
            var home = plug.In!;
            Assert.Null(machine.TryUnplug(plug));
            AssertAllLaidClean(shop, layout, $"{id} plug {plug.Index} pulled out");

            Assert.Null(machine.TryPlug(plug, DropTarget.Connector, home));
            AssertAllLaidClean(shop, layout, $"{id} plug {plug.Index} plugged back");
        }
    }

    // Chosen, not derived: a drop in the open above the middle of the board, and one in the middle of the power supply's box.
    private static readonly Vector3 OpenAboveTheBoard = new(0f, 0.16f, 0f);
    private static readonly Vector3 InsideTheSupply = new(0.165f, 0.106f, -0.132f);

    [Theory]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    [InlineData("drive-power")]
    [InlineData("p8")]
    public void A_plug_pulled_out_and_put_down_in_the_open_has_its_cable_laid_from_the_plugged_end_to_it(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        shop.Machine.OpenChassis();
        var plug = shop.Machine.CableOf(id).Plugs[0];
        var home = layout.Points[plug.In!].Point;
        Assert.Null(shop.Machine.TryUnplug(plug));

        var down = RoomOf(layout).NearestClear(OpenAboveTheBoard, home);

        Assert.Equal(OpenAboveTheBoard, down);
        AssertAllLaidClean(shop, layout, $"{id} put down in the open", new Dictionary<Plug, Vector3> { [plug] = down!.Value });
    }

    [Fact]
    public void A_plug_put_down_inside_a_part_is_moved_to_the_nearest_spot_with_room()
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        shop.Machine.OpenChassis();
        var plug = shop.Machine.CableOf("floppy-ribbon").Plugs[0];
        var home = layout.Points[plug.In!].Point;
        Assert.Null(shop.Machine.TryUnplug(plug));
        var room = RoomOf(layout);

        var down = room.NearestClear(InsideTheSupply, home);

        Assert.NotNull(down);
        Assert.True(room.IsClear(down!.Value, home));
        AssertAllLaidClean(shop, layout, "put down inside the supply", new Dictionary<Plug, Vector3> { [plug] = down.Value });
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void A_cable_with_every_plug_pulled_out_rests_beside_its_connectors_and_every_cable_is_laid_clean(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        shop.Machine.OpenChassis();
        foreach (var plug in shop.Machine.CableOf(id).Plugs)
        {
            Assert.Null(shop.Machine.TryUnplug(plug));
        }

        AssertAllLaidClean(shop, layout, $"{id} with every plug out");
    }
}
