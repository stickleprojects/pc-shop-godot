using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>R7 (where it can be seen): at the whole-bench view, the dead card lying in the parts box is drawn: its area shows more than one colour, and the board's green among them. The frame goes to reports/frames/. A frame suite: it draws, so it runs only under make frames.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PartsBoxFramesTest
{
    // Chosen, not derived: the fewest board-coloured pixels in the card's area that show the board is drawn, not a stray pixel or two.
    private const int BoardPixels = 20;

    [TestCase]
    public async Task A_card_lying_in_the_box_is_drawn_with_the_boards_green()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        bench.Shop.Box.Put(Card.DeadVga);
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker to prime the card in the box");
        await ShowWholeBench(runner);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var frame = await Capture(runner);
        Save(frame, "parts_box_dead_card.png");

        var area = ScreenRect(CameraOf(runner), MeshBox(bench.BoxView.Cards[0]), TestFrames.Size);
        AssertThat(area.Size.X > 0 && area.Size.Y > 0).OverrideFailureMessage("the card in the box is not in frame").IsTrue();
        AssertThat(Colours(frame, area).Count).IsGreater(1);
        var green = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                green += c.G > c.R && c.G > c.B ? 1 : 0;
            }
        }

        AssertThat(green).OverrideFailureMessage("the card's board is not drawn in its green").IsGreater(BoardPixels);
    }
}
