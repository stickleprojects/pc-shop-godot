using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC15 (what is drawn): the screw's pixels change while it is held, and the spot is bare after it is out. The frames go to reports/frames/ to look at.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScrewFramesTest
{
    // Chosen, not derived: each turn while looking for the screw is half a side's turn, so a screw near a corner of
    // the case is caught facing the eye rather than skipped.
    private const float LookStepDegrees = SideTurnDegrees * TestFrames.Middle;

    // Chosen, not derived: wheel presses towards the case once the screw is in sight, so its small head covers
    // enough pixels to compare.
    private const int CloseUpPresses = 12;

    // Chosen, not derived: the fewest pixels of the screw's area that must change for the screw to have visibly
    // turned, backed out or gone: a real change, not a stray pixel or two.
    private const int ChangedPixels = 10;

    [TestCase]
    public async Task The_screw_changes_while_held_and_the_spot_is_bare_once_it_is_out()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var screws = Screws(runner);
        var screw = screws[(int)(screws.Count * TestFrames.Middle)];
        var view = Nodes.ScrewViewOf(screw);

        // Look at the back of the case, close: the screws are small. Turn until the middle screw faces the eye, then zoom.
        var looks = CircleDegrees / LookStepDegrees;
        for (var step = 0; step < looks && PointOn(runner, screw) is null; step++)
        {
            await TurnBy(runner, LookStepDegrees);
        }

        for (var i = 0; i < CloseUpPresses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }

        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var camera = CameraOf(runner);
        var at = PointOn(runner, screw) ?? throw new InvalidOperationException("the middle screw is not in sight close up");
        // the area to compare covers the screw's whole travel: it backs out by its withdrawal and turns in place
        var area = ScreenRect(camera, MeshBox(screw).Grow((float)ScrewState.WithdrawMetres), TestFrames.Size);

        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var start = await Capture(runner);
        Save(start, "screw_0_start.png");

        var holdTimeout = TestTimings.Beyond(Bench.HoldSeconds());
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await Wait.Until(runner, () => view.State.Progress >= BenchPoints.EarlyHoldShare, holdTimeout, "the screw to be part way through its hold");
        // read before the capture: on the software renderer the capture's frames take long enough for the hold to finish
        var progress = view.State.Progress;
        var mid = await Capture(runner);
        Save(mid, "screw_1_mid_hold.png");
        AssertThat(progress).IsLess(1.0);

        await Wait.Until(runner, () => view.State.IsOut, holdTimeout, "the screw to come out at the end of the hold");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var after = await Capture(runner);
        Save(after, "screw_2_after_undo.png");

        // Pixels of the screw's own area change at mid hold (it has turned and backed out) and again when it is gone.
        AssertThat(Differing(start, mid, area)).IsGreater(ChangedPixels);
        AssertThat(Differing(mid, after, area)).IsGreater(ChangedPixels);
        // and the bare spot is not what the closed case looked like
        AssertThat(Differing(start, after, area)).IsGreater(ChangedPixels);
        AssertThat(Colours(after, area).Count).IsGreater(0);
    }
}
