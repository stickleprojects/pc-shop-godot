using PcShop.Core;
using Xunit;

namespace PcShop.Core.Tests;

public class RayBoxTests
{
    private static readonly (double, double, double) Low = (-1, -1, -1);
    private static readonly (double, double, double) High = (1, 1, 1);

    [Fact]
    public void A_ray_aimed_at_the_box_hits_it()
    {
        Assert.True(RayBox.Hits(0, 0, -5, 0, 0, 1, Low, High));
    }

    [Fact]
    public void A_ray_starting_inside_the_box_hits_it()
    {
        Assert.True(RayBox.Hits(0, 0, 0, 1, 2, 3, Low, High));
    }

    [Fact]
    public void A_ray_pointing_away_from_the_box_misses_it()
    {
        Assert.False(RayBox.Hits(0, 0, -5, 0, 0, -1, Low, High));
    }

    [Fact]
    public void A_ray_passing_beside_the_box_misses_it()
    {
        Assert.False(RayBox.Hits(3, 0, -5, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(0, 3, -5, 0, 0, 1, Low, High));
    }

    [Fact]
    public void A_diagonal_ray_that_misses_the_corner_misses_the_box()
    {
        // Passes the x slab and the y slab in different spans that do not overlap.
        Assert.False(RayBox.Hits(-3, 4, 0, 1, -3, 0, Low, High));
    }

    [Fact]
    public void A_ray_along_a_face_is_decided_by_that_axis()
    {
        Assert.True(RayBox.Hits(0, 0, -5, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(0, 2, -5, 0, 0, 1, Low, High));
        Assert.False(RayBox.Hits(2, 0, -5, 0, 0, 1, Low, High));
    }
}
