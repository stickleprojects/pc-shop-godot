using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC12 (R6), in the real window: the game opens it at the size and place <see cref="WindowFit.Opening"/> decides, once a run. A frame suite: a headless run has no window to open.</summary>
[TestSuite]
[RequireGodotRuntime]
public class OpeningWindowTest
{
    // Chosen, not derived: a size and place the game never opens at on the frame suites' display.
    private static readonly Vector2I OtherSize = new(1000, 750);
    private static readonly Vector2I OtherPlace = new(40, 30);

    // Chosen, not derived: frames for the window system to apply a change nobody should have made, before the window is read.
    private const int SettleFrames = 10;

    private static Window GameWindowNow() => ((SceneTree)Engine.GetMainLoop()).Root;

    // Puts the window at a size and place that the game's opening must change, or must leave alone.
    private static async Task PutElsewhere()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = GameWindowNow();
        window.Size = OtherSize;
        window.Position = OtherPlace;
        await Wait.Until(runner, () => IsAt(OtherPlace, OtherSize), TestTimings.Slack, "the window to go elsewhere");
    }

    // Asked of the window system, not of what the game last set.
    private static bool IsAt(Vector2I place, Vector2I size) =>
        DisplayServer.WindowGetSize() == size && DisplayServer.WindowGetPosition() == place;

    [TestCase]
    public async Task The_game_opens_the_window_at_the_size_and_place_that_fit_the_screen()
    {
        await PutElsewhere();
        var usable = DisplayServer.ScreenGetUsableRect(GameWindowNow().CurrentScreen);
        // the frame suites' display has no window manager, so no title bar is reported
        var expected = WindowFit.Opening(usable, default, TestFrames.Size);
        AssertThat(expected.Size).OverrideFailureMessage($"the display's usable area, {usable}, has no room for the opening size (run `make frames`: it starts a 2048x1536 display)").IsEqual(WindowFit.OpeningSize(TestFrames.Size));

        GameWindow.OpenOnNextLoad();
        using var runner = SceneRunners.Load(MainScene);
        await Wait.Until(runner, () => IsAt(expected.Position, expected.Size), TestTimings.Slack, $"the window to open at {expected}");
    }

    [TestCase]
    public async Task A_scene_loaded_later_in_the_run_leaves_the_window_as_the_player_has_it()
    {
        await PutElsewhere();
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(SettleFrames);
        AssertThat(DisplayServer.WindowGetSize()).IsEqual(OtherSize);
        AssertThat(DisplayServer.WindowGetPosition()).IsEqual(OtherPlace);
    }
}
