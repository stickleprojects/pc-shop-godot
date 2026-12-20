using Godot;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class LabelPlacementTests
{
    private static readonly Vector2 Frame = TestValues.FrameSize;
    private static readonly Vector2 Label = new(100, 20);

    // How near the pointer is to an edge of the frame, too near for the label to fit beside it.
    private const float NearEdge = 5;

    // A label too big for the frame, as a share of it, so it fits on neither side of the pointer.
    private const float Oversize = 2;

    // A pointer well inside the frame, with room for the label on both axes.
    private static readonly Vector2 Middle = new(200, 200);

    [Fact]
    public void The_label_sits_below_and_right_of_the_pointer_when_it_fits()
    {
        Assert.Equal(Middle + LabelPlacement.Offset, LabelPlacement.Place(Middle, Label, Frame));
    }

    [Fact]
    public void The_label_flips_to_the_left_of_the_pointer_at_the_right_edge()
    {
        var cursor = new Vector2(Frame.X - NearEdge, Middle.Y);
        var at = LabelPlacement.Place(cursor, Label, Frame);
        Assert.Equal(cursor.X - LabelPlacement.Offset.X - Label.X, at.X);
        Assert.Equal(cursor.Y + LabelPlacement.Offset.Y, at.Y);
    }

    [Fact]
    public void The_label_flips_above_the_pointer_at_the_bottom_edge()
    {
        var cursor = new Vector2(Middle.X, Frame.Y - NearEdge);
        var at = LabelPlacement.Place(cursor, Label, Frame);
        Assert.Equal(cursor.Y - LabelPlacement.Offset.Y - Label.Y, at.Y);
        Assert.Equal(cursor.X + LabelPlacement.Offset.X, at.X);
    }

    [Fact]
    public void A_label_that_cannot_fit_either_way_is_held_at_the_frames_corner()
    {
        var huge = Frame * Oversize;
        Assert.Equal(Vector2.Zero, LabelPlacement.Place(Middle, huge, Frame));
    }

    [Fact]
    public void A_label_that_just_fits_stays_on_the_pointers_far_side()
    {
        var cursor = Frame - LabelPlacement.Offset - Label;
        Assert.Equal(cursor + LabelPlacement.Offset, LabelPlacement.Place(cursor, Label, Frame));
    }
}
