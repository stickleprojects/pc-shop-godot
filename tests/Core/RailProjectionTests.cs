using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class RailProjectionTests
{
    // A drag of ten pixels is a handy size, and a ruler 100 pixels long is 1000 pixels a metre: well above the floor.
    private const float DragPixels = 10;
    private const float LongRulerPixels = 100;

    // A ruler of one pixel is 10 pixels a metre: below the floor, so the floor applies.
    private const float ShortRulerPixels = 1;

    // The result is a double from float inputs: close to the precision of a float.
    private const double Epsilon = 1e-6;

    private static readonly Vector2 Origin = Vector2.Zero;

    [Fact]
    public void A_drag_along_the_ruler_moves_the_cover_by_its_pixels_over_the_pixels_a_metre()
    {
        var pixelsPerMetre = LongRulerPixels / RailProjection.RulerMetres;
        var metres = RailProjection.MetresAlong(new Vector2(DragPixels, 0), Origin, new Vector2(LongRulerPixels, 0));
        Assert.Equal(DragPixels / pixelsPerMetre, metres, Epsilon);
    }

    [Fact]
    public void A_drag_against_the_ruler_moves_the_cover_back()
    {
        var metres = RailProjection.MetresAlong(new Vector2(-DragPixels, 0), Origin, new Vector2(LongRulerPixels, 0));
        Assert.True(metres < 0);
    }

    [Fact]
    public void A_drag_across_the_ruler_does_not_move_the_cover()
    {
        var metres = RailProjection.MetresAlong(new Vector2(0, DragPixels), Origin, new Vector2(LongRulerPixels, 0));
        Assert.Equal(0, metres, Epsilon);
    }

    [Fact]
    public void The_ruler_may_run_any_way_on_the_screen()
    {
        var along = RailProjection.MetresAlong(new Vector2(0, DragPixels), Origin, new Vector2(0, LongRulerPixels));
        Assert.True(along > 0);
    }

    [Fact]
    public void A_ruler_that_is_end_on_gives_no_motion()
    {
        Assert.Equal(0, RailProjection.MetresAlong(new Vector2(DragPixels, DragPixels), Origin, Origin));
    }

    [Fact]
    public void A_short_ruler_does_not_make_the_cover_fly_because_the_pixels_a_metre_has_a_floor()
    {
        var metres = RailProjection.MetresAlong(new Vector2(DragPixels, 0), Origin, new Vector2(ShortRulerPixels, 0));
        Assert.Equal(DragPixels / RailProjection.MinPixelsPerMetre, metres, Epsilon);
    }
}
