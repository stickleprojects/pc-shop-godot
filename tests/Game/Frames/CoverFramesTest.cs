using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC17 to AC19 (what is drawn): the cover's pixels change while it shakes, slides and goes to the background. The frames go to reports/frames/ to look at.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CoverFramesTest
{
    private static readonly Vector2I FrameSize = new(640, 480);

    private static int Differing(Image a, Image b)
    {
        var count = 0;
        for (var y = 0; y < FrameSize.Y; y++)
        {
            for (var x = 0; x < FrameSize.X; x++)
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
    public async Task The_cover_shakes_when_locked_slides_when_free_and_rests_in_the_background()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var cover = BenchOf(runner).CoverControl;
        await TurnBy(runner, 60);
        await runner.SimulateFrames(2);
        var at = PointOn(runner, cover.Cover);
        AssertThat(at is not null).IsTrue();

        // the pointer rests off the case so the frames show no hover highlight
        var closed = await Capture(runner);
        Save(closed, "cover_0_closed.png");

        // locked: press and move a little, then capture while it shakes
        runner.SimulateMouseMove(at!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(at.Value + new Vector2(30, 6));
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(45);
        AssertThat(cover.IsShaking).IsTrue();
        var shaking = await Capture(runner);
        Save(shaking, "cover_1_locked_shake.png");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(400);
        AssertThat(Differing(closed, shaking)).IsGreater(20);

        // free: every screw out, the cover half way along its rails
        foreach (var screw in Screws(runner))
        {
            var view = ScrewView.Of(screw)!;
            view.State.Hold(10);
            view.Apply();
        }

        // let them fall into the tray
        await runner.AwaitMillis(600);

        runner.SimulateMouseMove(new Vector2(4, 475));
        await runner.AwaitInputProcessed();
        cover.State.Drag(cover.State.Travel / 2, false);
        await runner.SimulateFrames(3);
        var sliding = await Capture(runner);
        Save(sliding, "cover_2_mid_slide.png");
        AssertThat(Differing(closed, sliding)).IsGreater(200);

        cover.State.Drag(cover.State.Travel, false);
        await runner.SimulateFrames(3);
        AssertThat(cover.State.IsAside).IsTrue();
        // the drag here is made on the state, so the trip is started as the cover's drag would start it
        AssertThat(cover.Trip.SendToBackground()).IsTrue();
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover's trip to the background to end");

        AssertThat(cover.Trip.CanFetch).IsTrue();
        await runner.SimulateFrames(2);
        var aside = await Capture(runner);
        Save(aside, "cover_3_background.png");
        AssertThat(Differing(sliding, aside)).IsGreater(200);
        AssertThat(Colours(aside).Count).IsGreater(4);
        AssertThat(Screws(runner).All(s => !s.Visible)).IsTrue();

        // the same from the front at the whole-bench zoom, where the cover leans against the wall at the back and all of it is in the frame
        await TurnBy(runner, -60);
        await ZoomOutFully(runner);
        Save(await Capture(runner), "cover_4_background_front.png");
        var camera = CameraOf(runner);
        var seen = MeshBox(cover.Cover);
        for (var i = 0; i < 8; i++)
        {
            var corner = camera.UnprojectPosition(seen.GetEndpoint(i));
            AssertThat(corner.X).IsBetween(0f, (float)FrameSize.X);
            AssertThat(corner.Y).IsBetween(0f, (float)FrameSize.Y);
        }
    }
}
