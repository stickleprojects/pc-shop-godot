using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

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

    // Chosen, not derived: the fewest pixels of the start view the mains lead's three parts may each cover, set from the frame (0017, Kieron, 16 Dec:
    // a lead he could not see): the socket and the cable are bigger than a stub, the plug is the cable's end on the power supply.
    private const int MinSocketArea = 160;
    private const int MinCableArea = 400;
    private const int MinPlugArea = 150;

    // Chosen, not derived: the share of the cable's width, from its right-hand end, that counts as the plug on the power supply.
    private const double PlugShare = 0.4;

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

    private static bool Related(Node a, Node b) => a == b || a.IsAncestorOf(b) || b.IsAncestorOf(a);

    // The grid points of the frame where the picker's front-most part is the node or one of its children.
    private static List<Vector2I> Visible(ISceneRunner runner, Node3D part)
    {
        var picker = PickerOf(runner);
        var points = new List<Vector2I>();
        for (var y = 0; y < TestFrames.Height; y += Step)
        {
            for (var x = 0; x < TestFrames.Width; x += Step)
            {
                if (picker.PickAt(new Vector2(x, y), out _) is { } found && Related(found, part))
                {
                    points.Add(new Vector2I(x, y));
                }
            }
        }

        return points;
    }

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

    private static async Task CheckParts(ISceneRunner runner, string view, params string[] names)
    {
        var frame = await Capture(runner);
        Save(frame, $"inside_parts_{view}.png");
        foreach (var name in names)
        {
            CheckPart(frame, view, name, Visible(runner, Nodes.Find<Node3D>(runner, name)), MinArea);
        }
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
        AssertThat(difference).OverrideFailureMessage($"{name}, {view}: its colour differs by only {difference} from what is round it").IsGreaterEqual(MinColourDifference);
    }

    [TestCase]
    public async Task At_the_start_view_the_parts_show_and_leave_the_card_its_slot_and_its_screw_clear()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await CheckParts(runner, "start", "power_supply", "hard_disk");
        await CheckMainsLead(runner);
        var bench = BenchOf(runner);
        var clear = new List<(string, Node3D)>
        {
            ("card", Nodes.Find<Node3D>(bench.SlotCard, "vga_card")),
            ("screw", Nodes.Find<Node3D>(bench.SlotCard, HoleName)),
        };
        var slotted = Nodes.Find<Node3D>(runner, "isa_slot");
        clear.Add(("slot", slotted));
        var others = clear.Select(c => (c.Item1, Visible(runner, c.Item2))).ToList();
        foreach (var name in new[] { "power_supply", "power_supply_fan", "hard_disk", "power_cable", "power_socket" })
        {
            var bounds = Bounds(Visible(runner, Nodes.Find<Node3D>(runner, name)));
            foreach (var (what, hits) in others)
            {
                var inside = hits.Count(p => bounds.HasPoint(p));
                AssertThat(inside).OverrideFailureMessage($"{name} overlaps the {what} in the frame ({inside} samples)").IsEqual(0);
            }
        }
    }

    // The mains lead at the start view: the socket on the back panel, the cable, and the cable's plug end on the power supply are each
    // clearly visible (area and colour against what is round them). The plug is the cable's right-hand part on screen.
    private static async Task CheckMainsLead(ISceneRunner runner)
    {
        var frame = await Capture(runner);
        var socket = Visible(runner, Nodes.Find<Node3D>(runner, "power_socket"));
        CheckPart(frame, "start", "power_socket", socket, MinSocketArea);
        var cable = Visible(runner, Nodes.Find<Node3D>(runner, "power_cable"));
        CheckPart(frame, "start", "power_cable", cable, MinCableArea);
        var bounds = Bounds(cable);
        var plugLeft = bounds.End.X - (int)(bounds.Size.X * PlugShare);
        CheckPart(frame, "start", "power_plug", cable.Where(p => p.X >= plugLeft).ToList(), MinPlugArea);
    }

    [TestCase]
    public async Task From_the_side_the_parts_still_show()
    {
        using var runner = SceneRunners.Load(MainScene);
        await Prepare(runner);
        await TurnBy(runner, TurnedDegrees);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await CheckParts(runner, "turned", "power_supply", "hard_disk", "power_cable");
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
    public async Task The_three_blank_covers_show_no_dark_slot()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var frame = await Capture(runner);
        Save(frame, "inside_parts_covers.png");
        foreach (var name in new[] { "bay_525_upper", "bay_525_lower", "bay_35" })
        {
            var seen = Visible(runner, Nodes.Find<Node3D>(runner, name));
            AssertThat(seen.Count).OverrideFailureMessage($"{name} is not in view at the start view").IsGreater(0);
            var bounds = Bounds(seen);
            var middle = bounds.Grow(-(int)(bounds.Size.X * CoverMargin));
            var dark = seen.Count(p => middle.HasPoint(p) && IsNearBlack(frame.GetPixel(p.X, p.Y)));
            AssertThat(dark).OverrideFailureMessage($"{name}: {dark} near-black samples in its middle").IsLessEqual(MostDarkInCover);
        }
    }
}
