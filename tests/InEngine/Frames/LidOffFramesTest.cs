using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Game.Display;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Playtest 14 Dec 2026: with the cover off and the case turned, black areas showed inside the base (it was
/// hollow, so the feet and the bench showed through it). The frames are looked at from several yaws and elevations
/// and must hold no large solid near-black area: the outlines are one pixel wide, so a pixel whose whole
/// neighbourhood is near-black is a filled region, not a line.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class LidOffFramesTest
{
    // Chosen, not derived: how far each way from a pixel, in pixels, its neighbourhood must be near-black too for it
    // to count as inside a filled region: wider than a one-pixel outline, so lines never count.
    private const int Reach = 2;

    // Chosen, not derived: the most pixels deep inside near-black regions a frame may have: room for the case's small
    // dark gaps and the real board's near-black chips (drive controller and graphics card) and the outline bands between
    // the four memory sockets, which measured 220 at yaw 60, tilt 0 and 116 at yaw 50, tilt 20 on llvmpipe (18 Dec 2026);
    // 300 still sits far below what a hollow part shows.
    private const int MostSolidPixels = 300;

    // Chosen, not derived: wheel presses towards the case once the cover is off, so the base and the feet fill the frame.
    private const int BaseInViewPresses = 4;

    // Chosen, not derived: wheel presses towards the case for the close-up of the front, where heavy outline bands
    // would show at their worst.
    private const int CloseUpPresses = 8;

    // Chosen, not derived: a slight turn from the start view, so the close-up sees the front at an angle, as a player
    // looking closely would.
    private const float CloseUpYawDegrees = -25;

    // Chosen, not derived: the most of the frame that near-black pixels may cover in the close-up: one-pixel outlines
    // leave it nearly clean, where heavy bands cover far more.
    private const double MostDarkShare = 0.04;

    // Chosen, not derived: the turns (yaw and elevation, in degrees) between the frames looked at with the cover off:
    // round the case, down from the start's elevation to the lowest, then up to the highest.
    private static readonly (float Yaw, float Tilt)[] Looks = { (0, 0), (50, 20), (60, 20), (60, -45), (60, 50), (60, 0) };

    // The tool, frame-rate and tray panels are dark panels of the HUD, not the scene: their rectangles, with the
    // clearance the bar's edge needs.
    private static Rect2[] HudPanels(ISceneRunner runner)
    {
        var hud = HudOf(runner);
        Control[] panels = { hud.Toolbar, Nodes.Find<FpsView>(runner, "Fps"), hud.Tray, hud.LabelPanel };
        return panels.Select(panel => panel.GetGlobalRect().Grow(ToolbarClearance)).ToArray();
    }

    private static bool IsSceneDark(Image frame, Rect2[] hudPanels, int x, int y) =>
        !hudPanels.Any(panel => panel.HasPoint(new Vector2(x, y))) && IsNearBlack(frame.GetPixel(x, y));

    // Pixels deep inside a near-black region (every pixel within Reach of them is near-black too).
    private static int SolidBlackPixels(Image frame, Rect2[] hudPanels)
    {
        var dark = new bool[TestFrames.Width, TestFrames.Height];
        for (var y = 0; y < TestFrames.Height; y++)
        {
            for (var x = 0; x < TestFrames.Width; x++)
            {
                dark[x, y] = IsSceneDark(frame, hudPanels, x, y);
            }
        }

        var solid = 0;
        for (var y = Reach; y < TestFrames.Height - Reach; y++)
        {
            for (var x = Reach; x < TestFrames.Width - Reach; x++)
            {
                var all = true;
                for (var dy = -Reach; dy <= Reach && all; dy++)
                {
                    for (var dx = -Reach; dx <= Reach && all; dx++)
                    {
                        all = dark[x + dx, y + dy];
                    }
                }

                if (all)
                {
                    solid++;
                }
            }
        }

        return solid;
    }

    // Left drag by degrees of yaw and of elevation from empty bench, at the camera's own scales, then the pointer back off the case.
    private static async Task Look(ISceneRunner runner, float yaw, float tilt)
    {
        var from = BenchPoints.EmptyBench;
        var pixels = new Vector2(yaw / (float)OrbitView.DegreesPerPixelTurn, tilt / (float)OrbitView.DegreesPerPixelTilt);
        await Drag(runner, MouseButton.Left, from, from + pixels);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseMove(from);
        await runner.AwaitInputProcessed();
    }

    private static async Task ZoomIn(ISceneRunner runner, int presses)
    {
        for (var i = 0; i < presses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }
    }

    [TestCase]
    public async Task With_the_cover_off_no_angle_shows_a_large_solid_black_area()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = BenchOf(runner).CoverControl;
        await TakeScrewsOut(runner);
        // the bin's list shows again once a screw is out: hidden after, so that the frame is of the machine
        HideJobPanels(runner);

        cover.State.Drag(cover.State.Travel, false);
        // as in play, the cover goes to the background (the drag here is made on the state, so the trip is started by hand)
        AssertThat(cover.Trip.SendToBackground()).IsTrue();
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover's trip to the background to end");

        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ZoomIn(runner, BaseInViewPresses);

        var worst = 0;
        var n = 0;
        foreach (var (yaw, tilt) in Looks)
        {
            await Look(runner, yaw, tilt);
            var frame = await Capture(runner);
            Save(frame, $"playtest_lid_off_{n++}.png");
            // the hover label is a panel too, and it moves: the pointer may rest on a labelled part (the loose cable) in some looks
            var solid = SolidBlackPixels(frame, HudPanels(runner));
            worst = Math.Max(worst, solid);
            AssertThat(solid).OverrideFailureMessage($"{solid} solid near-black pixels at step {n - 1} (yaw {yaw}, tilt {tilt}): a hollow part").IsLess(MostSolidPixels);
        }

        AssertThat(worst).IsLess(MostSolidPixels);
    }

    [TestCase]
    public async Task Close_up_of_the_front_the_outlines_are_thin_lines_not_heavy_bands()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        HideMonitor(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ZoomIn(runner, CloseUpPresses);

        await Look(runner, CloseUpYawDegrees, 0);
        var frame = await Capture(runner);
        Save(frame, "playtest_outline_front.png");
        var hudPanels = HudPanels(runner);
        var dark = 0;
        for (var y = 0; y < TestFrames.Height; y++)
        {
            for (var x = 0; x < TestFrames.Width; x++)
            {
                if (IsSceneDark(frame, hudPanels, x, y))
                {
                    dark++;
                }
            }
        }

        // lines one pixel wide leave the frame nearly clean
        var mostDark = (int)(TestFrames.Width * TestFrames.Height * MostDarkShare);
        AssertThat(dark).OverrideFailureMessage($"{dark} near-black pixels in a close-up of the front").IsLess(mostDark);
    }
}
