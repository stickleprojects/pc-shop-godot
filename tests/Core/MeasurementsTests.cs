using System;
using Godot;
using PcShop.Core.Checks;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The measurements a slot type names, and where each one lies in a part whose slot is turned.</summary>
public class MeasurementsTests
{
    private const float Wide = 3;
    private const float Deep = 5;
    private const float Long = 7;
    private const double Tolerance = 1e-6;
    private const float QuarterTurn = MathF.PI / 2;
    private const float EighthTurn = MathF.PI / 4;

    // The places of the axes in a part's size.
    private const int AxisX = 0;
    private const int AxisY = 1;
    private const int AxisZ = 2;

    // A turn of 45 degrees about +Y makes the slot's x axis half in the part's x and half in its z.
    private static readonly Basis EighthTurnAboutY = new(Vector3.Up, EighthTurn);

    [Fact]
    public void Each_measurement_is_one_axis_of_the_size()
    {
        var size = new Vector3(Wide, Deep, Long);
        Assert.Equal(Wide, Measurements.Of(size, Measurements.Width));
        Assert.Equal(Deep, Measurements.Of(size, Measurements.Reach));
        Assert.Equal(Long, Measurements.Of(size, Measurements.Length));
        Assert.All(Measurements.Names, name => Assert.True(Measurements.Exists(name)));
        Assert.False(Measurements.Exists("height"));
        Assert.Throws<ArgumentOutOfRangeException>(() => Measurements.Of(size, "height"));
    }

    [Theory]
    [InlineData(Measurements.Width, AxisX)]
    [InlineData(Measurements.Reach, AxisY)]
    [InlineData(Measurements.Length, AxisZ)]
    public void A_slot_that_is_not_turned_keeps_each_measurement_on_its_own_axis(string name, int axis)
    {
        Assert.Equal((axis, 1.0), Measurements.AlongPart(Basis.Identity, name));
    }

    [Fact]
    public void A_slot_turned_a_quarter_about_x_swaps_its_reach_and_length_in_the_part()
    {
        var quarter = new Basis(Vector3.Right, QuarterTurn);
        Assert.Equal(AxisX, Measurements.AlongPart(quarter, Measurements.Width).Axis);
        Assert.Equal(AxisZ, Measurements.AlongPart(quarter, Measurements.Reach).Axis);
        Assert.Equal(AxisY, Measurements.AlongPart(quarter, Measurements.Length).Axis);
    }

    [Fact]
    public void A_slot_turned_off_the_axes_gives_the_nearest_axis_and_the_share_along_it()
    {
        var (axis, share) = Measurements.AlongPart(EighthTurnAboutY, Measurements.Width);
        Assert.Contains(axis, new[] { AxisX, AxisZ });
        Assert.Equal(Math.Cos(EighthTurn), share, Tolerance);
    }
}
