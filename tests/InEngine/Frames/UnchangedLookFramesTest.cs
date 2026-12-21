using System;
using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// 0019 (R9, AC15): the machine looks as it did before parts moved into folders. Four frames of the first job's machine, taken from
/// <c>main</c> before anything moved (tests/InEngine/Frames/Baselines/), are drawn again and compared within a tolerance: the start view,
/// the cover off, the cover off and the case turned, and from behind. A part that went missing or moved changes far more pixels than
/// the tolerance allows, which <see cref="With_the_hard_disk_hidden_the_cover_off_frame_is_outside_the_tolerance"/> proves.
/// To make the baselines again (from a known good build, under the software renderer), set <c>PCSHOP_RECORD_BASELINES=1</c>.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class UnchangedLookFramesTest
{
    // The environment variable that makes the test write its frames as the new baselines instead of comparing them.
    private const string RecordVariable = "PCSHOP_RECORD_BASELINES";

    private const string BaselineDir = "res://Frames/Baselines";

    // Chosen, not derived: how many channel steps (of 255) one colour channel may differ before the pixel counts as changed: the renderer's
    // shading differs a little between Mesa versions, a missing part by far more.
    private const int ChannelTolerance = 24;

    // Chosen, not derived: the share of the frame's pixels that may count as changed: room for another Mesa version's edge pixels, far
    // less than the disk covers in the cover-off frame (the hidden-disk test proves it).
    private const double ChangedShare = 0.004;

    // Chosen, not derived: wheel presses towards the case once the cover is off, so the inside fills the frame.
    private const int InsidePresses = 4;

    // Chosen, not derived: the turns from the start view, in degrees: the case's side with the cover off, and its back.
    private const float SideDegrees = 50;
    private const float BehindDegrees = 180;

    private const string DiskNode = "hard_disk";

    private static bool Recording => System.Environment.GetEnvironmentVariable(RecordVariable) == "1";

    private static async Task<ISceneRunner> Prepared(bool coverOff)
    {
        var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        Nodes.Find<FpsView>(runner, "Fps").Visible = false; // its numbers change from frame to frame
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        if (coverOff)
        {
            await TakeCoverOff(runner);
            // the bin's list shows again once a screw is out: hidden after, so that the frame is of the machine
            HideJobPanels(runner);
            for (var i = 0; i < InsidePresses; i++)
            {
                runner.SimulateMouseButtonPress(MouseButton.WheelUp);
                await runner.AwaitInputProcessed();
            }
        }

        return runner;
    }

    private static string BaselinePath(string view) => ProjectSettings.GlobalizePath($"{BaselineDir}/{view}.png");

    private static async Task<Image> Look(ISceneRunner runner, float turnDegrees)
    {
        if (turnDegrees != 0)
        {
            await TurnBy(runner, turnDegrees);
        }

        return await Capture(runner);
    }

    // How many pixels differ by more than the tolerance in any channel.
    private static int Changed(Image frame, Image baseline)
    {
        var count = 0;
        for (var y = 0; y < frame.GetHeight(); y++)
        {
            for (var x = 0; x < frame.GetWidth(); x++)
            {
                var a = frame.GetPixel(x, y);
                var b = baseline.GetPixel(x, y);
                if (Math.Abs(a.R8 - b.R8) > ChannelTolerance || Math.Abs(a.G8 - b.G8) > ChannelTolerance || Math.Abs(a.B8 - b.B8) > ChannelTolerance)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int MostChanged => (int)(TestFrames.Width * TestFrames.Height * ChangedShare);

    private static void CheckAgainstBaseline(Image frame, string view)
    {
        Save(frame, $"unchanged_{view}.png");
        if (Recording)
        {
            frame.SavePng(BaselinePath(view));
            return;
        }

        var baseline = Image.LoadFromFile(BaselinePath(view));
        AssertThat(baseline).OverrideFailureMessage($"there is no baseline frame '{view}' (set {RecordVariable}=1 to record it)").IsNotNull();
        baseline.Convert(Image.Format.Rgb8);
        AssertThat(frame.GetSize()).IsEqual(baseline.GetSize());
        var changed = Changed(frame, baseline);
        AssertThat(changed).OverrideFailureMessage($"{changed} pixels of the '{view}' frame differ from its baseline (at most {MostChanged})").IsLessEqual(MostChanged);
    }

    [TestCase]
    public async Task The_start_view_looks_as_it_did()
    {
        using var runner = await Prepared(coverOff: false);
        CheckAgainstBaseline(await Look(runner, 0), "start");
    }

    [TestCase]
    public async Task With_the_cover_off_the_machine_looks_as_it_did()
    {
        using var runner = await Prepared(coverOff: true);
        CheckAgainstBaseline(await Look(runner, 0), "cover_off");
    }

    [TestCase]
    public async Task With_the_cover_off_and_the_case_turned_the_machine_looks_as_it_did()
    {
        using var runner = await Prepared(coverOff: true);
        CheckAgainstBaseline(await Look(runner, SideDegrees), "cover_off_turned");
    }

    [TestCase]
    public async Task From_behind_the_machine_looks_as_it_did()
    {
        using var runner = await Prepared(coverOff: false);
        CheckAgainstBaseline(await Look(runner, BehindDegrees), "behind");
    }

    [TestCase]
    public async Task With_the_hard_disk_hidden_the_cover_off_frame_is_outside_the_tolerance()
    {
        if (Recording)
        {
            return;
        }

        using var runner = await Prepared(coverOff: true);
        Nodes.Find<MeshInstance3D>(runner, DiskNode).Visible = false;
        var frame = await Look(runner, 0);
        Save(frame, "unchanged_cover_off_without_disk.png");
        var baseline = Image.LoadFromFile(BaselinePath("cover_off"));
        baseline.Convert(Image.Format.Rgb8);
        var changed = Changed(frame, baseline);
        AssertThat(changed).OverrideFailureMessage($"hiding the hard disk changed only {changed} pixels: the comparison would miss a missing part").IsGreater(MostChanged);
    }

    // 0026 (AC14): the power supply's drawn features are in the cover-off baseline, so a baseline taken without it would not pass.
    [TestCase]
    public async Task With_the_power_supply_hidden_the_cover_off_frame_is_outside_the_tolerance()
    {
        if (Recording)
        {
            return;
        }

        using var runner = await Prepared(coverOff: true);
        Nodes.Find<MeshInstance3D>(runner, "power_supply").Visible = false;
        var frame = await Look(runner, 0);
        Save(frame, "unchanged_cover_off_without_power_supply.png");
        var baseline = Image.LoadFromFile(BaselinePath("cover_off"));
        baseline.Convert(Image.Format.Rgb8);
        var changed = Changed(frame, baseline);
        AssertThat(changed).OverrideFailureMessage($"hiding the power supply changed only {changed} pixels: the comparison would miss a missing part").IsGreater(MostChanged);
    }
}
