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
}
