using System;
using System.IO;
using System.Text;
using Xunit;

namespace PcShop.Core.Tests;

public class PaletteTests
{
    private const string Small = "GIMP Palette\nName: Test\nColumns: 4\n#\n  0   0   0\tblack\n255 128   1\torange\r\n";

    [Fact]
    public void Colours_are_read_and_the_header_is_skipped()
    {
        var palette = Palette.Parse(Small).Value;
        Assert.Equal(2, palette.Colours.Count);
        Assert.True(palette.Contains(255, 128, 1));
        Assert.True(palette.Contains(0, 0, 0));
        Assert.False(palette.Contains(255, 128, 2));
    }

    [Fact]
    public void An_empty_palette_is_refused()
    {
        var result = Palette.Parse("GIMP Palette\n#\n");
        Assert.False(result.IsValid);
        Assert.Contains("no colours", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_channel_above_255_is_refused_with_its_line()
    {
        var result = Palette.Parse("0 0 300 bad");
        Assert.False(result.IsValid);
        Assert.Contains("0 0 300 bad", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_with_a_non_number_among_the_colour_is_refused()
    {
        Assert.False(Palette.Parse("1 x 3").IsValid);
    }

    [Fact]
    public void More_than_256_colours_are_refused()
    {
        var text = new StringBuilder();
        for (var n = 0; n <= Palette.MaxColours; n++)
        {
            text.Append(n % 256).Append(' ').Append(n / 256).Append(" 0\n");
        }

        Assert.False(Palette.Parse(text.ToString()).IsValid);
    }

    [Fact]
    public void Parse_needs_text()
    {
        Assert.Throws<ArgumentNullException>(() => Palette.Parse(null!));
    }

    [Fact]
    public void The_shipped_palette_is_256_distinct_colours()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        var palette = Palette.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "assets/palette/palette.gpl"))).Value;
        Assert.Equal(Palette.MaxColours, palette.Colours.Count);
        Assert.Equal(Palette.MaxColours, new System.Collections.Generic.HashSet<(byte, byte, byte)>(palette.Colours).Count);
    }
}
