using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// 0017 (R1, R2, R4, R5), what is drawn: with the cover off, at the start view and one turned view, the power supply, its fan and the hard disk each cover
/// enough pixels and differ in colour from what is behind them, and at the start view they leave the card, its slot and its screw clear; the front's three
/// blank covers show no dark slot. The frames go to reports/frames/ for a person to look at (the plan's human check).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class InsidePartsFramesTest
{
    // Chosen, not derived: the grid, in pixels, the frame is sampled on to find which part is in front where.
    private const int Step = 4;

    // Chosen, not derived: the fewest pixels of the frame a part may cover (its fan is the smallest), so it reads as a shape.
    private const int MinArea = 120;

    // Chosen, not derived: the fewest pixels of the start view the loose mains cable (with its two plugs) may cover, set from the frame
    // (0017, Kieron, 16 Dec 2026): the coil seen at 4768 px, so half of that: the coil and both plugs are seen, not a stub.
    private const int MinCableArea = 2400;

    // Chosen, not derived: the fewest pixels of the view from behind the power supply's C14 inlet (seen through the hole in the back panel) may cover.
    private const int MinInletArea = 100;

    // An axis-aligned box has this many corners.
    private const int BoxCorners = 8;

    // Chosen, not derived: a turn from the start view, in degrees, that puts the case's back to the eye.
    private const float BehindDegrees = 180;

    // Chosen, not derived: the fewest total channel steps (of 765) the part's mean colour must differ from the ring of pixels round it.
    private const int MinColourDifference = 30;

    // Chosen, not derived: how far round a part, in pixels, the ring of what is round it reaches.
    private const int Ring = 6;

    // Chosen, not derived: a turn from the start view, in degrees, that shows the inside from the side.
    private const float TurnedDegrees = 50;

    // Chosen, not derived: the share of a blank cover's middle, on each side, left out so the outline round it is not counted.
    private const double CoverMargin = 0.25;

    // Chosen, not derived: the most near-black pixels the middle of a blank cover may show: a dark slot would be a long dark bar.
    private const int MostDarkInCover = 4;

    // Chosen, not derived: the view from above (a turn, a tilt and zoom steps in), inside the player's limits, where the power supply's top and the disk in its cage show.
    private static readonly (double Turn, double Tilt, int Zoom) AboveView = (0, 40, 3);

    // Chosen, not derived: the fewest samples of the power supply's top that must be dark (a vent slot or a printed line) and pale (the label).
    private const int MinFeatureSamples = 8;

    // Chosen, not derived: the luminance (of 255) above which a pixel counts as the pale label, not the box's steel.
    private const double PaleLuminance = 235;

    // Chosen, not derived: the least share of the disk's region (the corners of its box through the camera) that lies in the cage's: the boxes' corners are
    // seen in perspective, so a few pixels of the disk's may stand out (4 of 137 high at 0.97 measured); a disk clear of its cage shares far less.
    private const double MinSharedWithCage = 0.9;

    // The disk stands inside the cage of the same pale steel, so against its own surroundings it differs little in colour; it is checked for its area here, and against the
    // cage in the above view (AC4), where the pictures show it clear.
    private static readonly string[] AreaOnly = ["hard_disk"];

    private static bool Related(Node a, Node b) => a == b || a.IsAncestorOf(b) || b.IsAncestorOf(a);

    // What the picker's front-most part is at each grid point of the frame, for one view, in the order the grid is walked.
    private sealed record Sampled(List<(Vector2I At, Node3D Found)> Hits);

    // Picks the whole grid once. A view is sampled once and the result is used for every part checked in it: the view does not change between the checks
    // (nothing moves and no frame is advanced in between), so each part gets the same points as if the grid were picked again for it.
    private static Sampled Sample(ISceneRunner runner)
    {
        var picker = PickerOf(runner);
        var hits = new List<(Vector2I, Node3D)>();
        for (var y = 0; y < TestFrames.Height; y += Step)
        {
            for (var x = 0; x < TestFrames.Width; x += Step)
            {
                if (picker.PickAt(new Vector2(x, y), out _) is { } found)
                {
                    hits.Add((new Vector2I(x, y), found));
                }
            }
        }

        return new Sampled(hits);
    }

    // The grid points of the view where the picker's front-most part is the node or one of its children.
    private static List<Vector2I> Visible(Sampled view, Node3D part) => view.Hits.Where(hit => Related(hit.Found, part)).Select(hit => hit.At).ToList();

    private static Rect2I Bounds(List<Vector2I> points)
    {
        var low = new Vector2I(points.Min(p => p.X), points.Min(p => p.Y));
        var high = new Vector2I(points.Max(p => p.X), points.Max(p => p.Y));
        return new Rect2I(low, high - low + Vector2I.One);
    }

    private static Vector3 Mean(Image frame, IEnumerable<Vector2I> points)
    {
        var sum = Vector3.Zero;
        var n = 0;
        foreach (var p in points)
        {
            var c = frame.GetPixel(p.X, p.Y);
            sum += new Vector3(c.R8, c.G8, c.B8);
            n++;
        }

        return n == 0 ? Vector3.Zero : sum / n;
    }

    private static async Task Prepare(ISceneRunner runner)
    {
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeCoverOff(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
    }

    // Checks each named part in the view the runner shows, and returns the view's samples for any further checks in it.
    private static async Task<Sampled> CheckParts(ISceneRunner runner, string view, params string[] names)
    {
        var frame = await Capture(runner);
        Save(frame, $"inside_parts_{view}.png");
        var sampled = Sample(runner);
        foreach (var name in names)
        {
            CheckPart(frame, view, name, Visible(sampled, Nodes.Find<Node3D>(runner, name)), MinArea);
        }

        return sampled;
    }

    // One part's visible points: enough pixels, and a colour that differs from the ring of pixels round it.
    private static void CheckPart(Image frame, string view, string name, List<Vector2I> seen, int minArea)
    {
        AssertThat(seen.Count * Step * Step).OverrideFailureMessage($"{name}, {view}: covers only {seen.Count * Step * Step} px").IsGreaterEqual(minArea);
        var inside = seen.ToHashSet();
        var ring = new List<Vector2I>();
        var area = Bounds(seen).Grow(Ring).Intersection(new Rect2I(Vector2I.Zero, TestFrames.Size));
        for (var y = area.Position.Y - (area.Position.Y % Step); y < area.End.Y; y += Step)
        {
            for (var x = area.Position.X - (area.Position.X % Step); x < area.End.X; x += Step)
            {
                if (!inside.Contains(new Vector2I(x, y)))
                {
                    ring.Add(new Vector2I(x, y));
                }
            }
        }

        var a = Mean(frame, seen);
        var b = Mean(frame, ring);
        var difference = (int)(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.Z - b.Z));
        if (AreaOnly.Contains(name))
        {
            return;
        }

        AssertThat(difference).OverrideFailureMessage($"{name}, {view}: its colour differs by only {difference} from what is round it").IsGreaterEqual(MinColourDifference);
    }

    [TestCase]
    public async Task At_the_start_view_the_parts_show_and_leave_the_card_its_slot_and_its_screw_clear()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        var bench = BenchOf(runner);
        // the coil is on the bench only while the cable is out of the machine
        bench.Shop.Machine.PowerSupply!.Unplug();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var sampled = await CheckParts(runner, "start", "power_supply", "hard_disk");
        CheckPart(await Capture(runner), "start", "power_cable", Visible(sampled, bench.PowerCable), MinCableArea);
        CheckCableApart(runner);
        var clear = new List<(string, Node3D)>
        {
            ("card", Nodes.Find<Node3D>(bench.SlotCard, "vga_card")),
            ("screw", Nodes.Find<Node3D>(bench.SlotCard, HoleName)),
        };
        var slotted = Nodes.Find<Node3D>(runner, "isa_slot");
        clear.Add(("slot", slotted));
        var others = clear.Select(c => (c.Item1, Visible(sampled, c.Item2))).ToList();
        foreach (var name in new[] { "power_supply", "power_supply_fan", "hard_disk" })
        {
            var bounds = Bounds(Visible(sampled, Nodes.Find<Node3D>(runner, name)));
            foreach (var (what, hits) in others)
            {
                var inside = hits.Count(p => bounds.HasPoint(p));
                AssertThat(inside).OverrideFailureMessage($"{name} overlaps the {what} in the frame ({inside} samples)").IsEqual(0);
            }
        }
    }

    // The loose cable lies clear of everything else on the bench: outside the case's turning circle (the farthest any part of the case gets
    // from the turntable's axis, so the case can turn without touching it) and clear of the monitor and the parts box.
    private static void CheckCableApart(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var cable = AabbOf(bench.PowerCable);
        var axis = new Vector2(bench.Turntable.GlobalPosition.X, bench.Turntable.GlobalPosition.Z);
        var reach = 0f;
        var worst = string.Empty;
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(bench.CaseBody, "*", atLeast: 0).Where(m => m.IsVisibleInTree()))
        {
            var box = mesh.GlobalTransform * mesh.GetAabb();
            for (var i = 0; i < BoxCorners; i++)
            {
                var corner = box.GetEndpoint(i);
                var d = new Vector2(corner.X, corner.Z).DistanceTo(axis); if (d > reach) { reach = d; worst = mesh.Name; }
            }
        }

        // the nearest corner of any of the cable's triangles to the axis, from above
        var nearest = float.MaxValue;
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(bench.PowerCable, "*", atLeast: 0))
        {
            foreach (var vertex in mesh.Mesh.GetFaces())
            {
                var world = mesh.GlobalTransform * vertex;
                nearest = Math.Min(nearest, new Vector2(world.X, world.Z).DistanceTo(axis));
            }
        }

        AssertThat(nearest > reach).OverrideFailureMessage($"the cable is within the case's turning circle ({nearest} m, the case reaches {reach} m at {worst})").IsTrue();
        AssertThat(cable.Intersects(AabbOf(bench.Monitor))).OverrideFailureMessage("the cable lies in the monitor").IsFalse();
        AssertThat(cable.Intersects(AabbOf(bench.PartsBox))).OverrideFailureMessage("the cable lies in the parts box").IsFalse();
    }

    private static Aabb AabbOf(Node3D root)
    {
        Aabb? all = null;
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(root, "*", atLeast: 0))
        {
            var box = mesh.GlobalTransform * mesh.GetAabb();
            all = all is { } known ? known.Merge(box) : box;
        }

        return all ?? throw new InvalidOperationException($"{root.Name} has no mesh");
    }

    // The case turned right round (180 degrees), its back to the eye: the empty C14 inlet shows through its hole in the back panel (the power supply's
    // shroud and pins, the only part of the power supply the panel does not hide), covering enough of the frame and differing in colour from what is round it.
    [TestCase]
    public async Task From_behind_the_power_supplys_inlet_shows_through_the_hole_in_the_back_of_the_case()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        // the plug would cover the inlet
        BenchOf(runner).Shop.Machine.PowerSupply!.Unplug();
        await TurnBy(runner, BehindDegrees);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var frame = await Capture(runner);
        Save(frame, "inside_parts_back.png");
        CheckPart(frame, "back", "power_supply_inlet", Visible(Sample(runner), Nodes.Find<Node3D>(runner, "power_supply")), MinInletArea);
    }

    [TestCase]
    public async Task From_the_side_the_parts_still_show()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await TurnBy(runner, TurnedDegrees);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await CheckParts(runner, "turned", "power_supply", "hard_disk");
    }

    // The fan is on the power supply's right side face (plan amendment, 16 Dec 2026), which is edge-on at the start view, so it is checked
    // from the other side, turned the other way, with the cover off.
    [TestCase]
    public async Task From_the_right_side_the_fan_shows_with_the_cover_off()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await TurnBy(runner, -TurnedDegrees);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await CheckParts(runner, "fan_cover_off", "power_supply_fan");
    }

    // With the cover on, the fan shows through the round opening in the cover's right wall.
    [TestCase]
    public async Task From_the_right_side_the_fan_shows_through_the_hole_in_the_cover()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TurnBy(runner, -TurnedDegrees);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await CheckParts(runner, "fan_through_hole", "power_supply_fan");
    }

    [TestCase]
    public async Task The_two_blank_covers_show_no_dark_slot()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var frame = await Capture(runner);
        Save(frame, "inside_parts_covers.png");
        var sampled = Sample(runner);
        foreach (var name in new[] { "bay_525_upper", "bay_525_lower" })
        {
            var seen = Visible(sampled, Nodes.Find<Node3D>(runner, name));
            AssertThat(seen.Count).OverrideFailureMessage($"{name} is not in view at the start view").IsGreater(0);
            var bounds = Bounds(seen);
            var middle = bounds.Grow(-(int)(bounds.Size.X * CoverMargin));
            var dark = seen.Count(p => middle.HasPoint(p) && IsNearBlack(frame.GetPixel(p.X, p.Y)));
            AssertThat(dark).OverrideFailureMessage($"{name}: {dark} near-black samples in its middle").IsLessEqual(MostDarkInCover);
        }
    }

    // 0026 (AC14): the power supply's features are drawn: from above, its top shows the rating label (pale) with its printed lines and the dark vent slots, not a plain box.
    [TestCase]
    public async Task From_above_the_power_supply_shows_its_label_and_its_vent_slots()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await LookFrom(runner, AboveView.Turn, AboveView.Tilt, AboveView.Zoom);
        var frame = await Capture(runner);
        Save(frame, "inside_parts_power_supply_above.png");
        var seen = Visible(Sample(runner), Nodes.Find<Node3D>(runner, "power_supply"));
        var dark = seen.Count(p => IsNearBlack(frame.GetPixel(p.X, p.Y)));
        var pale = seen.Count(p => Luminance(frame.GetPixel(p.X, p.Y)) > PaleLuminance);
        GD.Print($"power supply above: {seen.Count} samples, {dark} dark, {pale} pale");
        AssertThat(dark).OverrideFailureMessage($"the power supply shows {dark} dark samples: no vent slots or printed lines").IsGreaterEqual(MinFeatureSamples);
        AssertThat(pale).OverrideFailureMessage($"the power supply shows {pale} pale samples: no label").IsGreaterEqual(MinFeatureSamples);
    }

    // 0026 (AC4): the hard disk sits in the drive cage with no gap: its region in the frame lies inside the cage's, and the pixel at the disk's middle shows the disk, so
    // the disk is not floating clear of the cage or hidden by it.
    [TestCase]
    public async Task From_above_the_hard_disk_sits_in_the_drive_cage_with_no_gap()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await LookFrom(runner, AboveView.Turn, AboveView.Tilt, AboveView.Zoom);
        var frame = await Capture(runner);
        Save(frame, "inside_parts_disk_in_cage.png");
        var camera = PcShop.Tests.Support.BenchHelpers.CameraOf(runner);
        var disk = Nodes.Find<MeshInstance3D>(runner, "hard_disk");
        var cage = Nodes.Find<MeshInstance3D>(runner, "drive_cage");
        var diskRegion = ScreenRect(camera, PcShop.Tests.Support.BenchHelpers.OwnBox(disk), TestFrames.Size);
        var cageRegion = ScreenRect(camera, PcShop.Tests.Support.BenchHelpers.OwnBox(cage), TestFrames.Size);
        GD.Print($"disk above: region {diskRegion} in cage region {cageRegion}");
        var shared = (double)cageRegion.Intersection(diskRegion).Area / diskRegion.Area;
        AssertThat(shared).OverrideFailureMessage($"only {shared:F2} of the disk's region {diskRegion} lies in the cage's {cageRegion}: a gap").IsGreaterEqual(MinSharedWithCage);
        var picker = PickerOf(runner);
        var middle = diskRegion.GetCenter();
        var found = picker.PickAt(new Vector2(middle.X, middle.Y), out _);
        AssertThat(found is not null && Related(found, disk)).OverrideFailureMessage("the disk is not what shows at its own middle").IsTrue();
    }
}
