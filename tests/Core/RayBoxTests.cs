using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class RayBoxTests
{
    // The box runs from -1 to 1 on each axis. Rays start 5 short of it, along z.
    private const double StartBehind = 5;

    // A start 3 to the side, or 2 off the middle, is outside the box; 2 is the nearest miss that is not on a face.
    private const double Beside = 3;
    private const double JustOutside = 2;

    // A ray from inside the box hits it whatever way it points; these are some other directions' y and z.
    private const double SlantY = 2;
    private const double SlantZ = 3;

    // Starting up at 4 and 3 to the side, going down at a slope of 3 to 1: it passes the corner, not the box.
    private const double CornerHeight = 4;

    private static readonly (double, double, double) Low = (-1, -1, -1);
    private static readonly (double, double, double) High = (1, 1, 1);

    [Fact]
    public void A_ray_aimed_at_the_box_hits_it()
    {
        Assert.True(RayBox.Hits(0, 0, -StartBehind, 0, 0, 1, Low, High));
    }

    [Fact]
    public void A_ray_starting_inside_the_box_hits_it()
    {
        Assert.True(RayBox.Hits(0, 0, 0, 1, SlantY, SlantZ, Low, High));
    }

    [Fact]
    public void A_ray_pointing_away_from_the_box_misses_it()
    {
        Assert.False(RayBox.Hits(0, 0, -StartBehind, 0, 0, -1, Low, High));
    }

    [Fact]
    public void A_ray_passing_beside_the_box_misses_it()
    {
        Assert.False(RayBox.Hits(Beside, 0, -StartBehind, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(0, Beside, -StartBehind, 0, 0, 1, Low, High));
    }

    [Fact]
    public void A_diagonal_ray_that_misses_the_corner_misses_the_box()
    {
        // Passes the x slab and the y slab in different spans that do not overlap.
        Assert.False(RayBox.Hits(-Beside, CornerHeight, 0, 1, -Beside, 0, Low, High));
    }

    [Fact]
    public void A_ray_along_a_face_is_decided_by_that_axis()
    {
        Assert.True(RayBox.Hits(0, 0, -StartBehind, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(0, JustOutside, -StartBehind, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(JustOutside, 0, -StartBehind, 0, 0, 1, Low, High));
    }
}
