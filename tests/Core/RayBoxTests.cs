using Godot;
using PcShop.Controller;
using Xunit;

namespace PcShop.Core.Tests;

public class RayBoxTests
{
    // The box is centred on the origin, with this half size on every axis.
    private const float BoxHalf = 1;

    // Distances from the centre that are outside the box, as multiples of its half size so they stay outside if it
    // changes: the nearest miss off a face, a start further to the side, and where the rays start behind it.
    private const float JustOutside = BoxHalf * 2;
    private const float Aside = BoxHalf * 3;
    private const float Back = BoxHalf * 5;

    // A slanted ray from the centre, and a diagonal one that passes the x slab and the y slab in spans that do not overlap.
    private static readonly Vector3 Slanted = new(1, 2, 3);
    private static readonly Vector3 CornerOrigin = new(-3, 4, 0);
    private static readonly Vector3 CornerDirection = new(1, -3, 0);

    private static readonly Vector3 BoxCorner = new(BoxHalf, BoxHalf, BoxHalf);
    private static readonly Aabb Box = new(-BoxCorner, BoxCorner + BoxCorner);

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

    // Distances along a ray: the ray starts at the origin and runs along +z, its direction not one unit long, so the
    // distance in direction lengths differs from the distance in metres.
    private const float DirectionLength = 2;
    private const float HitAt = 6;
    private const double Scale = 1000;

    // The distance is computed in float and then divided by the scale: it matches the expected one to that precision.
    private const double DistanceEpsilon = 1e-9;

    [Fact]
    public void The_distance_to_a_hit_is_in_direction_lengths_with_the_scale_taken_out()
    {
        var distance = RayBox.Distance(Vector3.Zero, new Vector3(0, 0, DirectionLength), new Vector3(0, 0, HitAt), Scale);
        Assert.Equal(HitAt / DirectionLength / Scale, distance!.Value, DistanceEpsilon);
    }

    [Fact]
    public void A_direction_with_no_length_has_no_distance_instead_of_dividing_by_zero()
    {
        Assert.Null(RayBox.Distance(Vector3.Zero, Vector3.Zero, new Vector3(0, 0, HitAt), Scale));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void A_scale_that_is_not_positive_has_no_distance(double scale)
    {
        Assert.Null(RayBox.Distance(Vector3.Zero, Vector3.Back, new Vector3(0, 0, HitAt), scale));
    }

    [Fact]
    public void The_nearer_of_no_distance_yet_and_a_new_one_is_the_new_one()
    {
        Assert.Equal(HitAt, RayBox.Nearer(null, HitAt));
    }

    [Fact]
    public void The_nearer_keeps_the_smaller_distance_whichever_order_they_come()
    {
        Assert.Equal(DirectionLength, RayBox.Nearer(DirectionLength, HitAt));
        Assert.Equal(DirectionLength, RayBox.Nearer(HitAt, DirectionLength));
        Assert.Equal(HitAt, RayBox.Nearer(HitAt, HitAt));
    }
}
