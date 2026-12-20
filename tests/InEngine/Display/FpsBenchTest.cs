using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Core.Jobs;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>AC22's tooling: the benchmark scene starts the real game and measures the opening size and the next whole multiple of the game's frame. The run itself needs a GPU and is `make fps`.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FpsBenchTest
{
    // Chosen, not derived: a drag in the script's corner long enough to turn the card by a visible amount, in pixels.
    private const float ScriptDragPixels = 40;

    [TestCase]
    public void It_measures_the_opening_size_and_the_next_multiple_of_the_frame_up()
    {
        AssertThat(FpsBench.Sizes).IsEqual(new[] { TestFrames.Size * WindowFit.OpeningScale, TestFrames.Size * (WindowFit.OpeningScale + 1) });
        foreach (var size in FpsBench.Sizes)
        {
            AssertThat(size.X % TestFrames.Width).IsEqual(0);
            AssertThat(size.Y % TestFrames.Height).IsEqual(0);
        }
    }

    [TestCase]
    public async Task The_scene_plays_the_main_scene_while_it_measures()
    {
        using var runner = SceneRunners.Load("res://scenes/fps_bench.tscn");
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var main = Nodes.Find<Node>(runner.Scene(), "Main");
        AssertThat(Nodes.Find<Camera3D>(main, "Camera")).IsNotNull();
    }

    [TestCase]
    public async Task The_benchmark_plays_with_the_job_accepted_and_the_view_settled_at_the_start_view()
    {
        using var runner = SceneRunners.Load("res://scenes/fps_bench.tscn");
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var main = (Bench)Nodes.Find<Node>(runner.Scene(), "Main");
        var view = Nodes.Find<CameraRig>(main, "Camera").View!;
        var start = new OrbitView(view.Limits);

        // accepted at once, so the machine is on the bench and no move in is left to run while it measures
        AssertThat(main.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(main.Turntable.IsVisibleInTree()).IsTrue();
        AssertThat(main.Monitor.IsVisibleInTree()).IsTrue();
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.Distance).IsEqual(start.Distance);
        AssertThat(view.Elevation).IsEqual(start.Elevation);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
    }

    [TestCase]
    public async Task The_held_run_picks_the_card_up_so_the_close_view_is_open_and_it_turns_with_the_script()
    {
        using var runner = SceneRunners.Load("res://scenes/fps_bench.tscn");
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = (FpsBench)runner.Scene();
        var main = (Bench)Nodes.Find<Node>(bench, "Main");
        var hand = Nodes.Find<HandView>(main, "HandView");
        AssertThat(hand.IsOpen).IsFalse();

        bench.PutDeadCardInBox();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        bench.HoldCard();
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the close view is not open on the card").IsTrue();
        AssertThat(hand.HeldFrom).IsEqual(PartPlace.Box);
        // the burn is drawn, so the figures are those of the card the player looks at
        AssertThat(Nodes.Find<MeshInstance3D>(hand.Held!, "scorch").IsVisibleInTree()).OverrideFailureMessage("the held card is not the burnt one").IsTrue();
        var before = hand.Pivot.Basis;
        // the script presses in the empty corner and drags with the left button: the held card turns with it
        var corner = FpsScript.PressAt(bench.GetWindow().Size);
        runner.SimulateMouseMove(corner);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(corner + (Vector2.Right * ScriptDragPixels));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();

        AssertThat(hand.Pivot.Basis.IsEqualApprox(before)).OverrideFailureMessage("the card did not turn").IsFalse();
        AssertThat(hand.IsOpen).OverrideFailureMessage("the script put the card down").IsTrue();
    }
}
