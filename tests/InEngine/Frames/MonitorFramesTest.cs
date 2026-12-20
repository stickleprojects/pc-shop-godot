using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC10 (the pixels): once a working card has booted the machine, the monitor's screen in the frame holds more than one colour and its text has glyphs at least 8 px tall at 640x480. Measured properties only, no reference image.</summary>
[TestSuite]
[RequireGodotRuntime]
public class MonitorFramesTest
{
    [TestCase]
    public async Task The_booted_screen_has_more_than_one_colour_and_legible_glyphs_at_640x480()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        HideJobPanels(runner);
        FitWorkingCard(bench.Shop.Machine);
        bench.Power.Toggle();
        FinishStartUp(bench.Shop.Machine);
        var post = bench.Shop.Data.Post;
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal), TestTimings.Beyond(post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds)), "the POST screen to reach its prompt");
        var frame = await Capture(runner);
        Save(frame, "monitor.png");
        var area = ScreenRect(CameraOf(runner), MeshBox(bench.MonitorDisplay.Screen!), TestFrames.Size);
        AssertThat(area.Size.X > 0 && area.Size.Y > 0).OverrideFailureMessage("the monitor's screen is not in the frame").IsTrue();
        AssertThat(Colours(frame, area).Count).OverrideFailureMessage("the screen is a single colour").IsGreater(1);
        var text = MeasureText(frame, area);
        AssertThat(text.Contrast).OverrideFailureMessage($"the screen's text has a contrast of {text.Contrast:F2}:1, under {MinimumTextContrast}:1").IsGreaterEqual(MinimumTextContrast);
        AssertThat(text.TallestGlyph).OverrideFailureMessage($"the tallest glyph is {text.TallestGlyph} px high in a screen {area}").IsGreaterEqual(Tolerances.MinGlyphHeight);
    }
}
