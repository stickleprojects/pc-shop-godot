using System.Collections.Generic;
using System.Globalization;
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

    // Chosen, not derived: how far along a drawn piece the samples are taken to look for it inside a part, in metres; and how far inside a part's skin a sample must be to count (as the check's own skin).
    private const float PieceStep = 0.002f;
    private const float PartSkinDepth = 0.001f;

    // Chosen, not derived: near a plug the lead enters its part, so a piece sample that close to an end of the cable is no hit (the check's own reach).
    private const float PlugReach = 0.03f;

    // How many of the hits the failure message names.
    private const int FirstFew = 3;

    // Kieron's playtest, 21 Dec 2026: "the floppy power lead goes through the hard disk and through the case". The lead as DRAWN (the pieces the game makes boxes of), not only as laid, stays out of the parts.
    [Theory]
    [InlineData("drive-power")]
    [InlineData("p8")]
    [InlineData("p9")]
    public void A_lead_as_drawn_never_goes_through_a_part(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var room = RoomOf(layout);
        var jobs = shop.Machine.Chassis.Cables.Select(cable => CablePlace.JobFor(cable, RadiusOf(cable), connector => layout.Points[connector], room)!).ToList();
        var laid = CableLaying.Lay(new GridRouter(), new CableWork(jobs, layout.Parts, [], layout.Bounds)).Single(job => job.CableId == id).Path!;

        var inside = new List<string>();
        foreach (var piece in CablePieces.Lead(laid))
        {
            var length = piece.From.DistanceTo(piece.To);
            for (var along = 0f; along <= length; along += PieceStep)
            {
                var point = piece.From.Lerp(piece.To, along / length);
                if (point.DistanceTo(laid[0]) > PlugReach && point.DistanceTo(laid[^1]) > PlugReach && layout.Parts.Any(part => part.Grow(-PartSkinDepth).HasPoint(point)))
                {
                    inside.Add($"({point.X:0.000}, {point.Y:0.000}, {point.Z:0.000})");
                }
            }
        }

        Assert.True(inside.Count == 0, $"{id} is drawn through a part at {string.Join(' ', inside.Take(FirstFew))} ({inside.Count} samples)");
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
        foreach (var plug in machine.CableOf(id).Plugs.Where(plug => !plug.IsFixed))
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
        var plug = shop.Machine.CableOf(id).Plugs.First(plug => !plug.IsFixed);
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

    // Chosen, not derived: where a pulled plug is let go of, over the parts and the open bench of the first job: above the board, over the supply, over the drives, beside the case.
    private static readonly Vector3[] LetGoPoints = [OpenAboveTheBoard, InsideTheSupply, new(-0.1f, 0.05f, 0.1f), new(0.1f, 0.03f, 0.12f), new(0f, 0.02f, -0.1f)];

    private static Shop WiredFor(bool twoLeads) => twoLeads ? CableTestData.WiredWithTwoLeads() : CableTestData.Wired();

    // Kieron's playthrough, 21 Dec 2026: the drive lead's drive plugs (the hard disk's, the floppy's one partway along) pulled and let go of, then put back in any order, with one lead for both drives and
    // with a lead for each: each plug stays drawn where it is, and the cable is laid every time. The supply end is fixed (Kieron, 21 Dec 2026) and stays in.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_drive_lead_with_its_drive_plugs_let_go_of_goes_back_in_any_order_with_the_supply_end_fixed_in_place(bool twoLeads)
    {
        var shop = WiredFor(twoLeads);
        var layout = Load(shop);
        var machine = shop.Machine;
        machine.OpenChassis();
        foreach (var cable in machine.Chassis.Cables.Where(cable => cable.Id.StartsWith("drive-power", System.StringComparison.Ordinal)))
        {
            var homes = cable.Plugs.ToDictionary(plug => plug, plug => plug.In!);
            var drivePlugs = cable.Plugs.Skip(1).ToList();
            foreach (var at in LetGoPoints)
            {
                foreach (var order in Orders(drivePlugs.Count))
                {
                    var dropped = new Dictionary<Plug, Vector3>();
                    foreach (var plug in drivePlugs)
                    {
                        Assert.Null(machine.TryUnplug(plug));
                        if (RoomOf(layout).NearestClear(at, layout.Points[homes[plug]].Point) is { } place)
                        {
                            dropped[plug] = place;
                        }

                        AssertAllLaidClean(shop, layout, $"{cable.Id} plug {plug.Index} let go at {at}", dropped);
                        Assert.True(cable.SourcePlug.IsPluggedIn);
                    }

                    foreach (var index in order)
                    {
                        var plug = drivePlugs[index];
                        Assert.Null(machine.TryPlug(plug, DropTarget.Connector, homes[plug]));
                        dropped.Remove(plug);
                        AssertAllLaidClean(shop, layout, $"{cable.Id} plug {plug.Index} back, order {string.Join(',', order)}", dropped);
                    }

                    Assert.True(cable.IsPluggedAtEveryEnd);
                }
            }
        }
    }

    // Every order of the plug indexes 0 to count - 1.
    private static IEnumerable<int[]> Orders(int count) => count == 1 ? [[0]] : Orders(count - 1).SelectMany(rest => Enumerable.Range(0, count).Select(at => rest.Take(at).Append(count - 1).Concat(rest.Skip(at)).ToArray()));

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
        foreach (var plug in shop.Machine.CableOf(id).Plugs.Where(plug => !plug.IsFixed))
        {
            Assert.Null(shop.Machine.TryUnplug(plug));
        }

        AssertAllLaidClean(shop, layout, $"{id} with every plug out");
    }

    // In the game, with P8's supply end pulled, the board lead P9 was laid across the run out of P8's board plug, and P8 found no way out ("the goal is inside a laid cable's clearance"),
    // while the layout file's state laid clean: Godot's boxes and points differ from the file's by a fraction of a millimetre, which moves where the grid cells fall. The game's state, as the
    // view handed it to the router (p8_pulled_in_game.txt: "B" the bounds, "P" a part's box, each a position and a size; "L" a run of a cable: id, radius, from, its normal, to, its normal).
    // A plug's run out is now kept clear for its cable while the others are laid, so the laying no longer depends on where the cells fall.
    [Fact]
    public void P8_pulled_at_the_supply_in_the_game_s_own_state_is_laid_clean()
    {
        var lines = File.ReadAllLines(Path.Combine(ShopTests.RepoRoot(), "tests", "Core", "Cables", "p8_pulled_in_game.txt"));
        static float[] Numbers(IEnumerable<string> words) => [.. words.Select(word => float.Parse(word, CultureInfo.InvariantCulture))];
        // a vector is three numbers, x, y, z; a run's line is "L", the cable's id, its radius, then the numbers
        const int ZAfterX = 2;
        const int RadiusWord = 2;
        static Vector3 At(float[] numbers, int first) => new(numbers[first], numbers[first + 1], numbers[first + ZAfterX]);
        const int SizeAt = 3;
        const int ToAt = 6;
        const int ToNormalAt = 9;
        var bounds = Numbers(lines.Single(line => line.StartsWith('B')).Split(' ').Skip(1));
        var parts = lines.Where(line => line.StartsWith('P')).Select(line => Numbers(line.Split(' ').Skip(1))).Select(box => new Aabb(At(box, 0), At(box, SizeAt))).ToList();
        var jobs = lines.Where(line => line.StartsWith('L')).Select(line => line.Split(' ')).GroupBy(words => words[1])
            .Select(cable => new CableJob(cable.Key, [.. cable.Select(words => Numbers(words.Skip(SizeAt))).Select(run => new CableLeg(At(run, 0), At(run, SizeAt), At(run, ToAt), At(run, ToNormalAt)))], Numbers([cable.First()[RadiusWord]])[0]))
            .ToList();

        var laid = CableLaying.Lay(new GridRouter(), new CableWork(jobs, parts, [], new Aabb(At(bounds, 0), At(bounds, SizeAt))));

        Assert.All(laid, job => Assert.True(job.Found, $"{job.CableId}: {job.Reason}"));
        Assert.True(CableCheck.Evaluate([.. laid.Select(job => new LaidCable(job.Path!, job.Radius))], parts, new Aabb(At(bounds, 0), At(bounds, SizeAt))).IsClean);
    }
}
