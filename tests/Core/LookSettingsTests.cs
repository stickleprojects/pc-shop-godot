using System;
using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class LookSettingsTests
{
    // A frame the game is drawn at, in pixels.
    private static readonly Vector2I Frame = new(640, 480);

    // A number of colour levels inside the allowed range, and another one.
    private const long Levels = 8;
    private const long FewerLevels = 4;

    // A value no ColourMode has.
    private const int NoSuchMode = 99;

    [Fact]
    public void Palette_mode_is_read()
    {
        var result = LookSettings.Parse("palette", Levels);
        Assert.True(result.IsValid);
        Assert.Equal(ColourMode.Palette, result.Value.Mode);
        Assert.Equal(Levels, result.Value.PosteriseLevels);
    }

    [Fact]
    public void Posterise_mode_is_read()
    {
        Assert.Equal(ColourMode.Posterise, LookSettings.Parse("posterise", FewerLevels).Value.Mode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Palette")]
    [InlineData("sepia")]
    public void An_unknown_mode_is_refused_by_name(string? mode)
    {
        var result = LookSettings.Parse(mode, Levels);
        Assert.False(result.IsValid);
        Assert.Contains(LookSettings.ModeSetting, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LookSettings.MinLevels - 1)]
    [InlineData(0)]
    [InlineData(-LookSettings.MinLevels)]
    [InlineData(LookSettings.MaxLevels + 1)]
    public void Levels_outside_the_range_are_refused_by_name(long levels)
    {
        var result = LookSettings.Parse("posterise", levels);
        Assert.False(result.IsValid);
        Assert.Contains(LookSettings.LevelsSetting, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LookSettings.MinLevels)]
    [InlineData(LookSettings.MaxLevels)]
    public void The_ends_of_the_range_are_allowed(long levels)
    {
        Assert.True(LookSettings.Parse("posterise", levels).IsValid);
    }

    [Fact]
    public void The_mode_names_round_trip()
    {
        foreach (var mode in Enum.GetValues<ColourMode>())
        {
            Assert.Equal(mode, LookSettings.Parse(LookSettings.ModeName(mode), Levels).Value.Mode);
        }
    }

    [Fact]
    public void A_mode_that_does_not_exist_has_no_name()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LookSettings.ModeName((ColourMode)NoSuchMode));
    }

    [Fact]
    public void The_smallest_window_is_the_frame_at_the_minimum_whole_multiple()
    {
        Assert.Equal(new Vector2I(Frame.X * LookSettings.MinimumScale, Frame.Y * LookSettings.MinimumScale), LookSettings.MinimumWindowSize(Frame));
    }
}
