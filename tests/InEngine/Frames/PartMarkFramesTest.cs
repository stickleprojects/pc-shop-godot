using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// The mark of the recognisable-parts check (0030, AC8, AC8b, AC10, AC9): the pictures show a part marked with the game's own tint on its own meshes only. For each of the 8 parts, in the
/// first view of <c>tools/part_views.json</c>, the changed pixels (with the tint and without) are the marked region. It is not empty and lies inside the screen projection of the part's own
/// meshes; the region of its control part (the same view) differs from it; and the drive cage's and the hard disk's regions differ, with no mesh in common. How far each pair's regions
/// overlap is written to <c>reports/frames/part_mark_overlaps.txt</c>, which the protocol's "cannot pass" statements are checked against.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartMarkFramesTest
{
    private static readonly string TablePath = RepoFiles.At("docs/recognisable-parts.md");
    private const string NotPossible = "not possible";
    private const string CageId = "drive_cage";
    private const string DiskId = "hard_disk";
    private const string OverlapsFile = "part_mark_overlaps.txt";
    private const char CellSeparator = '|';
    private const int ControlCell = 5;

    // Chosen, not derived: how many pixels either side of a mesh's projected box the marked region may reach (the box is projected from its corners and rounded).
    private const int ProjectionMargin = 1;

    // The parts, by node name in the first job's machine (the same 8 as the table of docs/recognisable-parts.md).
    private static readonly string[] PartIds =
    [
        "cpu", "drive_cage", "drive_controller_card", "floppy_drive", "hard_disk", "memory", "motherboard", "power_supply",
    ];

    [TestCase]
    public async Task The_mark_covers_only_the_parts_own_meshes_and_a_control_marks_something_else()
    {
        var controls = ReadControls();
        using var data = ShopDataPath.Use("res://data/first_job.json");
        using var runner = SceneRunners.Load(MainScene);
        BenchHelpers.HudOf(runner).Visible = false;
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeCoverOff(runner);
        Nodes.Find<Outlines>(runner, "Outlines").SetVisible(false);
        var camera = CameraOf(runner).GetViewport().GetCamera3D();
        var tint = PartPicker.NewTint();
        var overlaps = new StringBuilder("part;control;marked_pixels;control_pixels;overlap_pixels\n");
        var regions = new Dictionary<string, bool[]>();
        foreach (var id in PartIds)
        {
            var part = Nodes.Find<Node3D>(runner, id);
            var view = PartViewsFile.For(id)[0];
            await LookFrom(runner, view.Turn, view.Tilt, view.ZoomSteps);
            var plain = await Capture(runner);
            var own = await MarkedRegion(runner, plain, part, tint);
            regions[id] = own;
            var inside = PartPicker.OwnMeshes(part).Select(mesh => ScreenRect(camera, OwnBox(mesh), TestFrames.Size).Grow(ProjectionMargin)).ToList();
            var marked = Count(own);
            AssertThat(marked).OverrideFailureMessage($"{id}: the tint changed no pixel in {view.Number}").IsGreater(0);
            AssertThat(PixelsOutside(own, inside)).OverrideFailureMessage($"{id}: the marked region reaches outside the part's own meshes").IsEqual(0);
            var control = controls[id];
            if (!control.StartsWith(NotPossible, StringComparison.Ordinal))
            {
                var other = await MarkedRegion(runner, plain, Nodes.Find<Node3D>(runner, control), tint);
                AssertThat(Differing(own, other)).OverrideFailureMessage($"{id}: the control {control} marks the same pixels as the part").IsGreater(0);
                overlaps.Append(CultureInfo.InvariantCulture, $"{id};{control};{marked};{Count(other)};{Overlap(own, other)}\n");
            }

            await LookBack(runner, view.Turn, view.Tilt, view.ZoomSteps);
        }

        AssertThat(Differing(regions[DiskId], regions[CageId])).OverrideFailureMessage("the hard disk's mark and the drive cage's mark are the same pixels").IsGreater(0);
        overlaps.Append(CultureInfo.InvariantCulture, $"{DiskId};{CageId};{Count(regions[DiskId])};{Count(regions[CageId])};{Overlap(regions[DiskId], regions[CageId])}\n");
        var diskMeshes = PartPicker.OwnMeshes(Nodes.Find<Node3D>(runner, DiskId)).ToList();
        var cageMeshes = PartPicker.OwnMeshes(Nodes.Find<Node3D>(runner, CageId)).ToList();
        AssertThat(diskMeshes.Intersect(cageMeshes).Count()).OverrideFailureMessage("the disk's own meshes and the cage's share a mesh").IsEqual(0);
        var dir = ReportsDir;
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, OverlapsFile), overlaps.ToString());
    }

    // The pixels the tint changes when it is laid on the part's own meshes: the frame with it, against the frame without. The tint is taken off again.
    private static async Task<bool[]> MarkedRegion(ISceneRunner runner, Image plain, Node3D part, StandardMaterial3D tint)
    {
        var meshes = PartPicker.OwnMeshes(part).ToList();
        foreach (var mesh in meshes)
        {
            mesh.MaterialOverlay = tint;
        }

        var marked = await Capture(runner);
        foreach (var mesh in meshes)
        {
            mesh.MaterialOverlay = null;
        }

        var before = plain.GetData();
        var after = marked.GetData();
        var region = new bool[before.Length / PixelBytes];
        for (var pixel = 0; pixel < region.Length; pixel++)
        {
            var at = pixel * PixelBytes;
            region[pixel] = before.AsSpan(at, PixelBytes).SequenceEqual(after.AsSpan(at, PixelBytes)) is false;
        }

        return region;
    }

    // An Rgb8 frame holds three bytes (red, green, blue) for each pixel.
    private const int PixelBytes = 3;

    private static int Count(bool[] region) => region.Count(set => set);

    private static int Overlap(bool[] a, bool[] b) => a.Where((set, pixel) => set && b[pixel]).Count();

    private static int Differing(bool[] a, bool[] b) => a.Where((set, pixel) => set != b[pixel]).Count();

    private static int PixelsOutside(bool[] region, List<Rect2I> rects) =>
        region.Where((set, pixel) => set && !rects.Any(rect => rect.HasPoint(new Vector2I(pixel % TestFrames.Size.X, pixel / TestFrames.Size.X)))).Count();

    // The control of each part, from the table in the protocol document (the last cell of its row).
    private static Dictionary<string, string> ReadControls()
    {
        var controls = new Dictionary<string, string>();
        foreach (var line in Godot.FileAccess.GetFileAsString(TablePath).Split('\n'))
        {
            var cells = line.Trim().Trim(CellSeparator).Split(CellSeparator, StringSplitOptions.TrimEntries);
            if (line.StartsWith(CellSeparator) && cells.Length > ControlCell && PartIds.Contains(cells[0]))
            {
                controls[cells[0]] = cells[ControlCell];
            }
        }

        return controls;
    }
}
