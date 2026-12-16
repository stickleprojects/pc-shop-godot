using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>AC6: Esc opens a menu with Resume and Quit and pauses the game; Resume or Esc closes it; Quit asks the tree to quit.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PauseMenuTest
{
    // Chosen, not derived: how far the pointer is dragged while the menu is open, in pixels.
    private const float MenuDragPixels = 100;

    private static PauseMenu MenuOf(ISceneRunner runner) => Nodes.Find<PauseMenu>(runner, "PauseMenu");

    private static Button ButtonOf(ISceneRunner runner, string name) => Nodes.Find<Button>(runner, name);

    [TestCase]
    public async Task Esc_opens_the_menu_with_Resume_and_Quit_and_pauses()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            AssertThat(MenuOf(runner).IsOpen).IsFalse();
            AssertThat(tree.Paused).IsFalse();

            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();

            AssertThat(MenuOf(runner).IsOpen).IsTrue();
            AssertThat(tree.Paused).IsTrue();
            AssertThat(ButtonOf(runner, "Resume").Text).IsEqual("Resume");
            AssertThat(ButtonOf(runner, "Quit").Text).IsEqual("Quit");
            AssertThat(ButtonOf(runner, "Resume").IsVisibleInTree()).IsTrue();
            AssertThat(ButtonOf(runner, "Quit").IsVisibleInTree()).IsTrue();
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task A_second_Esc_closes_the_menu_and_unpauses()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();

            AssertThat(MenuOf(runner).IsOpen).IsFalse();
            AssertThat(ButtonOf(runner, "Resume").IsVisibleInTree()).IsFalse();
            AssertThat(tree.Paused).IsFalse();
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Resume_closes_the_menu_and_unpauses()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await Click(runner, ButtonOf(runner, "Resume"));

            AssertThat(MenuOf(runner).IsOpen).IsFalse();
            AssertThat(tree.Paused).IsFalse();
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Quit_asks_the_tree_to_quit()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            SceneTree? asked = null;
            MenuOf(runner).QuitGame = t => asked = t;
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await Click(runner, ButtonOf(runner, "Quit"));

            AssertThat(asked).IsEqual(tree);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Esc_leaves_the_tool_in_hand()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            await ChooseScrewdriver(runner);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(MenuOf(runner).IsOpen).IsTrue();
            AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(PcShop.Core.Tool.Screwdriver);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(MenuOf(runner).IsOpen).IsFalse();
            AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(PcShop.Core.Tool.Screwdriver);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task While_the_menu_is_open_the_camera_ignores_the_mouse()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            var yaw = BenchOf(runner).Turntable.Rotation.Y;
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench + new Vector2(MenuDragPixels, 0));
            AssertThat(BenchOf(runner).Turntable.Rotation.Y).IsEqual(yaw);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    private static async Task PressEsc(ISceneRunner runner)
    {
        runner.SimulateKeyPress(Key.Escape);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    // Lets this much game time of wall clock go by, with nothing to see happen: the paused game must not move in it.
    private static async Task PassTime(ISceneRunner runner, double seconds, string what)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Wait.Until(runner, () => clock.Elapsed.TotalSeconds >= seconds, TestTimings.Beyond(seconds), what);
    }

    [TestCase]
    public async Task Esc_during_the_start_up_delay_freezes_it_with_the_power_on_and_a_second_Esc_carries_on()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        try
        {
            // the click is made with the time held, so the delay cannot run out before the Esc; the time is let go once the game is paused
            bench.Power.SetProcess(false);
            await ClickPowerSwitch(runner);
            AssertThat(machine.IsStartingUp).IsTrue();
            await PressEsc(runner);
            bench.Power.SetProcess(true);
            AssertThat(tree.Paused).IsTrue();
            await PassTime(runner, machine.StartUpSeconds, "longer than the start-up delay, with the game paused");
            AssertThat(machine.IsPoweredOn).OverrideFailureMessage("still switched on").IsTrue();
            AssertThat(machine.IsStartingUp).OverrideFailureMessage("the delay is frozen").IsTrue();
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan is paused").IsFalse();
            AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep while paused").IsEqual(0);
            await PressEsc(runner);
            AssertThat(tree.Paused).IsFalse();
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan carries on").IsTrue();
            await WaitForChecks(runner);
            AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("the checks carry on and run").IsEqual(1);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task Esc_during_the_memory_count_freezes_the_text_and_a_second_Esc_carries_on_from_there()
    {
        using var runner = SceneRunners.Load(MainScene);
        var tree = runner.Scene().GetTree();
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        try
        {
            FitWorkingCard(bench.Shop.Machine);
            // the screen's clock is held at its start, so the count cannot move on before the Esc; it is let go once the game is paused
            bench.MonitorDisplay.SetProcess(false);
            await ClickPowerSwitch(runner);
            await WaitForChecks(runner);
            var frozen = bench.MonitorDisplay.Text;
            AssertThat(frozen.Length).OverrideFailureMessage("the count has started").IsGreater(0);
            AssertThat(frozen.EndsWith(post.Prompt, System.StringComparison.Ordinal)).IsFalse();
            await PressEsc(runner);
            bench.MonitorDisplay.SetProcess(true);
            AssertThat(tree.Paused).IsTrue();
            await PassTime(runner, post.LineSeconds, "a while of the game paused during the count");
            AssertThat(bench.MonitorDisplay.Text).OverrideFailureMessage("the text is frozen").IsEqual(frozen);
            AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
            AssertThat(bench.Sound.Fan.Playing).IsFalse();
            await PressEsc(runner);
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan carries on").IsTrue();
            await Wait.Until(runner, () => bench.MonitorDisplay.Text != frozen, TestTimings.Beyond(post.CountSeconds), "the count to carry on");
        }
        finally
        {
            tree.Paused = false;
        }
    }
}
