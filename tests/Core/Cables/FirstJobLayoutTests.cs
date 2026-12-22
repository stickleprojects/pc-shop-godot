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

    private static CableType TypeOf(Cable cable) => CableTestData.Types.First(type => type.PlugKind == cable.Plugs[0].Kind);

    private static CableJob JobOf(Cable cable, Layout layout) => CablePlace.JobFor(cable, TypeOf(cable).ClearanceRadius, connector => layout.Points[connector], TypeOf(cable).ExitLength)!;

    // Every cable of the machine that is connected, laid together as the view does when a cable finds no room among those laid: none left unlaid, and the check clean.
    private static void AssertAllLaidClean(Shop shop, Layout layout, string state)
    {
        var jobs = shop.Machine.Chassis.Cables.Where(cable => cable.IsPluggedAtEveryEnd).Select(cable => JobOf(cable, layout)).ToList();
        var laid = CableLaying.Lay(new GridRouter(), new CableWork(jobs, layout.Parts, [], layout.Bounds));

        var unlaid = laid.Where(job => !job.Found).Select(job => $"{job.CableId}: {job.Reason}").ToList();
        Assert.True(unlaid.Count == 0, $"{state}: not laid: {string.Join("; ", unlaid)}");
        var report = CableCheck.Evaluate([.. laid.Select(job => new LaidCable(job.Path!, job.Radius))], layout.Parts, layout.Bounds);
        Assert.True(report.IsClean, $"{state}: {report}");
    }

    // The layout of the machine as the game lays it: every cable that belongs on a fitted part, plugged in or not, laid together. A route as text, so that two layouts compare.
    private static Dictionary<string, string> LayoutOf(Shop shop, Layout layout)
    {
        var jobs = CableLayout.Jobs(shop.Machine.Chassis.Cables, shop.Machine.Chassis.ConnectorOwners, TypeOf, connector => layout.Points[connector]);
        var laid = CableLaying.Lay(new GridRouter(), new CableWork(jobs, layout.Parts, [], layout.Bounds));

        Assert.True(laid.All(job => job.Found), string.Join("; ", laid.Where(job => !job.Found).Select(job => $"{job.CableId}: {job.Reason}")));
        return laid.ToDictionary(job => job.CableId, job => string.Join(' ', job.Path!));
    }

    private static readonly string[] CableIds = ["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"];

    // Kieron, 22 Dec 2026: "remove it, add it again, and it must be back to the same added layout".
    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void Removing_a_cable_and_adding_it_again_moves_no_cable(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var all = LayoutOf(shop, layout);
        var cable = shop.Machine.CableOf(id);

        Assert.Null(shop.Machine.TryRemoveCable(cable));
        Assert.Equal(all, LayoutOf(shop, layout));

        Assert.Null(shop.Machine.TryConnect(cable.Plugs[^1].Home!));
        Assert.Equal(all, LayoutOf(shop, layout));
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("drive-power")]
    [InlineData("disk-ribbon")]
    public void A_job_that_starts_with_a_cable_missing_has_the_layout_of_the_machine_wired_whole_before_and_after_it_is_added(string id)
    {
        var whole = CableTestData.Wired();
        var all = LayoutOf(whole, Load(whole));
        var shop = CableTestData.Wired(id);
        var layout = Load(shop);

        Assert.Equal(all, LayoutOf(shop, layout));
        Assert.Null(shop.Machine.TryConnect(shop.Machine.CableOf(id).Plugs[^1].Home!));
        Assert.Equal(all, LayoutOf(shop, layout));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Any_order_of_removing_and_adding_ends_in_the_same_layout(bool addReversed)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var all = LayoutOf(shop, layout);
        var homes = CableIds.ToDictionary(id => id, id => shop.Machine.CableOf(id).Plugs[^1].Home!);
        foreach (var id in CableIds)
        {
            Assert.Null(shop.Machine.TryRemoveCable(shop.Machine.CableOf(id)));
        }

        foreach (var id in addReversed ? CableIds.Reverse() : CableIds)
        {
            Assert.Null(shop.Machine.TryConnect(homes[id]));
            Assert.Equal(all, LayoutOf(shop, layout));
        }
    }

    [Fact]
    public void A_cable_on_a_part_that_is_not_fitted_has_no_place_in_the_layout()
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var owners = shop.Machine.Chassis.ConnectorOwners.Where(owner => owner is not HardDisk).ToList();

        var jobs = CableLayout.Jobs(shop.Machine.Chassis.Cables, owners, TypeOf, connector => layout.Points[connector]);

        Assert.Equal(["p8", "p9", "floppy-ribbon"], jobs.Select(job => job.CableId));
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
        var jobs = shop.Machine.Chassis.Cables.Select(cable => JobOf(cable, layout)).ToList();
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

    // Removing any one cable leaves the others laid clean, and connecting it again lays every cable clean (Kieron, 21 Dec 2026: a cable is connected or removed).
    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void With_any_one_cable_removed_the_others_are_laid_clean_and_with_it_connected_again_all_are(string id)
    {
        var shop = CableTestData.Wired();
        var layout = Load(shop);
        var cable = shop.Machine.CableOf(id);
        var home = cable.Plugs[^1].In!;

        Assert.Null(shop.Machine.TryRemoveCable(cable));
        AssertAllLaidClean(shop, layout, $"{id} removed");

        Assert.Null(shop.Machine.TryConnect(home));
        AssertAllLaidClean(shop, layout, $"{id} connected again");
    }

    // In the game, with P8 removed, the board lead P9 was laid across the run out of P8's board plug, and P8 found no way out ("the goal is inside a laid cable's clearance"),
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
