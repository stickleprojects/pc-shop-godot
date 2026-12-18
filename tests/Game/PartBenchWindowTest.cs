using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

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

    [TestCase]
    public async Task A_left_drag_turns_the_part_and_a_right_drag_does_not()
    {
        var (runner, window) = await Opened();
        using var _ = runner;
        var before = window.Pivot.Rotation;
        AssertThat(window.Pivot.GetChildCount()).IsEqual(1);

        await Drag(runner, MouseButton.Right, DragFrom, DragFrom + new Vector2(DragPixels, 0));
        AssertThat(window.Pivot.Rotation).IsEqual(before);

        await Drag(runner, MouseButton.Left, DragFrom, DragFrom + new Vector2(DragPixels, 0));
        AssertThat(window.Pivot.Rotation.Y).IsNotEqual(before.Y);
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
