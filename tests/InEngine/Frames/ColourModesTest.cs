using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Config;
using PcShop.Game.Display;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC8 and AC9: the frame has only palette colours, or only a few levels a channel, by one setting; and both frames are kept for the product owner to compare.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ColourModesTest
{
    // Chosen, not derived: how far, in degrees round the colour wheel, a surface's hue may move between the modes:
    // the palette's nearest colour may lean towards a neighbouring hue, never to another colour.
    private const double HueTolerance = 30.0;

    // Chosen, not derived: the least saturation for a surface to count as coloured rather than grey.
    private const float ColourfulEnough = 0.1f;

    // Chosen, not derived: rectangles (in the frame at the start view) on the surfaces that fill the screen: the
    // backdrop, the bench and the top of the case.
    private static readonly (string Name, Rect2I Area)[] Surfaces =
    {
        ("backdrop", new Rect2I(10, 20, 100, 100)),
        ("bench", new Rect2I(20, 360, 100, 60)),
        ("case top", new Rect2I(275, 185, 30, 20)),
    };

    private string _originalMode = string.Empty;

    [BeforeTest]
    public void Remember() => _originalMode = (string)ProjectSettings.GetSetting(LookSettings.ModeSetting);

    [AfterTest]
    public void Restore() => ProjectSettings.SetSetting(LookSettings.ModeSetting, _originalMode);

    private static async Task<Image> FrameIn(ISceneRunner runner, ColourMode mode)
    {
        ProjectSettings.SetSetting(LookSettings.ModeSetting, LookSettings.ModeName(mode));
        Nodes.Find<RetroLook>(runner, "RetroLook").Apply();
        return await Capture(runner);
    }

    [TestCase]
    public async Task Palette_mode_leaves_at_most_256_colours_all_from_the_table()
    {
        using var runner = SceneRunners.Load(MainScene);
        var frame = await FrameIn(runner, ColourMode.Palette);
        Save(frame, "closed_case_palette.png");
        var palette = LoadPalette();

        var colours = Colours(frame);
        AssertThat(colours.Count).IsLessEqual(Palette.MaxColours);
        AssertThat(colours.Count).IsGreater(FewestSceneColours);
        foreach (var packed in colours)
        {
            var colour = Unpack(packed);
            var (r, g, b) = ((byte)colour.R8, (byte)colour.G8, (byte)colour.B8);
            AssertThat(palette.Contains(r, g, b)).OverrideFailureMessage($"colour {r},{g},{b} is not in the palette").IsTrue();
        }
    }

    [TestCase]
    public async Task Posterise_mode_leaves_at_most_the_set_number_of_levels_a_channel()
    {
        using var runner = SceneRunners.Load(MainScene);
        var levels = (int)(long)ProjectSettings.GetSetting(LookSettings.LevelsSetting);
        var frame = await FrameIn(runner, ColourMode.Posterise);
        Save(frame, "closed_case_posterise.png");

        var (reds, greens, blues) = (new HashSet<int>(), new HashSet<int>(), new HashSet<int>());
        foreach (var colour in Colours(frame).Select(Unpack))
        {
            reds.Add(colour.R8);
            greens.Add(colour.G8);
            blues.Add(colour.B8);
        }

        foreach (var set in new[] { reds, greens, blues })
        {
            AssertThat(set.Count).IsLessEqual(levels);
            AssertThat(set.Count).IsGreater(1);
        }
    }

    [TestCase]
    public async Task One_setting_switches_the_same_frame_between_the_modes()
    {
        using var runner = SceneRunners.Load(MainScene);
        // The frame-rate reading changes from frame to frame, so it stays out of a byte-for-byte comparison.
        Nodes.Find<FpsView>(runner, "Fps").Visible = false;
        var palette = await FrameIn(runner, ColourMode.Palette);
        var posterise = await FrameIn(runner, ColourMode.Posterise);
        var again = await FrameIn(runner, ColourMode.Palette);

        AssertThat(Convert.ToBase64String(palette.GetData())).IsNotEqual(Convert.ToBase64String(posterise.GetData()));
        AssertThat(Convert.ToBase64String(palette.GetData())).IsEqual(Convert.ToBase64String(again.GetData()));
    }

    // The colour in the middle of an area: the median of each channel.
    private static Color Typical(Image frame, Rect2I area)
    {
        var (reds, greens, blues) = (new List<int>(), new List<int>(), new List<int>());
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                reds.Add(c.R8);
                greens.Add(c.G8);
                blues.Add(c.B8);
            }
        }

        static byte Median(List<int> values)
        {
            values.Sort();
            return (byte)values[(int)(values.Count * TestFrames.Middle)];
        }

        return Color.Color8(Median(reds), Median(greens), Median(blues));
    }

    // How far apart two hues are, in degrees the short way round the colour wheel.
    private static double HueDifference(Color a, Color b)
    {
        var difference = Math.Abs(a.H - b.H) * CircleDegrees;
        return Math.Min(difference, CircleDegrees - difference);
    }

    [TestCase]
    public async Task Each_surface_keeps_roughly_its_hue_in_both_modes()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        var palette = await FrameIn(runner, ColourMode.Palette);
        var posterise = await FrameIn(runner, ColourMode.Posterise);
        foreach (var (name, area) in Surfaces)
        {
            var inPalette = Typical(palette, area);
            var inPosterise = Typical(posterise, area);
            AssertThat(inPalette.S).OverrideFailureMessage($"{name} is not coloured in palette mode ({inPalette})").IsGreater(ColourfulEnough);
            AssertThat(inPosterise.S).OverrideFailureMessage($"{name} is not coloured in posterise mode ({inPosterise})").IsGreater(ColourfulEnough);
            var difference = HueDifference(inPalette, inPosterise);
            AssertThat(difference).OverrideFailureMessage($"{name}: hue {inPalette.H * CircleDegrees:0} in palette mode but {inPosterise.H * CircleDegrees:0} in posterise mode").IsLess(HueTolerance);
        }
    }
}
