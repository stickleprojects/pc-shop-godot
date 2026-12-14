using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class RayBoxTests
{
    // The box is centred on the origin and the same size on each axis: this far from the centre to each face.
    private const double HalfSize = 1;

    // Rays start short of the box along z, at some multiple of its half size.
    private const double StartBehind = HalfSize * 5;

    // A start well to the side of the box, and one just outside it: the nearest miss that is not on a face.
    private const double Beside = HalfSize * 3;
    private const double JustOutside = HalfSize * 2;

    // A ray from inside the box hits it whatever way it points; these are the y and z of a slanting direction.
    private const double SlantY = 2;
    private const double SlantZ = 3;

    // A start high above the box: going down and across, the ray passes the corner, not the box.
    private const double CornerHeight = HalfSize * 4;

    private static readonly (double, double, double) Low = (-HalfSize, -HalfSize, -HalfSize);
    private static readonly (double, double, double) High = (HalfSize, HalfSize, HalfSize);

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
