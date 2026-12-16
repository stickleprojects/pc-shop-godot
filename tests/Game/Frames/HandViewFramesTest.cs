using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// AC17 (the picture, opened by the test, not yet by a click): a held card is drawn large over a softly blurred bench, in a 640x480 viewport of its own,
/// every colour of the frame in the palette, with a dark edge round it. A frame suite: it draws, so it runs only under make frames.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandViewFramesTest
{
    // Chosen, not derived: the fewest board-coloured pixels in the card's area that show the board is drawn, not a stray pixel or two.
    private const int BoardPixels = 200;

    // Chosen, not derived: the fewest extra near-black pixels the part's outline adds to its area, so a drawn edge, not a stray pixel, passes.
    private const int OutlinePixels = 100;

    // Chosen, not derived: the least share of the frame the held card covers for it to count as drawn large (on the bench it covers far less).
    private const double LargeShare = 0.1;

    // The share of the card's area, taken from each side, that is the card's middle: the bench's blur must not reach it.
    private const double MiddleInset = 0.3;

    // Chosen, not derived: the background must keep at most this share of the fine detail it has unblurred.
    private const double BlurredDetailShare = 0.7;

    // Chosen, not derived: how far round the card's area, in pixels, is left out of the background's detail, where its outline and shadow are.
    private const int CardMargin = 8;

    // The card on the rest place, its model as a part: the part held in these tests.
    private static Node3D CardOf(ISceneRunner runner) => BenchOf(runner).RestCard;

    private static async Task<(Image Frame, Rect2I Card)> HoldCard(ISceneRunner runner, string name)
    {
        var hand = HandViewOf(runner);
        hand.Open(CardOf(runner));
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var frame = await Capture(runner);
        Save(frame, name);
        return (frame, ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size));
    }

    // How much the pixels change from one to the next, along rows and columns, outside the card: the fine detail of the background.
    private static double Detail(Image frame, Rect2I card)
    {
        var around = card.Grow(CardMargin);
        var total = 0.0;
        for (var y = 0; y < TestFrames.Height - 1; y++)
        {
            for (var x = 0; x < TestFrames.Width - 1; x++)
            {
                if (around.HasPoint(new Vector2I(x, y)))
                {
                    continue;
                }

                var here = Luminance(frame.GetPixel(x, y));
                total += System.Math.Abs(here - Luminance(frame.GetPixel(x + 1, y))) + System.Math.Abs(here - Luminance(frame.GetPixel(x, y + 1)));
            }
        }

        return total;
    }

    private static int NearBlack(Image frame, Rect2I area) =>
        Enumerable.Range(area.Position.Y, area.Size.Y).Sum(y => Enumerable.Range(area.Position.X, area.Size.X).Count(x => IsNearBlack(frame.GetPixel(x, y))));

    [TestCase]
    public async Task A_held_card_is_drawn_large_in_a_640x480_viewport_with_every_colour_in_the_palette()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        BenchOf(runner).Shop.Box.Put(PcShop.Core.Card.DeadVga);
        var (frame, card) = await HoldCard(runner, "hand_view.png");
        var hand = HandViewOf(runner);

        AssertThat(hand.Viewport.Size).IsEqual(TestFrames.Size);
        AssertThat(card.Size.X * card.Size.Y).OverrideFailureMessage("the held card is not drawn large").IsGreater((int)(TestFrames.Width * TestFrames.Height * LargeShare));
        var palette = LoadPalette();
        var stray = Colours(frame).Select(Unpack).Where(c => !palette.Contains((byte)c.R8, (byte)c.G8, (byte)c.B8)).ToList();
        AssertThat(stray.Count).OverrideFailureMessage($"{stray.Count} colours of the frame are not in the palette").IsEqual(0);
        var green = 0;
        for (var y = card.Position.Y; y < card.End.Y; y++)
        {
            for (var x = card.Position.X; x < card.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                green += c.G > c.R && c.G > c.B ? 1 : 0;
            }
        }

        AssertThat(green).OverrideFailureMessage("the card's board is not drawn in its green").IsGreater(BoardPixels);
    }

    [TestCase]
    public async Task A_held_card_has_a_dark_edge_round_it()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var (withEdge, card) = await HoldCard(runner, "hand_view_edges_on.png");
        Nodes.Find<Outlines>(HandViewOf(runner).Viewport, "PartOutlines").SetVisible(false);
        var without = await Capture(runner);
        Save(without, "hand_view_edges_off.png");

        AssertThat(NearBlack(withEdge, card) - NearBlack(without, card)).OverrideFailureMessage("the held card has no dark edge").IsGreater(OutlinePixels);
    }

    [TestCase]
    public async Task The_bench_behind_a_held_card_is_blurred_and_the_card_is_not()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        // the HUD's lettering is sharp text, which would swamp the bench's own detail
        HudOf(runner).Visible = false;
        var (blurred, card) = await HoldCard(runner, "hand_view_blur_on.png");
        HandViewOf(runner).Blurred = false;
        var sharp = await Capture(runner);
        Save(sharp, "hand_view_blur_off.png");

        AssertThat(Differing(blurred, sharp, Inset(card, MiddleInset))).OverrideFailureMessage("the blur reaches the card").IsEqual(0);
        var detail = Detail(blurred, card);
        var unblurred = Detail(sharp, card);
        AssertThat(detail).OverrideFailureMessage($"the background keeps {detail:0} of its {unblurred:0} detail").IsLess(unblurred * BlurredDetailShare);
    }
}
