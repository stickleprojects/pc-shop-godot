using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC17 to AC19 (what is drawn): the cover's pixels change while it shakes, slides and goes to the background. The frames go to reports/frames/ to look at.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CoverFramesTest
{
    // Chosen, not derived: the turn from the start view that brings the cover's face into sight, wide enough on
    // screen for its shake and its slide to change many pixels.
    private const float CoverInSightDegrees = 60;

    // Chosen, not derived: the share of the rails' travel the cover is at in the mid-slide frame, so the frame shows
    // the cover off its closed place but still on the case.
    private const double MidSlide = 0.5;

    // Chosen, not derived: the fewest pixels that must differ from the closed frame while the cover is pressed and
    // shaking: a real change, not a stray pixel or two.
    private const int ShakenPixels = 20;

    // Chosen, not derived: the fewest pixels that must differ once the cover has slid or gone to the background: the
    // cover is a large part, so a real move changes many times what the shake does.
    private const int MovedPixels = 200;

    // Chosen, not derived: a short drag, in pixels, that a locked cover refuses: long enough to count as a drag
    // along the rails, short enough to stay on the cover.
    private static readonly Vector2 LockedDrag = new(30, 6);

    [TestCase]
    public async Task The_cover_shakes_when_locked_slides_when_free_and_rests_in_the_background()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = BenchOf(runner).CoverControl;
        await TurnBy(runner, CoverInSightDegrees);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var at = PointOn(runner, cover.Cover) ?? throw new InvalidOperationException($"the cover is not in sight after a turn of {CoverInSightDegrees} degrees");

        // the pointer rests off the case so the frames show no hover highlight
        var closed = await Capture(runner);
        Save(closed, "cover_0_closed.png");

        // locked: press and move a little, then capture once the shake has started (it is observed, not timed: under
        // load a fixed wait could outlast the shake)
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var shakesBefore = cover.ShakeCount;
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(at + LockedDrag);
        await runner.AwaitInputProcessed();
        await Wait.Until(runner, () => cover.ShakeCount > shakesBefore, TestTimings.Beyond(CoverShake.Seconds), "the locked cover to start shaking");
        var shaking = await Capture(runner);
        Save(shaking, "cover_1_locked_shake.png");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await Wait.Until(runner, () => !cover.IsShaking, TestTimings.Beyond(CoverShake.Seconds), "the cover's shake to end");
        AssertThat(Differing(closed, shaking)).IsGreater(ShakenPixels);

        // free: every screw out, the cover part way along its rails
        await TakeScrewsOut(runner);

        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        cover.State.Drag(cover.State.Travel * MidSlide, false);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var sliding = await Capture(runner);
        Save(sliding, "cover_2_mid_slide.png");
        AssertThat(Differing(closed, sliding)).IsGreater(MovedPixels);

        cover.State.Drag(cover.State.Travel, false);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(cover.State.IsAside).IsTrue();
        // the drag here is made on the state, so the trip is started as the cover's drag would start it
        AssertThat(cover.Trip.SendToBackground()).IsTrue();
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover's trip to the background to end");

        AssertThat(cover.Trip.CanFetch).IsTrue();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var aside = await Capture(runner);
        Save(aside, "cover_3_background.png");
        AssertThat(Differing(sliding, aside)).IsGreater(MovedPixels);
        AssertThat(Colours(aside).Count).IsGreater(FewestSceneColours);
        AssertThat(Screws(runner).All(s => !s.Visible)).IsTrue();

        // the same from the front at the whole-bench zoom, where the cover leans against the wall at the back and all of it is in the frame
        await TurnBy(runner, -CoverInSightDegrees);
        await ZoomOutFully(runner);
        Save(await Capture(runner), "cover_4_background_front.png");
        var camera = CameraOf(runner);
        var seen = MeshBox(cover.Cover);
        for (var i = 0; i < BoxCorners; i++)
        {
            var corner = camera.UnprojectPosition(seen.GetEndpoint(i));
            AssertThat(corner.X).IsBetween(0f, TestFrames.Width);
            AssertThat(corner.Y).IsBetween(0f, TestFrames.Height);
        }
    }
}
