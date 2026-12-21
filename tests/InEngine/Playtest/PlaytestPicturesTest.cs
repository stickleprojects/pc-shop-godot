using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static PcShop.Tests.Playtest.PlayerHands;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Playtest;

/// <summary>
/// One picture of each kind of part refitted by the playtest's hands, so that a person can look at it (<c>reports/playtest/</c>): the case open, the part and what stood in its way taken out (set up through
/// state, since the picture is of the look and not of the way out), then put back by the mouse from the parts bin's list, and drawn from the part's own recognisable view with the game's tint on its own
/// meshes. It checks nothing: a wrong turn or a part half through another shows in the picture. Real rendering, so it runs under xvfb (<c>make playtest-suite</c>), never headless.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Playtest")]
public class PlaytestPicturesTest
{
    private const string FallbackViews = "drive_controller_card";

    /// <summary>Where the pictures go; git-ignored with the other reports.</summary>
    public static readonly string PicturesDir = RepoFiles.At("reports/playtest");

    private static async Task Picture(PartKind kind, string file)
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        Place[] out_ = [.. kind.Before, kind.Place];
        await StartAt.PartsInBox(runner, out_);
        foreach (var place in out_.AsEnumerable().Reverse())
        {
            var each = PartKind.At(place);
            await RefitFromBin(runner, UnitIn(bench, place), each.Body, each.RightSlot, each.Large);
        }

        // the pointer is parked in a corner, so that no hover label or filtered list is drawn over the part
        runner.SimulateMouseMove(new Vector2(TestFrames.Width - 1, TestFrames.Height - 1));
        await runner.SimulateFrames(TestFrames.SettleFrames);
        HideJobPanels(runner);
        HideMonitor(runner);
        Directory.CreateDirectory(PicturesDir);
        var views = PartViewsFile.For(kind.Place == PcShop.Core.Chassis.Chassis.DeskPlace ? FallbackViews : kind.Body.Replace("vga_card", FallbackViews, StringComparison.Ordinal));
        var tint = PartPicker.NewTint();
        if (kind.Place != PcShop.Core.Chassis.Chassis.DeskPlace)
        {
            foreach (var mesh in PartPicker.OwnMeshes(NodeAt(bench, kind.Place)))
            {
                mesh.MaterialOverlay = tint;
            }
        }

        var view = kind.Place == PcShop.Core.Chassis.Chassis.DeskPlace ? null : views[0];
        if (view is not null)
        {
            await LookFrom(runner, view.Turn, view.Tilt, view.ZoomSteps);
        }

        (await Capture(runner)).SavePng(Path.Combine(PicturesDir, file));
    }

    [TestCase]
    public async Task Picture_of_the_graphics_card_refitted() => await Picture(PartKind.At(PartKind.GraphicsPlace), "graphics_card.png");

    [TestCase]
    public async Task Picture_of_the_drive_controller_card_refitted() => await Picture(PartKind.At(PartKind.ControllerPlace), "drive_controller_card.png");

    [TestCase]
    public async Task Picture_of_the_hard_disk_refitted() => await Picture(PartKind.At(PartKind.DiskPlace), "hard_disk.png");

    [TestCase]
    public async Task Picture_of_the_floppy_drive_refitted() => await Picture(PartKind.At(PartKind.FloppyPlace), "floppy_drive.png");

    [TestCase]
    public async Task Picture_of_the_drive_cage_refitted() => await Picture(PartKind.At(PartKind.CagePlace), "drive_cage.png");

    [TestCase]
    public async Task Picture_of_the_power_supply_refitted() => await Picture(PartKind.At(PcShop.Core.Chassis.Chassis.SupplyPlace), "power_supply.png");

    [TestCase]
    public async Task Picture_of_the_motherboard_refitted() => await Picture(PartKind.At(PcShop.Core.Chassis.Chassis.BoardPlace), "motherboard.png");

    [TestCase]
    public async Task Picture_of_the_case_put_back() => await Picture(PartKind.At(PcShop.Core.Chassis.Chassis.DeskPlace), "case.png");
}
