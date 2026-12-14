using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC13 (the pixels): at 640x480 the hover label's glyphs are at least 8 px high and its text has a contrast of at least 4.5:1 against its background; the hovered part's pixels change when it is highlighted.</summary>
[TestSuite]
[RequireGodotRuntime]
public class LabelTest
{
    private const int MinimumGlyphHeight = 8;
    private const double MinimumContrast = 4.5;
    private const int GlyphCell = 8;
    private static readonly Vector2I FrameSize = new(640, 480);

    // WCAG relative luminance of an sRGB colour.
    private static double Relative(Color c)
    {
        static double Channel(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }

    private static Color Unpack(int packed) => new(((packed >> 16) & 255) / 255f, ((packed >> 8) & 255) / 255f, (packed & 255) / 255f);

    private static double Contrast(Color a, Color b)
    {
        var (hi, lo) = (Math.Max(Relative(a), Relative(b)), Math.Min(Relative(a), Relative(b)));
        return (hi + 0.05) / (lo + 0.05);
    }

    private static async Task<(Image Hovered, Image Plain, Vector2 At)> HoverFrames(ISceneRunner runner, string partName)
    {
        await runner.SimulateFrames(3);
        var part = runner.FindChild(partName);
        var picker = PickerOf(runner);
        var camera = CameraOf(runner);
        Vector2? at = null;
        foreach (var centre in TriangleCentres(part))
        {
            var p = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && p.X >= 0 && p.Y >= 0 && p.X < 640 && p.Y < 480 && picker.PickAt(p, out _) is { } found && (found == part || part.IsAncestorOf(found) || found.IsAncestorOf(part)))
            {
                at = p;
                break;
            }
        }

        AssertThat(at is not null).OverrideFailureMessage($"{partName} is not under the pointer").IsTrue();

        runner.SimulateMouseMove(new Vector2(4, 475));
        await runner.AwaitInputProcessed();
        var plain = await Capture(runner);
        runner.SimulateMouseMove(at!.Value);
        await runner.AwaitInputProcessed();
        var hovered = await Capture(runner);
        return (hovered, plain, at.Value);
    }

    [TestCase("reset_button", "Reset button")]
    [TestCase("bay_525_upper", "5.25-inch drive bay")]
    public async Task The_label_has_glyphs_of_at_least_8_px_and_a_contrast_of_at_least_4_5(string partName, string label)
    {
        var runner = ISceneRunner.Load(MainScene);
        var (hovered, _, _) = await HoverFrames(runner, partName);
        Save(hovered, $"label_{partName}.png");
        var hud = HudOf(runner);
        AssertThat(hud.LabelText.Text).IsEqual(label);

        var panel = hud.LabelPanel.GetGlobalRect();
        var text = hud.LabelText.GetGlobalRect();
        AssertThat(panel.Position.X >= 0 && panel.Position.Y >= 0 && panel.End.X <= FrameSize.X && panel.End.Y <= FrameSize.Y).OverrideFailureMessage("the label is not inside the frame").IsTrue();

        // The background is the colour the panel is mostly made of; the text colour is the one furthest from it.
        var counts = new Dictionary<int, int>();
        var inner = new Rect2I((int)text.Position.X, (int)text.Position.Y, (int)text.Size.X, (int)text.Size.Y);
        for (var y = inner.Position.Y; y < inner.End.Y; y++)
        {
            for (var x = inner.Position.X; x < inner.End.X; x++)
            {
                var key = Pack(hovered.GetPixel(x, y));
                counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
            }
        }

        var background = Unpack(counts.MaxBy(pair => pair.Value).Key);
        Color textColour = background;
        var furthest = 0.0;
        foreach (var key in counts.Keys)
        {
            var colour = Unpack(key);
            var contrast = Contrast(colour, background);
            if (contrast > furthest)
            {
                furthest = contrast;
                textColour = colour;
            }
        }

        AssertThat(furthest).OverrideFailureMessage($"label contrast {furthest:F2}:1 is below {MinimumContrast}:1").IsGreaterEqual(MinimumContrast);

        // The first glyph's cell: how many rows of it hold text-coloured pixels, first to last.
        var firstRow = int.MaxValue;
        var lastRow = int.MinValue;
        for (var y = inner.Position.Y; y < inner.End.Y; y++)
        {
            for (var x = inner.Position.X; x < inner.Position.X + GlyphCell; x++)
            {
                if (Pack(hovered.GetPixel(x, y)) == Pack(textColour))
                {
                    firstRow = Math.Min(firstRow, y);
                    lastRow = Math.Max(lastRow, y);
                }
            }
        }

        var height = lastRow - firstRow + 1;
        AssertThat(height).OverrideFailureMessage($"the first glyph is {height} px high, under {MinimumGlyphHeight}").IsGreaterEqual(MinimumGlyphHeight);
    }

    [TestCase("reset_button")]
    [TestCase("bay_525_upper")]
    public async Task The_hovered_part_looks_different_from_the_same_part_not_hovered(string partName)
    {
        var runner = ISceneRunner.Load(MainScene);
        var (hovered, plain, _) = await HoverFrames(runner, partName);
        Save(plain, $"label_{partName}_plain.png");
        var part = runner.FindChild(partName);
        var area = ScreenRect(CameraOf(runner), MeshBox(part), FrameSize);
        var panel = HudOf(runner).LabelPanel.GetGlobalRect();
        var changed = 0;
        var total = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                if (panel.Grow(2).HasPoint(new Vector2(x, y)))
                {
                    continue;
                }

                total++;
                var a = hovered.GetPixel(x, y);
                var b = plain.GetPixel(x, y);
                if (Math.Abs(a.R8 - b.R8) + Math.Abs(a.G8 - b.G8) + Math.Abs(a.B8 - b.B8) > 48)
                {
                    changed++;
                }
            }
        }

        AssertThat(total).IsGreater(0);
        AssertThat(changed).OverrideFailureMessage($"only {changed} of {total} pixels of {partName} changed when hovered").IsGreater(total / 2);
    }
}
