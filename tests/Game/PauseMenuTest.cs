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
    private static PauseMenu MenuOf(ISceneRunner runner) => (PauseMenu)runner.FindChild("PauseMenu");

    private static Button ButtonOf(ISceneRunner runner, string name) => (Button)runner.FindChild(name);

    [TestCase]
    public async Task Esc_opens_the_menu_with_Resume_and_Quit_and_pauses()
    {
        var runner = ISceneRunner.Load(MainScene);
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
        var runner = ISceneRunner.Load(MainScene);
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
        var runner = ISceneRunner.Load(MainScene);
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
        var runner = ISceneRunner.Load(MainScene);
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
    public async Task While_the_menu_is_open_the_camera_ignores_the_mouse()
    {
        var runner = ISceneRunner.Load(MainScene);
        var tree = runner.Scene().GetTree();
        try
        {
            var yaw = BenchOf(runner).Turntable.Rotation.Y;
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await Drag(runner, MouseButton.Left, new Vector2(10, 10), new Vector2(110, 10));
            AssertThat(BenchOf(runner).Turntable.Rotation.Y).IsEqual(yaw);
        }
        finally
        {
            tree.Paused = false;
        }
    }
}
