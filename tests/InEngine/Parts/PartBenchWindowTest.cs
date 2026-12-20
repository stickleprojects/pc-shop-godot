using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Game.Jobs;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using PcShop.Tools;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// R14, AC16 (change 0028): the test bench's window shows only what the engine adds to the core's turn and stepping: a drag turns the part's node, each step shows one answer, and the scene has
/// no tool bar or button. The turn's limits and the stepping's ends are core rules (PartBenchWindowCoreTests) and are not asserted again here. Headless, with mouse and key events made by the runner.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartBenchWindowTest
{
    private const string Scene = "res://scenes/part_bench_window.tscn";
    private const string PartId = "base/hard-disk/hd40";

    // Chosen, not derived: where the drag starts and how far it goes sideways, in pixels.
    private static readonly Vector2 DragFrom = new(300, 240);
    private const float DragPixels = 100;

    private static async Task<(ISceneRunner Runner, PartBenchWindow Window)> Opened()
    {
        var runner = SceneRunners.Load(Scene, TestClock.Fast);
        var window = (PartBenchWindow)runner.Scene();
        window.Open(PartId);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        return (runner, window);
    }

    // Chosen, not derived: a small drag in pixels (10 degrees at the game's turn rate) and how many make a bit over a full turn, so every flat or face-on pose is passed within a few degrees.
    private const float SmallDrag = 25;
    private const int StepsPastFullTurn = 40;

    // Chosen, not derived: how close to straight an axis must be to count as lying flat or facing the camera (cosine), and the distance's tolerance in metres.
    private const float Aligned = 0.95f;
    private const double DistanceTolerance = 0.0001;

    // The part's own up, seen from the camera: the camera looks down -Z, so +Z of the view points at the camera.
    private static float UpTowardCamera(PartBenchWindow window) => window.Pivot.Basis.Y.Dot(Vector3.Back);

    [TestCase]
    public async Task A_left_drag_turns_the_part_and_a_right_drag_zooms_instead()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var before = window.Pivot.Basis;
        AssertThat(window.Pivot.GetChildCount()).IsEqual(1);

        await Drag(runner, MouseButton.Right, DragFrom, DragFrom + new Vector2(0, -DragPixels));
        AssertThat(window.Pivot.Basis.IsEqualApprox(before)).IsTrue();
        AssertThat(window.Hold.Distance).IsLess(window.Hold.Limits.Start);

        var turned = window.Pivot.Basis;
        await Drag(runner, MouseButton.Left, DragFrom, DragFrom + new Vector2(DragPixels, 0));
        AssertThat(window.Pivot.Basis.IsEqualApprox(turned)).IsFalse();
    }

    [TestCase]
    public async Task A_vertical_drag_goes_past_flat_and_all_the_way_round_as_the_close_view_does()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var seenFlatFaceOn = false;
        var seenFlatAway = false;
        var seenUpsideDown = false;
        for (var step = 0; step < StepsPastFullTurn; step++)
        {
            await Drag(runner, MouseButton.Left, DragFrom, DragFrom + new Vector2(0, SmallDrag));
            var up = UpTowardCamera(window);
            seenFlatFaceOn |= up > Aligned;
            seenFlatAway |= up < -Aligned;
            seenUpsideDown |= window.Pivot.Basis.Y.Y < -Aligned;
        }

        AssertThat(seenFlatFaceOn).OverrideFailureMessage("the part never lay flat with its top to the camera").IsTrue();
        AssertThat(seenFlatAway).OverrideFailureMessage("the part never lay flat with its top away from the camera").IsTrue();
        AssertThat(seenUpsideDown).OverrideFailureMessage("the part never went upside down").IsTrue();
    }

    [TestCase]
    public async Task A_sideways_drag_turns_it_all_the_way_round_too()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var facing = new System.Collections.Generic.List<float>();
        for (var i = 0; i < StepsPastFullTurn; i++)
        {
            await Drag(runner, MouseButton.Left, DragFrom, DragFrom + new Vector2(SmallDrag, 0));
            facing.Add(window.Pivot.Basis.Z.Z);
        }

        AssertThat(facing.Exists(z => z > Aligned)).OverrideFailureMessage("never faced the camera").IsTrue();
        AssertThat(facing.Exists(z => z < -Aligned)).OverrideFailureMessage("never turned its back to the camera").IsTrue();
    }

    [TestCase]
    public async Task The_wheel_and_the_keys_zoom_both_ways_and_Z_brings_it_back()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var start = window.Hold.Distance;
        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        runner.SimulateMouseButtonRelease(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        var nearer = window.Hold.Distance;
        AssertThat(nearer).IsLess(start);
        AssertThat((double)window.Camera.Position.Z).IsEqualApprox(nearer, DistanceTolerance);

        runner.SimulateKeyPress(Key.Minus);
        runner.SimulateKeyPress(Key.Minus);
        await runner.AwaitInputProcessed();
        AssertThat(window.Hold.Distance).IsGreater(nearer);

        runner.SimulateKeyPress(Key.Equal);
        await runner.AwaitInputProcessed();
        await Drag(runner, MouseButton.Left, DragFrom, DragFrom + new Vector2(DragPixels, DragPixels));
        runner.SimulateKeyPress(Key.Z);
        await runner.AwaitInputProcessed();
        AssertThat(window.Hold.Distance).IsEqual(start);
        AssertThat(window.Pivot.Basis.IsEqualApprox(Basis.Identity)).IsTrue();
    }

    [TestCase]
    public async Task Q_and_E_roll_the_part_while_held()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var before = window.Pivot.Basis;
        runner.SimulateKeyPress(Key.Q);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        runner.SimulateKeyRelease(Key.Q);
        await runner.AwaitInputProcessed();
        var counter = window.Pivot.Basis;
        AssertThat(counter.IsEqualApprox(before)).IsFalse();

        runner.SimulateKeyPress(Key.E);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        runner.SimulateKeyRelease(Key.E);
        await runner.AwaitInputProcessed();
        AssertThat(window.Pivot.Basis.IsEqualApprox(counter)).IsFalse();
    }

    [TestCase]
    public async Task A_part_starts_at_the_angle_the_games_close_view_first_holds_it_at()
    {
        // the card's view is turned in its data (hand.view), so a bench that started every part as it is would show it edge-on
        const string CardId = "base/graphics-card/vga16";
        var runner = SceneRunners.Load(Scene, TestClock.Fast);
        using var _ = runner;
        var window = (PartBenchWindow)runner.Scene();
        window.Open(CardId);
        using var game = SceneRunners.Load(MainScene, TestClock.Fast);
        var model = GD.Load<PackedScene>($"{ShopLoader.FolderOf(CardId)}/model.glb").Instantiate<Node3D>();
        var hand = HandViewOf(game);
        hand.AddChild(model);
        hand.Open(model);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(window.Pivot.Basis.IsEqualApprox(hand.Pivot.Basis)).IsTrue();
        AssertThat(window.Pivot.Basis.IsEqualApprox(Basis.Identity)).OverrideFailureMessage("the card starts as it is, not turned as the close view turns it").IsFalse();
    }

    [TestCase]
    public async Task The_window_says_what_the_bench_data_says()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var report = PartBenchWindow.Data().Report(PartId).Value;

        AssertThat(window.PartName.Text).IsEqual($"{report.Name} ({PartId})");
        for (var index = 0; index < report.Stages.Count; index++)
        {
            AssertThat(window.Answer.Text).EndsWith(PartReportText.StageLine(report.Stages, index));
            runner.SimulateKeyPress(Key.Right);
            await runner.AwaitInputProcessed();
        }
    }

    [TestCase]
    public async Task Each_step_shows_one_answer()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var first = window.Answer.Text;
        AssertThat(first).IsNotEmpty();
        AssertThat(first).Contains("1 of");

        runner.SimulateKeyPress(Key.Right);
        await runner.AwaitInputProcessed();
        var second = window.Answer.Text;
        AssertThat(second).IsNotEqual(first);
        AssertThat(second).Contains("2 of");
        AssertThat(window.StageIndex).IsEqual(1);

        runner.SimulateKeyPress(Key.Left);
        await runner.AwaitInputProcessed();
        AssertThat(window.Answer.Text).IsEqual(first);
    }

    [TestCase]
    public async Task The_part_is_named_and_the_window_has_no_tool_bar_or_buttons()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        AssertThat(window.PartName.Text).Contains(PartId);
        AssertThat(Nodes.FindAll<BaseButton>(window, "*", atLeast: 0).Count).IsEqual(0);
        AssertThat(Nodes.FindAll<Toolbar>(window, "*", atLeast: 0).Count).IsEqual(0);
        AssertThat(Nodes.FindAll<Hud>(window, "*", atLeast: 0).Count).IsEqual(0);
    }
}
