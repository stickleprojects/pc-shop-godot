using Godot;
using PcShop.Controller;
using Xunit;

namespace PcShop.Core.Tests;

public class RailProjectionTests
{
    // The drag is any size: what a drag moves the cover is computed from it.
    private const float DragPixels = 10;

    // How far each ruler is from the point where the pixels a metre meets its floor.
    private const double FloorMargin = 2;

    // A ruler whose pixels a metre is above the floor, so the ruler decides the scale.
    private const float LongRulerPixels = (float)(RailProjection.MinPixelsPerMetre * RailProjection.RulerMetres * FloorMargin);

    // A ruler whose pixels a metre is below the floor, so the floor decides the scale.
    private const float ShortRulerPixels = (float)(RailProjection.MinPixelsPerMetre * RailProjection.RulerMetres / FloorMargin);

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
