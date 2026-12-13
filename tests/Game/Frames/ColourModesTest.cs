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
        var palette = await FrameIn(runner, ColourMode.Palette);
        var posterise = await FrameIn(runner, ColourMode.Posterise);
        var again = await FrameIn(runner, ColourMode.Palette);

        AssertThat(Convert.ToBase64String(palette.GetData())).IsNotEqual(Convert.ToBase64String(posterise.GetData()));
        AssertThat(Convert.ToBase64String(palette.GetData())).IsEqual(Convert.ToBase64String(again.GetData()));
    }
}
