using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Playtest 14 Dec 2026: with the cover off and the case turned, black areas showed inside the base (it was
/// hollow, so the feet and the bench showed through it). The frames are looked at from several yaws and elevations
/// and must hold no large solid near-black area: the outlines are one pixel wide, so a pixel whose whole
/// 5x5 neighbourhood is near-black is a filled region, not a line.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class LidOffFramesTest
{
    private const int NearBlack = 24;
    private const int Reach = 2;
    private const int MostSolidPixels = 60;
    private static readonly Vector2I FrameSize = new(640, 480);

    // The tool, frame-rate and tray labels are dark panels of the HUD, not the scene.
    private static readonly Rect2I[] HudPanels = { new(0, 0, 130, 34), new(480, 0, 160, 34), new(540, 440, 100, 40) };

    private static bool IsNearBlack(Color c) => c.R8 <= NearBlack && c.G8 <= NearBlack && c.B8 <= NearBlack;

    private static bool IsSceneDark(Image frame, int x, int y)
    {
        foreach (var panel in HudPanels)
        {
            if (panel.HasPoint(new Vector2I(x, y)))
            {
                return false;
            }
        }

        return IsNearBlack(frame.GetPixel(x, y));
    }

    // Pixels deep inside a near-black region (every pixel within Reach of them is near-black too).
    private static int SolidBlackPixels(Image frame)
    {
        var dark = new bool[FrameSize.X, FrameSize.Y];
        for (var y = 0; y < FrameSize.Y; y++)
        {
            for (var x = 0; x < FrameSize.X; x++)
            {
                dark[x, y] = IsSceneDark(frame, x, y);
            }
        }

        var solid = 0;
        for (var y = Reach; y < FrameSize.Y - Reach; y++)
        {
            for (var x = Reach; x < FrameSize.X - Reach; x++)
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

    // Left drag by degrees of yaw and of elevation, from empty bench (0.4 and 0.3 degrees a pixel).
    private static async Task Look(ISceneRunner runner, float yaw, float tilt)
    {
        var from = new Vector2(4, 475);
        await Drag(runner, MouseButton.Left, from, from + new Vector2(yaw / 0.4f, tilt / 0.3f));
        await runner.SimulateFrames(2);
        runner.SimulateMouseMove(from);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public async Task With_the_cover_off_no_angle_shows_a_large_solid_black_area()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var cover = BenchOf(runner).CoverControl;
        foreach (var screw in Screws(runner))
        {
            var view = ScrewView.Of(screw)!;
            view.State.Hold(10);
            view.Apply();
        }

        // let them fall into the tray
        await runner.AwaitMillis(600);

        cover.State.Drag(cover.State.Travel, false);
        // as in play, the cover goes to the background (the drag here is made on the state, so the trip is started by hand)
        AssertThat(cover.Trip.SendToBackground()).IsTrue();
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover's trip to the background to end");

        await runner.SimulateFrames(3);

        // zoom in a little, so the base and the feet fill the frame
        for (var i = 0; i < 4; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }

        // yaw and elevation steps: down from the start's elevation to the lowest, up to the highest
        var steps = new List<(float Yaw, float Tilt)> { (0, 0), (50, 20), (60, 20), (60, -45), (60, 50), (60, 0) };
        var worst = 0;
        var n = 0;
        foreach (var (yaw, tilt) in steps)
        {
            await Look(runner, yaw, tilt);
            var frame = await Capture(runner);
            Save(frame, $"playtest_lid_off_{n++}.png");
            var solid = SolidBlackPixels(frame);
            worst = System.Math.Max(worst, solid);
            AssertThat(solid).OverrideFailureMessage($"{solid} solid near-black pixels at step {n - 1} (yaw {yaw}, tilt {tilt}): a hollow part").IsLess(MostSolidPixels);
        }

        AssertThat(worst).IsLess(MostSolidPixels);
    }

    [TestCase]
    public async Task Close_up_of_the_front_the_outlines_are_thin_lines_not_heavy_bands()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        for (var i = 0; i < 8; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }

        await Look(runner, -25, 0);
        var frame = await Capture(runner);
        Save(frame, "playtest_outline_front.png");
        var dark = 0;
        for (var y = 0; y < FrameSize.Y; y++)
        {
            for (var x = 0; x < FrameSize.X; x++)
            {
                if (IsSceneDark(frame, x, y))
                {
                    dark++;
                }
            }
        }

        // lines one pixel wide leave the frame nearly clean
        AssertThat(dark).OverrideFailureMessage($"{dark} near-black pixels in a close-up of the front").IsLess(FrameSize.X * FrameSize.Y * 4 / 100);
    }
}
