using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>AC1, AC2, AC3, AC4 (R1): a right-click anywhere puts the tool down and changes nothing else; a right-drag still zooms; Esc leaves the tool alone.</summary>
[TestSuite]
[RequireGodotRuntime]
public class RightClickTest
{
    // Chosen, not derived: a right-drag long enough to be a drag, and well past a click's wobble.
    private const float RightDragPixels = 60;

    private static Toolbar BarOf(ISceneRunner runner) => HudOf(runner).Toolbar;

    private static Task RightClick(ISceneRunner runner, Vector2 at) => Drag(runner, MouseButton.Right, at, at);

    // Everything a right-click must leave as it is (AC2).
    private static object[] Snapshot(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var camera = CameraOf(runner);
        return new object[]
        {
            camera.GlobalTransform,
            bench.Turntable.Rotation.Y,
            camera.View!.Distance,
            bench.CoverControl.State.Position,
            bench.CoverControl.State.IsClosed,
            bench.Shop.Machine.SlotState(),
            bench.Shop.RestPlace.Card is null,
            bench.Shop.Box.Count,
            bench.Shop.Machine.IsPoweredOn,
            HudOf(runner).Money.Text.Text,
            HudOf(runner).Message.Text.Text,
            PickerOf(runner).HoveredPart is null,
        };
    }

    [TestCase]
    public async Task A_right_click_puts_the_screwdriver_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        AssertThat(BarOf(runner).ScrewdriverButton.ButtonPressed).IsTrue();

        await RightClick(runner, BenchPoints.EmptyBench);

        AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Hand);
        AssertThat(BarOf(runner).HandButton.ButtonPressed).IsTrue();
        AssertThat(BarOf(runner).ScrewdriverButton.ButtonPressed).IsFalse();
        AssertThat(BarOf(runner).CursorTexture).IsNull();
    }

    [TestCase]
    public async Task A_right_click_with_the_hand_chosen_changes_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var before = Snapshot(runner);

        await RightClick(runner, BenchPoints.EmptyBench);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Hand);
        AssertThat(Snapshot(runner).SequenceEqual(before)).OverrideFailureMessage("a right-click with the hand changed the state").IsTrue();
    }

    [TestCase]
    public async Task A_right_click_over_empty_bench_the_cover_and_the_case_puts_every_tool_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = await ShowPart(runner, Nodes.Find<Node3D>(runner, "Cover"));
        var body = await ShowPart(runner, Nodes.Find<Node3D>(runner, "bay_525_lower"));
        AssertThat(cover is not null && body is not null).IsTrue();
        var places = new[] { BenchPoints.EmptyBench, body!.Value };
        foreach (var tool in Enum.GetValues<Tool>())
        {
            foreach (var at in places)
            {
                BarOf(runner).State.Select(tool);
                await RightClick(runner, at);
                AssertThat(BarOf(runner).State.Selected).OverrideFailureMessage($"{tool} was not put down at {at}").IsEqual(Tool.Hand);
            }
        }

        // the cover's own place, after the case has turned back to show it
        var onCover = await ShowPart(runner, Nodes.Find<Node3D>(runner, "Cover"));
        BarOf(runner).State.Select(Tool.Screwdriver);
        await RightClick(runner, onCover!.Value);
        AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Hand);
    }

    [TestCase]
    public async Task A_right_drag_zooms_and_keeps_the_screwdriver()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var view = CameraOf(runner).View!;
        var start = view.Distance;

        await Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + new Vector2(0, -RightDragPixels));

        AssertThat(view.Distance).IsLess(start);
        AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Screwdriver);
    }

    [TestCase]
    public async Task A_right_click_in_the_middle_of_a_hold_ends_it_and_keeps_the_progress()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var screw = Screws(runner)[0];
        var at = await ShowPart(runner, screw);
        AssertThat(at is not null).IsTrue();
        var view = Nodes.ScrewViewOf(screw);
        runner.SimulateMouseMove(at!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await Wait.Until(runner, () => view.State.Progress > 0, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to start turning");

        await RightClick(runner, at.Value);
        var kept = view.State.Progress;
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Hand);
        AssertThat(Nodes.Find<Screwdriver>(runner, "Screwdriver").Holding).IsNull();
        AssertThat(view.State.Progress).IsEqual(kept);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        AssertThat(view.State.Progress).IsEqual(kept);
    }

    [TestCase]
    public async Task While_the_menu_is_open_a_right_click_changes_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        try
        {
            await ChooseScrewdriver(runner);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(tree.Paused).IsTrue();

            await RightClick(runner, BenchPoints.EmptyBench);

            AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Screwdriver);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Esc_opens_and_closes_the_menu_and_leaves_the_tool_in_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        try
        {
            await ChooseScrewdriver(runner);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(tree.Paused).IsTrue();
            AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Screwdriver);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(tree.Paused).IsFalse();
            AssertThat(BarOf(runner).State.Selected).IsEqual(Tool.Screwdriver);
        }
        finally
        {
            tree.Paused = false;
        }
    }
}
