using System;
using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class LookSettingsTests
{
    [Fact]
    public void Palette_mode_is_read()
    {
        var result = LookSettings.Parse("palette", 8);
        Assert.True(result.IsValid);
        Assert.Equal(ColourMode.Palette, result.Value.Mode);
        Assert.Equal(8, result.Value.PosteriseLevels);
    }

    [Fact]
    public void Posterise_mode_is_read()
    {
        Assert.Equal(ColourMode.Posterise, LookSettings.Parse("posterise", 4).Value.Mode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Palette")]
    [InlineData("sepia")]
    public void An_unknown_mode_is_refused_by_name(string? mode)
    {
        var result = LookSettings.Parse(mode, 8);
        Assert.False(result.IsValid);
        Assert.Contains(LookSettings.ModeSetting, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(257)]
    public void Levels_outside_the_range_are_refused_by_name(long levels)
    {
        var result = LookSettings.Parse("posterise", levels);
        Assert.False(result.IsValid);
        Assert.Contains(LookSettings.LevelsSetting, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(256)]
    public void The_ends_of_the_range_are_allowed(long levels)
    {
        Assert.True(LookSettings.Parse("posterise", levels).IsValid);
    }

    [Fact]
    public void The_mode_names_round_trip()
    {
        foreach (var mode in Enum.GetValues<ColourMode>())
        {
            Assert.Equal(mode, LookSettings.Parse(LookSettings.ModeName(mode), 8).Value.Mode);
        }
    }

    [Fact]
    public void A_mode_that_does_not_exist_has_no_name()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LookSettings.ModeName((ColourMode)99));
    }

    [Fact]
    public void The_smallest_window_is_the_frame_at_the_minimum_whole_multiple()
    {
        var frame = new Vector2I(640, 480);
        Assert.Equal(new Vector2I(frame.X * LookSettings.MinimumScale, frame.Y * LookSettings.MinimumScale), LookSettings.MinimumWindowSize(frame));
    }
}
