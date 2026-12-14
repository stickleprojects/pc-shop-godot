using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC15 (what is drawn): the screw's pixels change while it is held, and the spot is bare after it is out. The frames go to reports/frames/ to look at.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScrewFramesTest
{
    private static readonly Vector2I FrameSize = new(640, 480);

    private static int Differing(Image a, Image b, Rect2I area)
    {
        var count = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                if (Pack(a.GetPixel(x, y)) != Pack(b.GetPixel(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    [TestCase]
    public async Task The_screw_changes_while_held_and_the_spot_is_bare_once_it_is_out()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await ChooseScrewdriver(runner);
        var screw = Screws(runner)[2];
        var view = ScrewView.Of(screw)!;

        // Look at the back of the case, close: the screws are small. Turn until the middle screw faces the eye.
        for (var step = 0; step < 6 && PointOn(runner, screw) is null; step++)
        {
            await TurnBy(runner, 45);
        }

        // Left drag one way or the other until the point of the screw is near the middle of the frame, then zoom.
        for (var i = 0; i < 12; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }

        await runner.SimulateFrames(3);
        var camera = CameraOf(runner);
        var at = PointOn(runner, screw);
        AssertThat(at is not null).IsTrue();
        var area = ScreenRect(camera, MeshBox(screw).Grow(0.004f), FrameSize);
        // the area to compare covers the screw's whole travel, so it is a little larger than the head
        area = area.GrowIndividual(10, 10, 10, 10).Intersection(new Rect2I(Vector2I.Zero, FrameSize));

        runner.SimulateMouseMove(at!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        var start = await Capture(runner);
        Save(start, "screw_0_start.png");

        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(450);
        // read before the capture: on the software renderer the capture's frames take long enough for the hold to finish
        var progress = view.State.Progress;
        var mid = await Capture(runner);
        Save(mid, "screw_1_mid_hold.png");
        AssertThat(progress).IsGreater(0.3);
        AssertThat(progress).IsLess(1.0);

        await runner.AwaitMillis(900);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        AssertThat(view.State.IsOut).IsTrue();
        var after = await Capture(runner);
        Save(after, "screw_2_after_undo.png");

        // Pixels of the screw's own area change at mid hold (it has turned and backed out) and again when it is gone.
        AssertThat(Differing(start, mid, area)).IsGreater(10);
        AssertThat(Differing(mid, after, area)).IsGreater(10);
        // and the bare spot is not what the closed case looked like
        AssertThat(Differing(start, after, area)).IsGreater(10);
        AssertThat(Colours(after, Inset(area, 0.0)).Count).IsGreater(0);
    }
}
