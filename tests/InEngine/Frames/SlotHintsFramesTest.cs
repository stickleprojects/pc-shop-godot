using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Change 0036, M4 (AC20): with a card in the hand at hint level 10, the edges inside the slots it can go in are drawn in the highlight colour: the frame differs from the same view with nothing in hand,
/// and the two go to reports/frames/ (slots_not_lit.png, slots_lit.png) for a person to look at. That the right slots are lit is core's (<c>HintsTests</c>) and the engine suite's (<c>HintsTest</c>).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class SlotHintsFramesTest
{
    // Chosen, not derived: the fewest pixels that must differ between the lit and the unlit frame for the edges to count as drawn.
    private const int FewestLitPixels = 40;

    // A non-text contrast (WCAG 2.x), like the hovered bin's border.
    private const double MinimumEdgeContrast = 3.0;

    private static readonly Place Graphics = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);

    [TestCase]
    public async Task A_card_in_the_hand_lights_the_edges_inside_the_slots_it_goes_in()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideMonitor(runner);
        await StartAt.PartsInBox(runner, Graphics);
        HideJobPanels(runner);
        var unlit = await Capture(runner);
        Save(unlit, "slots_not_lit.png");
        var bench = BenchOf(runner);
        AssertThat(bench.Cards.Carry.TryLiftFromBox(bench.Shop.Box.At(0).Unit)).IsNull();
        // the carried model is drawn out of the way, so that only the lit edges change the frame
        bench.CarriedCardOf(bench.Cards.Carry.Carried!.ModelId).Visible = false;
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var lit = await Capture(runner);
        Save(lit, "slots_lit.png");
        var differing = 0;
        for (var y = 0; y < lit.GetHeight(); y++)
        {
            for (var x = 0; x < lit.GetWidth(); x++)
            {
                if (lit.GetPixel(x, y) != unlit.GetPixel(x, y))
                {
                    differing++;
                }
            }
        }

        AssertThat(differing).OverrideFailureMessage($"only {differing} pixels changed: the slots are not lit").IsGreater(FewestLitPixels);
        // the lit edge is a non-text mark: the colour it is mostly drawn in must stand out from what it was drawn over by at least 3:1
        var drawnOver = new System.Collections.Generic.Dictionary<Color, System.Collections.Generic.List<Color>>();
        for (var y = 0; y < lit.GetHeight(); y++)
        {
            for (var x = 0; x < lit.GetWidth(); x++)
            {
                if (lit.GetPixel(x, y) != unlit.GetPixel(x, y))
                {
                    var edge = lit.GetPixel(x, y);
                    if (!drawnOver.TryGetValue(edge, out var under))
                    {
                        drawnOver[edge] = under = [];
                    }

                    under.Add(unlit.GetPixel(x, y));
                }
            }
        }

        var litColour = drawnOver.MaxBy(pair => pair.Value.Count);
        var contrast = litColour.Value.Average(under => Contrast(litColour.Key, under));
        AssertThat(contrast).OverrideFailureMessage($"the lit edge's colour {litColour.Key} is {contrast:F2}:1 against what it covers, under {MinimumEdgeContrast}:1").IsGreaterEqual(MinimumEdgeContrast);
    }
}
