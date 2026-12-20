using System;
using System.IO;
using System.Text;
using PcShop.Core.Config;
using Xunit;

namespace PcShop.Core.Tests;

public class PaletteTests
{
    // The colours Small lists (black and orange), and the orange's channels: a colour one step off it is not in the palette.
    private const int ColoursInSmall = 2;
    private const byte OrangeRed = 255;
    private const byte OrangeGreen = 128;
    private const byte OrangeBlue = 1;

    // The number of values a channel holds, so a count of colours past it spills into the next channel.
    private const int ChannelValues = byte.MaxValue + 1;

    private static readonly string Small =
        $"GIMP Palette\nName: Test\nColumns: 4\n#\n  0   0   0\tblack\n{OrangeRed} {OrangeGreen} {OrangeBlue}\torange\r\n";

    [Fact]
    public void Colours_are_read_and_the_header_is_skipped()
    {
        var palette = Palette.Parse(Small).Value;
        Assert.Equal(ColoursInSmall, palette.Colours.Count);
        Assert.True(palette.Contains(OrangeRed, OrangeGreen, OrangeBlue));
        Assert.True(palette.Contains(0, 0, 0));
        Assert.False(palette.Contains(OrangeRed, OrangeGreen, OrangeBlue + 1));
    }

    [Fact]
    public void An_empty_palette_is_refused()
    {
        var result = Palette.Parse("GIMP Palette\n#\n");
        Assert.False(result.IsValid);
        Assert.Contains("no colours", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_channel_above_the_largest_value_is_refused_with_its_line()
    {
        var result = Palette.Parse($"0 0 {ChannelValues} bad");
        Assert.False(result.IsValid);
        Assert.Contains($"0 0 {ChannelValues} bad", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_with_a_non_number_among_the_colour_is_refused()
    {
        Assert.False(Palette.Parse("1 x 3").IsValid);
    }

    [Fact]
    public void More_colours_than_the_maximum_are_refused()
    {
        var text = new StringBuilder();
        for (var n = 0; n <= Palette.MaxColours; n++)
        {
            text.Append(n % ChannelValues).Append(' ').Append(n / ChannelValues).Append(" 0\n");
        }

        Assert.False(Palette.Parse(text.ToString()).IsValid);
    }

    [Fact]
    public void Parse_needs_text()
    {
        Assert.Throws<ArgumentNullException>(() => Palette.Parse(null!));
    }

    [Fact]
    public void The_shipped_palette_is_a_full_set_of_distinct_colours()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        var palette = Palette.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "src/Game/assets/palette/palette.gpl"))).Value;
        Assert.Equal(Palette.MaxColours, palette.Colours.Count);
        Assert.Equal(Palette.MaxColours, new System.Collections.Generic.HashSet<(byte, byte, byte)>(palette.Colours).Count);
    }
}
