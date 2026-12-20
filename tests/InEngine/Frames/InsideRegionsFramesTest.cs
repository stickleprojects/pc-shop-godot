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
/// 0026 (AC13), every part reads without its label: with the labels and panels hidden, at 640x480, each part's screen region (the corners of its mesh's box through
/// the camera) differs from the ring of pixels round it in mean colour or in detail (how many pixels sit on an edge), in the cover-off view and, for the floppy drive,
/// in the front view. The frames go to reports/frames/ for a person to look at.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class InsideRegionsFramesTest
{
    // Chosen, not derived: how far round a part's region, in pixels, the ring of what is round it reaches.
    private const int Ring = 8;

    // Chosen, not derived: the fewest total channel steps (of 765) between the region's mean colour and the ring's, or the least difference in the share of edge pixels: a flat part differs by its colour, a part with grilles and slots by its detail, a part that does neither is a patch of what is round it.
    private const int MinColourDifference = 20;
    private const double MinDetailDifference = 0.04;

    // Chosen, not derived: how many luminance steps (of 255) between two neighbouring pixels count as an edge.
    private const int EdgeStep = 24;

    // Chosen, not derived: the smallest region, in pixels along each side, that is measured: a part smaller than that at this view is not a region.
    private const int MinSide = 6;

    // Chosen, not derived: the views, each a turn (degrees), a tilt (degrees) and zoom steps in, inside the player's limits: the inside from above, where no part
    // hides behind the front panel, and the power supply's right face, where the fan is.
    private static readonly (double Turn, double Tilt, int Zoom) FromAbove = (0, 40, 3);
    private static readonly (double Turn, double Tilt, int Zoom) FanView = (-50, 25, 3);

    private static readonly string[] CoverOffParts =
    [
        "power_supply", "drive_cage", "hard_disk", "motherboard", "cpu", "memory", "floppy_drive", "drive_controller_card", "vga_card",
    ];

    private static Rect2I RegionOf(Image frame, ISceneRunner runner, string name)
    {
        var node = Nodes.Find<Node3D>(runner, name);
        var box = node is MeshInstance3D mesh ? OwnBox(mesh) : MeshBox(node);
        return ScreenRect(CameraOf(runner), box, frame.GetSize());
    }

    // The share of the pixels of the area (not in `skip`) that sit on an edge: differ from the pixel to their right or below by more than a step.
    private static (double Edges, Vector3 Mean) Measure(Image frame, Rect2I area, Rect2I? skip)
    {
        var edges = 0;
        var count = 0;
        var sum = Vector3.Zero;
        for (var y = area.Position.Y; y < area.End.Y - 1; y++)
        {
            for (var x = area.Position.X; x < area.End.X - 1; x++)
            {
                if (skip is { } hole && hole.HasPoint(new Vector2I(x, y)))
                {
                    continue;
                }

                var c = frame.GetPixel(x, y);
                sum += new Vector3(c.R8, c.G8, c.B8);
                count++;
                if (Math.Abs(Luminance(c) - Luminance(frame.GetPixel(x + 1, y))) > EdgeStep || Math.Abs(Luminance(c) - Luminance(frame.GetPixel(x, y + 1))) > EdgeStep)
                {
                    edges++;
                }
            }
        }

        return count == 0 ? (0, Vector3.Zero) : ((double)edges / count, sum / count);
    }

    private static void CheckRegion(Image frame, ISceneRunner runner, string view, string name, List<string> misses)
    {
        var region = RegionOf(frame, runner, name);
        if (region.Size.X < MinSide || region.Size.Y < MinSide)
        {
            misses.Add($"{name}, {view}: its region {region} is out of the frame or too small");
            return;
        }

        var ring = region.Grow(Ring).Intersection(new Rect2I(Vector2I.Zero, frame.GetSize()));
        var (regionEdges, regionMean) = Measure(frame, region, null);
        var (ringEdges, ringMean) = Measure(frame, ring, region);
        var colour = (int)(Math.Abs(regionMean.X - ringMean.X) + Math.Abs(regionMean.Y - ringMean.Y) + Math.Abs(regionMean.Z - ringMean.Z));
        var detail = Math.Abs(regionEdges - ringEdges);
        GD.Print($"region {view} {name}: {region} colour {colour} detail {detail:F3}");
        if (colour < MinColourDifference && detail < MinDetailDifference)
        {
            misses.Add($"{name}, {view}: colour differs by {colour} (at least {MinColourDifference}) and detail by {detail:F3} (at least {MinDetailDifference}) from what is round it: it reads as a patch of it");
        }
    }

    private static async Task<ISceneRunner> Prepared(bool coverOff)
    {
        var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        Nodes.Find<PcShop.Game.Display.FpsView>(runner, "Fps").Visible = false;
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        if (coverOff)
        {
            await TakeCoverOff(runner);
        }

        await runner.SimulateFrames(TestFrames.CaptureFrames);
        return runner;
    }

    private static void Report(List<string> misses) => AssertThat(string.Join("\n", misses)).IsEmpty();

    [TestCase]
    public async Task With_the_cover_off_each_part_differs_from_what_is_round_it()
    {
        using var runner = await Prepared(coverOff: true);
        await LookFrom(runner, FromAbove.Turn, FromAbove.Tilt, FromAbove.Zoom);
        var frame = await Capture(runner);
        Save(frame, "inside_regions_cover_off.png");
        var misses = new List<string>();
        foreach (var name in CoverOffParts)
        {
            CheckRegion(frame, runner, "cover_off", name, misses);
        }

        Report(misses);
    }

    // The fan is on the power supply's right face, edge-on at the start view: seen with the case turned the other way.
    [TestCase]
    public async Task With_the_cover_off_and_the_case_turned_the_fan_differs_from_what_is_round_it()
    {
        using var runner = await Prepared(coverOff: true);
        await LookFrom(runner, FanView.Turn, FanView.Tilt, FanView.Zoom);
        var frame = await Capture(runner);
        Save(frame, "inside_regions_fan.png");
        var misses = new List<string>();
        CheckRegion(frame, runner, "turned", "power_supply_fan", misses);
        Report(misses);
    }

    [TestCase]
    public async Task From_the_front_the_floppy_drive_differs_from_what_is_round_it()
    {
        using var runner = await Prepared(coverOff: false);
        var frame = await Capture(runner);
        Save(frame, "inside_regions_front.png");
        var misses = new List<string>();
        CheckRegion(frame, runner, "front", "floppy_drive", misses);
        Report(misses);
    }
}
