using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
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
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        try
        {
            await ChooseScrewdriver(runner);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(MenuOf(runner).IsOpen).IsTrue();
            AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(PcShop.Core.Chassis.Tool.Screwdriver);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(MenuOf(runner).IsOpen).IsFalse();
            AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(PcShop.Core.Chassis.Tool.Screwdriver);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task While_the_menu_is_open_the_camera_ignores_the_mouse()
    {
        TestClock.AssertNormal();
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
        await Wait.ForGameSeconds(runner, seconds, what);
    }

    // Chosen, not derived: the share of the start-up delay that has gone by when Esc is pressed in the delay test.
    private const double DelayShareBeforeEsc = 0.4;

    [TestCase]
    public async Task Esc_during_the_start_up_delay_freezes_it_with_the_power_on_and_a_second_Esc_carries_on_with_only_the_rest()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        try
        {
            // the time is held, so that only what the test passes in counts: part of the delay, then Esc
            bench.Clock.SetProcess(false);
            await ClickPowerSwitch(runner);
            AssertThat(machine.IsStartingUp).IsTrue();
            var counted = machine.Chassis.Motherboard!.StartUpSeconds * DelayShareBeforeEsc;
            machine.Advance(counted);
            AssertThat(machine.IsStartingUp).OverrideFailureMessage("part of the delay is not all of it").IsTrue();
            await PressEsc(runner);
            bench.Clock.SetProcess(true);
            AssertThat(tree.Paused).IsTrue();
            await PassTime(runner, machine.Chassis.Motherboard!.StartUpSeconds, "longer than the start-up delay, with the game paused");
            AssertThat(machine.IsPoweredOn).OverrideFailureMessage("still switched on").IsTrue();
            AssertThat(machine.IsStartingUp).OverrideFailureMessage("the delay is frozen").IsTrue();
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan is paused").IsFalse();
            AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep while paused").IsEqual(0);

            // resumed with the time held again: the part already counted still counts, so the rest alone finishes the delay
            bench.Clock.SetProcess(false);
            await PressEsc(runner);
            AssertThat(tree.Paused).IsFalse();
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan carries on").IsTrue();
            AssertThat(machine.IsStartingUp).OverrideFailureMessage("the checks have not run before the rest is passed").IsTrue();
            machine.Advance(machine.Chassis.Motherboard!.StartUpSeconds - counted);
            AssertThat(machine.IsStartingUp).OverrideFailureMessage("the rest of the delay was enough").IsFalse();
            AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("the checks ran").IsEqual(1);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    // The memory count the screen shows, in KB, from its first line.
    private static int CountedKb(Bench bench)
    {
        var line = bench.MonitorDisplay.Text.Split('\n')[0];
        var pattern = bench.Shop.Data.Post.MemoryLine.Split(PcShop.Core.Bios.PostScreen.KbPlaceholder);
        return int.Parse(line[pattern[0].Length..^pattern[1].Length], System.Globalization.CultureInfo.InvariantCulture);
    }

    [TestCase]
    public async Task Esc_during_the_memory_count_freezes_the_count_and_a_second_Esc_carries_on_from_that_number()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        try
        {
            await FitWorkingCard(runner);
            await ClickPowerSwitch(runner);
            await WaitForChecks(runner);
            await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0 && CountedKb(bench) > 0, TestTimings.Beyond(post.CountSeconds), "the count to rise above 0");
            await PressEsc(runner);
            AssertThat(tree.Paused).IsTrue();
            var frozen = bench.MonitorDisplay.Text;
            var counted = CountedKb(bench);
            AssertThat(counted).OverrideFailureMessage("the count is above 0 when paused").IsGreater(0);
            await PassTime(runner, post.LineSeconds, "a while of the game paused during the count");
            AssertThat(bench.MonitorDisplay.Text).OverrideFailureMessage("the text is frozen").IsEqual(frozen);
            AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
            AssertThat(bench.Sound.Fan.Playing).IsFalse();
            await PressEsc(runner);
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan carries on").IsTrue();
            var lowest = int.MaxValue;
            await Wait.Until(
                runner,
                () =>
                {
                    lowest = System.Math.Min(lowest, CountedKb(bench));
                    return bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal);
                },
                TestTimings.Beyond(post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds)),
                "the POST screen to reach its prompt");
            AssertThat(lowest).OverrideFailureMessage($"the count went on from {counted} KB and never dropped below it").IsGreaterEqual(counted);
        }
        finally
        {
            tree.Paused = false;
        }
    }
}
