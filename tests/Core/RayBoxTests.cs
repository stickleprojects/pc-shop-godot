using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class RayBoxTests
{
    // The box spans -1 to 1 on every axis; rays start well outside it, or beside it by Aside.
    private const float Half = 1;
    private const float Back = 5;
    private const float Aside = 3;
    private const float JustOutside = 2;

    // A slanted ray from the centre, and a diagonal one that passes the x slab and the y slab in spans that do not overlap.
    private static readonly Vector3 Slanted = new(1, 2, 3);
    private static readonly Vector3 CornerOrigin = new(-3, 4, 0);
    private static readonly Vector3 CornerDirection = new(1, -3, 0);

    private static readonly Aabb Box = new(new Vector3(-Half, -Half, -Half), new Vector3(Half, Half, Half) * JustOutside);

    // A ray along +z from (x, y, -Back): it meets the box when x and y are inside it.
    private static bool ShotAlongZ(float x, float y) => RayBox.Hits(new Vector3(x, y, -Back), Vector3.Back, Box);

    [Fact]
    public void A_ray_aimed_at_the_box_hits_it()
    {
        Assert.True(ShotAlongZ(0, 0));
    }

    [Fact]
    public void A_ray_starting_inside_the_box_hits_it()
    {
        Assert.True(RayBox.Hits(Vector3.Zero, Slanted, Box));
    }

    [Fact]
    public void A_ray_pointing_away_from_the_box_misses_it()
    {
        Assert.False(RayBox.Hits(new Vector3(0, 0, -Back), Vector3.Forward, Box));
    }

    [Fact]
    public void A_ray_passing_beside_the_box_misses_it()
    {
        Assert.False(ShotAlongZ(Aside, 0));
        Assert.False(ShotAlongZ(0, Aside));
    }

    [Fact]
    public void A_diagonal_ray_that_misses_the_corner_misses_the_box()
    {
        // Passes the x slab and the y slab in different spans that do not overlap.
        Assert.False(RayBox.Hits(CornerOrigin, CornerDirection, Box));
    }

    [Fact]
    public void A_ray_along_a_face_is_decided_by_that_axis()
    {
        Assert.True(ShotAlongZ(0, 0));
        Assert.False(ShotAlongZ(0, JustOutside));
        Assert.False(ShotAlongZ(JustOutside, 0));
    }
}
