using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC8 and AC9: the frame has only palette colours, or only a few levels a channel, by one setting; and both frames are kept for the product owner to compare.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ColourModesTest
{
    private string _originalMode = string.Empty;

    [BeforeTest]
    public void Remember() => _originalMode = (string)ProjectSettings.GetSetting(LookSettings.ModeSetting);

    [AfterTest]
    public void Restore() => ProjectSettings.SetSetting(LookSettings.ModeSetting, _originalMode);

    private static async Task<Image> FrameIn(ISceneRunner runner, ColourMode mode)
    {
        ProjectSettings.SetSetting(LookSettings.ModeSetting, LookSettings.ModeName(mode));
        ((PcShop.Game.RetroLook)runner.FindChild("RetroLook")).Apply();
        return await Capture(runner);
    }

    [TestCase]
    public async Task Palette_mode_leaves_at_most_256_colours_all_from_the_table()
    {
        var runner = ISceneRunner.Load(MainScene);
        var frame = await FrameIn(runner, ColourMode.Palette);
        Save(frame, "closed_case_palette.png");
        var palette = LoadPalette();

        var colours = Colours(frame);
        AssertThat(colours.Count).IsLessEqual(Palette.MaxColours);
        AssertThat(colours.Count).IsGreater(5);
        foreach (var packed in colours)
        {
            var (r, g, b) = ((byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
            AssertThat(palette.Contains(r, g, b)).OverrideFailureMessage($"colour {r},{g},{b} is not in the palette").IsTrue();
        }
    }

    [TestCase]
    public async Task Posterise_mode_leaves_at_most_the_set_number_of_levels_a_channel()
    {
        var runner = ISceneRunner.Load(MainScene);
        var levels = (int)(long)ProjectSettings.GetSetting(LookSettings.LevelsSetting);
        var frame = await FrameIn(runner, ColourMode.Posterise);
        Save(frame, "closed_case_posterise.png");

        var perChannel = new[] { new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };
        foreach (var packed in Colours(frame))
        {
            perChannel[0].Add((packed >> 16) & 0xFF);
            perChannel[1].Add((packed >> 8) & 0xFF);
            perChannel[2].Add(packed & 0xFF);
        }

        foreach (var set in perChannel)
        {
            AssertThat(set.Count).IsLessEqual(levels);
            AssertThat(set.Count).IsGreater(1);
        }
    }

    [TestCase]
    public async Task One_setting_switches_the_same_frame_between_the_modes()
    {
        var runner = ISceneRunner.Load(MainScene);
        // The frame-rate reading changes from frame to frame, so it stays out of a byte-for-byte comparison.
        ((Control)runner.FindChild("Fps")).Visible = false;
        var palette = await FrameIn(runner, ColourMode.Palette);
        var posterise = await FrameIn(runner, ColourMode.Posterise);
        var again = await FrameIn(runner, ColourMode.Palette);

        AssertThat(Convert.ToBase64String(palette.GetData())).IsNotEqual(Convert.ToBase64String(posterise.GetData()));
        AssertThat(Convert.ToBase64String(palette.GetData())).IsEqual(Convert.ToBase64String(again.GetData()));
    }

    // Rectangles (in the 640x480 frame at the start view) on the surfaces that fill the screen:
    // the backdrop, the bench and the top of the case.
    private static readonly (string Name, Rect2I Area)[] Surfaces =
    {
        ("backdrop", new Rect2I(10, 20, 100, 100)),
        ("bench", new Rect2I(20, 360, 100, 60)),
        ("case top", new Rect2I(275, 185, 30, 20)),
    };

    private const double HueTolerance = 30.0;
    private const float ColourfulEnough = 0.1f;

    // The colour in the middle of an area: the median of each channel.
    private static Color Typical(Image frame, Rect2I area)
    {
        var channels = new[] { new List<int>(), new List<int>(), new List<int>() };
        for (var y = area.Position.Y; y < area.End.Y; y++)
        {
            for (var x = area.Position.X; x < area.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                channels[0].Add(c.R8);
                channels[1].Add(c.G8);
                channels[2].Add(c.B8);
            }
        }

        foreach (var list in channels)
        {
            list.Sort();
        }

        return Color.Color8((byte)channels[0][channels[0].Count / 2], (byte)channels[1][channels[1].Count / 2], (byte)channels[2][channels[2].Count / 2]);
    }

    private static double HueDifference(Color a, Color b)
    {
        var difference = Math.Abs(a.H - b.H) * 360.0;
        return Math.Min(difference, 360.0 - difference);
    }

    [TestCase]
    public async Task Each_surface_keeps_roughly_its_hue_in_both_modes()
    {
        var runner = ISceneRunner.Load(MainScene);
        var palette = await FrameIn(runner, ColourMode.Palette);
        var posterise = await FrameIn(runner, ColourMode.Posterise);
        foreach (var (name, area) in Surfaces)
        {
            var inPalette = Typical(palette, area);
            var inPosterise = Typical(posterise, area);
            AssertThat(inPalette.S).OverrideFailureMessage($"{name} is not coloured in palette mode ({inPalette})").IsGreater(ColourfulEnough);
            AssertThat(inPosterise.S).OverrideFailureMessage($"{name} is not coloured in posterise mode ({inPosterise})").IsGreater(ColourfulEnough);
            var difference = HueDifference(inPalette, inPosterise);
            AssertThat(difference).OverrideFailureMessage($"{name}: hue {inPalette.H * 360:0} in palette mode but {inPosterise.H * 360:0} in posterise mode").IsLess(HueTolerance);
        }
    }
}
