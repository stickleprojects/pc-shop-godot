using System;
using Godot;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class ScreenLayoutTests
{
    private static readonly Vector2 Cell = new(8, 14); // a character cell: tall and narrow, like a bitmap font's
    private static readonly Vector2 Landscape = new(4, 3); // a screen wider than it is high
    private static readonly Vector2 Portrait = new(3, 4);
    private const int Columns = 10;
    private const int Rows = 2;
    private const int ManyRows = 40;

    [Fact]
    public void A_wide_screen_takes_the_text_s_width_and_a_height_in_the_screen_s_shape()
    {
        var size = ScreenLayout.ViewportSize(Columns, Rows, Cell, Landscape);
        Assert.Equal((int)(Columns * Cell.X), size.X);
        Assert.Equal(size.X * Landscape.Y / Landscape.X, size.Y, 1.0);
    }

    [Fact]
    public void Many_rows_make_the_picture_taller_and_so_wider_to_keep_the_screen_s_shape()
    {
        var size = ScreenLayout.ViewportSize(Columns, ManyRows, Cell, Landscape);
        Assert.Equal((int)(ManyRows * Cell.Y), size.Y);
        Assert.True(size.X >= Columns * Cell.X);
        Assert.Equal(size.Y * Landscape.X / Landscape.Y, size.X, 1.0);
    }

    [Fact]
    public void A_tall_screen_is_taller_than_it_is_wide()
    {
        var size = ScreenLayout.ViewportSize(Columns, Rows, Cell, Portrait);
        Assert.True(size.Y > size.X);
    }

    [Theory]
    [InlineData(0, 1, 1, 1, 1, 1)]
    [InlineData(1, 0, 1, 1, 1, 1)]
    [InlineData(1, 1, 0, 1, 1, 1)]
    [InlineData(1, 1, 1, 0, 1, 1)]
    [InlineData(1, 1, 1, 1, 0, 1)]
    [InlineData(1, 1, 1, 1, 1, 0)]
    public void Nothing_may_have_no_size(int columns, int rows, float cellX, float cellY, float faceX, float faceY)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ScreenLayout.ViewportSize(columns, rows, new Vector2(cellX, cellY), new Vector2(faceX, faceY)));
    }
}
