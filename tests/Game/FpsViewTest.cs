using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>The frame-rate counter (playtest request): a label at the top right, on at the start, F3 hides and shows it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FpsViewTest
{
    private static FpsView ViewOf(ISceneRunner runner) => (FpsView)runner.FindChild("Fps");

    [TestCase]
    public async Task The_counter_is_visible_at_the_top_right_and_reads_a_rate()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var view = ViewOf(runner);
        AssertThat(view.IsVisibleInTree()).IsTrue();
        var frame = view.GetViewport().GetVisibleRect().Size;
        var rect = view.GetGlobalRect();
        AssertThat(rect.End.X).IsLess(frame.X + 0.5f);
        AssertThat(rect.Position.X).IsGreater(frame.X / 2);
        AssertThat(rect.Position.Y).IsLess(frame.Y / 4);
        AssertThat(rect.Intersects(HudOf(runner).Toolbar.GetGlobalRect())).IsFalse();

        // Half a second of frames renews the reading.
        await runner.AwaitMillis(700);
        AssertThat(view.Text.Text).Contains(" fps ").Contains(" ms");
        AssertThat(view.Text.Text).IsNotEqual("0 fps 0.0 ms");
    }

    [TestCase]
    public async Task F3_hides_and_shows_the_counter()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var view = ViewOf(runner);

        runner.SimulateKeyPress(Key.F3);
        await runner.AwaitInputProcessed();
        AssertThat(view.IsVisibleInTree()).IsFalse();

        runner.SimulateKeyPress(Key.F3);
        await runner.AwaitInputProcessed();
        AssertThat(view.IsVisibleInTree()).IsTrue();
    }
}
