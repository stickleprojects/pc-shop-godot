using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC13 (the pixels): at 640x480 the hover label's glyphs are at least 8 px high and its text has a contrast of at least 4.5:1 against its background; the hovered part's pixels change when it is highlighted.</summary>
[TestSuite]
[RequireGodotRuntime]
public class LabelTest
{
    // The least contrast WCAG 2 asks of normal text (level AA).
    private const double MinimumContrast = 4.5;

    // WCAG 2's sRGB to linear light: channel values up to the threshold are on a straight line of this slope, the
    // rest on a power curve with this offset and exponent.
    private const double LinearThreshold = 0.03928;
    private const double LinearSlope = 12.92;
    private const double CurveOffset = 0.055;
    private const double CurveExponent = 2.4;

    // WCAG 2's allowance for ambient light, added to both luminances of a contrast ratio.
    private const double AmbientLight = 0.05;

    // Chosen, not derived: pixels round the label panel also left out of the highlight check, for its border.
    private const float PanelMargin = 2;

    // Chosen, not derived: how much the three channels together (each 0 to 255) must change for a pixel to count as
    // changed by the highlight, rather than nudged by a colour step.
    private const int HighlightChange = 48;

    // WCAG relative luminance of an sRGB colour.
    private static double Relative(Color c)
    {
        static double Channel(double v) => v <= LinearThreshold ? v / LinearSlope : Math.Pow((v + CurveOffset) / (1 + CurveOffset), CurveExponent);
        return (RedWeight * Channel(c.R)) + (GreenWeight * Channel(c.G)) + (BlueWeight * Channel(c.B));
    }

    private static double Contrast(Color a, Color b)
    {
        var (hi, lo) = (Math.Max(Relative(a), Relative(b)), Math.Min(Relative(a), Relative(b)));
        return (hi + AmbientLight) / (lo + AmbientLight);
    }

    private static async Task<(Image Hovered, Image Plain, Vector2 At)> HoverFrames(ISceneRunner runner, string partName, bool fromAbove = false)
    {
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        if (fromAbove)
        {
            // the highest eye at the widest zoom: the frame then shows the far edge of the world beyond the bench
            var view = CameraOf(runner).View ?? throw new InvalidOperationException("the camera has no view yet");
            view.Tilt(view.Limits.ElevationMax);
            await ZoomOutFully(runner);
            runner.SimulateMouseButtonRelease(MouseButton.WheelDown);
            await runner.AwaitInputProcessed();
        }

        var part = Nodes.Find<Node3D>(runner, partName);
        var picker = PickerOf(runner);
        var camera = CameraOf(runner);
        Vector2? at = null;
        foreach (var centre in TriangleCentres(part))
        {
            var p = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && p.X >= 0 && p.Y >= 0 && p.X < TestFrames.Width && p.Y < TestFrames.Height
                && picker.PickAt(p, out _) is { } found && (found == part || part.IsAncestorOf(found) || found.IsAncestorOf(part)))
            {
                at = p;
                break;
            }
        }

        var point = at ?? throw new InvalidOperationException($"{partName} is not under the pointer");
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var plain = await Capture(runner);
        runner.SimulateMouseMove(point);
        await runner.AwaitInputProcessed();
        var hovered = await Capture(runner);
        return (hovered, plain, point);
    }

    [TestCase("reset_button", "Reset button")]
    [TestCase("bay_525_upper", "Blank 5.25-inch cover")]
    public async Task The_label_has_glyphs_of_at_least_8_px_and_a_contrast_of_at_least_4_5(string partName, string label)
    {
        using var runner = SceneRunners.Load(MainScene);
        var (hovered, _, _) = await HoverFrames(runner, partName);
        Save(hovered, $"label_{partName}.png");
        var hud = HudOf(runner);
        AssertThat(hud.LabelText.Text).IsEqual(label);

        var panel = hud.LabelPanel.GetGlobalRect();
        var text = hud.LabelText.GetGlobalRect();
        AssertThat(panel.Position.X >= 0 && panel.Position.Y >= 0 && panel.End.X <= TestFrames.Width && panel.End.Y <= TestFrames.Height).OverrideFailureMessage("the label is not inside the frame").IsTrue();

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

        // The first glyph's cell, as wide as the label font draws it: how many rows of it hold text-coloured pixels, first to last.
        var glyphWidth = (int)hud.LabelText.GetThemeFont("font").GetCharSize(hud.LabelText.Text[0], hud.LabelText.GetThemeFontSize("font_size")).X;
        var firstRow = int.MaxValue;
        var lastRow = int.MinValue;
        for (var y = inner.Position.Y; y < inner.End.Y; y++)
        {
            for (var x = inner.Position.X; x < inner.Position.X + glyphWidth; x++)
            {
                if (Pack(hovered.GetPixel(x, y)) == Pack(textColour))
                {
                    firstRow = Math.Min(firstRow, y);
                    lastRow = Math.Max(lastRow, y);
                }
            }
        }

        var height = lastRow - firstRow + 1;
        AssertThat(height).OverrideFailureMessage($"the first glyph is {height} px high, under {Tolerances.MinGlyphHeight}").IsGreaterEqual(Tolerances.MinGlyphHeight);
    }

    [TestCase("reset_button")]
    [TestCase("bay_525_upper")]
    public async Task The_hovered_part_looks_different_from_the_same_part_not_hovered(string partName)
    {
        using var runner = SceneRunners.Load(MainScene);
        var (hovered, plain, _) = await HoverFrames(runner, partName);
        Save(plain, $"label_{partName}_plain.png");
        var part = Nodes.Find<Node3D>(runner, partName);
        var area = ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size);
        var panel = HudOf(runner).LabelPanel.GetGlobalRect().Grow(PanelMargin);
        var changed = 0;
        var total = 0;
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                if (panel.HasPoint(new Vector2(x, y)))
                {
                    continue;
                }

                total++;
                var a = hovered.GetPixel(x, y);
                var b = plain.GetPixel(x, y);
                if (Math.Abs(a.R8 - b.R8) + Math.Abs(a.G8 - b.G8) + Math.Abs(a.B8 - b.B8) > HighlightChange)
                {
                    changed++;
                }
            }
        }

        AssertThat(total).IsGreater(0);
        AssertThat(changed).OverrideFailureMessage($"only {changed} of {total} pixels of {partName} changed when hovered").IsGreater((int)(total * TestFrames.Middle));
    }

    // Playtest 15 Dec 2026: from high up, the edges of the desk against the empty world beyond it turned yellow whenever a part was hovered.
    [TestCase("bay_525_upper")]
    public async Task Hovering_a_part_changes_no_pixel_far_from_it(string partName)
    {
        using var runner = SceneRunners.Load(MainScene);
        var (hovered, plain, _) = await HoverFrames(runner, partName, fromAbove: true);
        var part = Nodes.Find<Node3D>(runner, partName);
        var near = ScreenRect(CameraOf(runner), MeshBox(part), TestFrames.Size).Grow((int)PanelMargin);
        var panel = HudOf(runner).LabelPanel.GetGlobalRect().Grow(PanelMargin);
        // the counter of frames per second changes by itself
        var counter = Nodes.Find<FpsView>(runner, "Fps").GetGlobalRect().Grow(PanelMargin);
        var stray = 0;
        for (var y = 0; y < TestFrames.Height; y++)
        {
            for (var x = 0; x < TestFrames.Width; x++)
            {
                if (near.HasPoint(new Vector2I(x, y)) || panel.HasPoint(new Vector2(x, y)) || counter.HasPoint(new Vector2(x, y)))
                {
                    continue;
                }

                var a = hovered.GetPixel(x, y);
                var b = plain.GetPixel(x, y);
                if (Math.Abs(a.R8 - b.R8) + Math.Abs(a.G8 - b.G8) + Math.Abs(a.B8 - b.B8) > HighlightChange)
                {
                    stray++;
                }
            }
        }

        AssertThat(stray).OverrideFailureMessage($"{stray} pixels away from {partName} changed when it was hovered").IsEqual(0);
    }
}
