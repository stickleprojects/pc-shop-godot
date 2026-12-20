using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>The frame-rate counter (playtest request): a label at the top right, on at the start, F3 hides and shows it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FpsViewTest
{
    // Chosen, not derived: the counter sits at the top right, so it is in the top share of the frame (and the right side, from the frame's far side)
    private const float TopPartToShare = 0.25f;

    // Pixel rounding: the counter's right edge may reach the frame's edge to within half a pixel.
    private const float PixelSlack = 0.5f;

    private static FpsView ViewOf(ISceneRunner runner) => Nodes.Find<FpsView>(runner, "Fps");

    [TestCase]
    public async Task The_counter_is_visible_at_the_top_right_and_reads_a_rate()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var view = ViewOf(runner);
        AssertThat(view.IsVisibleInTree()).IsTrue();
        var frame = view.GetViewport().GetVisibleRect().Size;
        var rect = view.GetGlobalRect();
        AssertThat(rect.End.X).IsLess(frame.X + PixelSlack);
        AssertThat(rect.Position.X).IsGreater(frame.X * TestFrames.Middle);
        AssertThat(rect.Position.Y).IsLess(frame.Y * TopPartToShare);
        AssertThat(rect.Intersects(HudOf(runner).Toolbar.GetGlobalRect())).IsFalse();

        // A window of frames renews the reading, which starts as the scene's placeholder.
        var placeholder = view.Text.Text;
        await Wait.Until(runner, () => view.Text.Text != placeholder, TestTimings.Beyond(FpsCounter.IntervalSeconds), "the counter's first reading");
        AssertThat(view.Text.Text).Contains(" fps ").Contains(" ms");
    }

    [TestCase]
    public async Task F3_hides_and_shows_the_counter()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var view = ViewOf(runner);

        runner.SimulateKeyPress(Key.F3);
        await runner.AwaitInputProcessed();
        AssertThat(view.IsVisibleInTree()).IsFalse();

        runner.SimulateKeyPress(Key.F3);
        await runner.AwaitInputProcessed();
        AssertThat(view.IsVisibleInTree()).IsTrue();
    }
}
