using System;
using System.Collections.Generic;
using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class OrbitViewTests
{
    private static ViewLimits Limits(double min, double max, double start, double zoomOut, double zoomIn) =>
        new(min, max, start, zoomOut, zoomIn);

    private static ViewLimits FromData(params object[] numbers)
    {
        var extras = new Dictionary<string, object?> { [ModelData.ViewClosedKey] = numbers };
        return ModelData.ParseView(extras).Value;
    }

    [Fact]
    public void Starts_at_the_model_start_elevation_square_on_and_between_the_zoom_limits()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        Assert.Equal(20, view.Elevation);
        Assert.Equal(0, view.Yaw);
        Assert.Equal(2, view.Distance, 6);
    }

    [Fact]
    public void Turn_adds_to_the_yaw_and_is_not_limited()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        view.Turn(100);
        view.Turn(-250);
        Assert.Equal(-150, view.Yaw);
    }

    [Fact]
    public void Tilt_stops_at_both_limits()
    {
        var view = new OrbitView(Limits(5, 50, 20, 4, 1));
        view.Tilt(1000);
        Assert.Equal(50, view.Elevation);
        view.Tilt(-1000);
        Assert.Equal(5, view.Elevation);
    }

    [Fact]
    public void Tilt_moves_by_the_amount_between_the_limits()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        view.Tilt(7.5);
        Assert.Equal(27.5, view.Elevation);
    }

    [Fact]
    public void Zoom_in_and_out_move_the_distance_and_stop_at_both_limits()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        view.Zoom(0.1);
        Assert.Equal(1.8, view.Distance, 6);
        view.Zoom(-0.1);
        Assert.Equal(1.98, view.Distance, 6);
        for (var i = 0; i < 100; i++)
        {
            view.Zoom(0.5);
        }

        Assert.Equal(1, view.Distance);
        for (var i = 0; i < 100; i++)
        {
            view.Zoom(-0.5);
        }

        Assert.Equal(4, view.Distance);
    }

    [Fact]
    public void LimitsFromData_the_clamp_follows_the_model_data()
    {
        var narrow = new OrbitView(FromData(0, 30, 10, 3, 1));
        narrow.Tilt(1000);
        Assert.Equal(30, narrow.Elevation);

        var wide = new OrbitView(FromData(0, 75, 10, 3, 1));
        wide.Tilt(1000);
        Assert.Equal(75, wide.Elevation);

        wide.Zoom(1000);
        Assert.Equal(1, wide.Distance);
    }

    [Fact]
    public void SetLimits_pulls_elevation_and_distance_inside_the_new_limits()
    {
        var view = new OrbitView(Limits(0, 60, 22, 4, 1));
        view.Tilt(1000);
        view.Zoom(-1000);
        view.SetLimits(Limits(0, 30, 10, 3, 1));
        Assert.Equal(30, view.Elevation);
        Assert.Equal(3, view.Distance);
        Assert.Equal(30, view.Limits.ElevationMax);
    }

    [Fact]
    public void Eye_is_in_front_and_above_at_the_distance()
    {
        var view = new OrbitView(Limits(0, 60, 30, 4, 1));
        var eye = view.EyeOffset();
        Assert.Equal(0, eye.X);
        Assert.Equal(view.Distance * 0.5, eye.Y, 6);
        Assert.Equal(view.Distance, eye.Length(), 6);
        Assert.True(eye.Z > 0);
    }

    [Fact]
    public void Eye_is_level_with_the_bench_at_zero_elevation()
    {
        var view = new OrbitView(Limits(0, 60, 0, 4, 1));
        var eye = view.EyeOffset();
        Assert.Equal(0, eye.Y, 6);
        Assert.Equal(view.Distance, eye.Z, 6);
    }

    [Fact]
    public void Constructor_and_setters_refuse_null_limits()
    {
        Assert.Throws<ArgumentNullException>(() => new OrbitView(null!));
        var view = new OrbitView(Limits(0, 60, 22, 4, 1));
        Assert.Throws<ArgumentNullException>(() => view.SetLimits(null!));
    }

    [Fact]
    public void Frame_wide_eases_out_to_the_zoom_limit_in_the_ease_time_and_frame_back_returns_to_where_it_was()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        Assert.Equal(2, view.Distance, 6);
        view.FrameWide();
        Assert.True(view.IsEasing);
        view.Advance(OrbitView.EaseSeconds / 2);
        Assert.InRange(view.Distance, 2.01, 3.99);
        view.Advance(OrbitView.EaseSeconds);
        Assert.Equal(4, view.Distance);
        Assert.False(view.IsEasing);
        view.FrameBack();
        Assert.True(view.IsEasing);
        view.Advance(OrbitView.EaseSeconds * 2);
        Assert.Equal(2, view.Distance, 6);
        Assert.False(view.IsEasing);
    }

    [Fact]
    public void The_players_zoom_ends_the_ease_and_then_frame_back_leaves_their_zoom_alone()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        view.FrameWide();
        view.Advance(OrbitView.EaseSeconds * 2);
        view.Zoom(0.25);
        Assert.Equal(3, view.Distance, 6);
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(1);
        Assert.Equal(3, view.Distance, 6);

        var other = new OrbitView(Limits(0, 50, 20, 4, 1));
        other.FrameWide();
        other.Advance(0.1);
        other.Zoom(0);
        Assert.False(other.IsEasing);
    }

    [Fact]
    public void Frame_back_without_a_frame_wide_does_nothing_and_new_limits_pull_the_ease_inside_them()
    {
        var view = new OrbitView(Limits(0, 50, 20, 4, 1));
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(1);
        Assert.Equal(2, view.Distance, 6);

        view.FrameWide();
        view.SetLimits(Limits(0, 50, 20, 3, 1));
        view.Advance(10);
        Assert.Equal(3, view.Distance, 6);
        view.Advance(0);
        view.FrameBack();
        view.SetLimits(Limits(0, 50, 20, 3, 2.5));
        view.Advance(10);
        Assert.Equal(2.5, view.Distance, 6);
    }

    // A drag of ten pixels each way is a handy size; the view starts well inside its limits so nothing clamps.
    private const float DragPixels = 10;
    private const double Epsilon = 1e-9;

    private static OrbitView Mid() => new(Limits(0, 60, 30, 4, 1));

    [Fact]
    public void No_button_held_a_drag_moves_nothing()
    {
        var view = Mid();
        Assert.False(view.Dragging);
        Assert.False(view.Drag(new Vector2(DragPixels, DragPixels)));
        Assert.Equal(0, view.Yaw);
        Assert.Equal(30, view.Elevation);
    }

    [Fact]
    public void A_left_drag_turns_by_its_sideways_pixels_and_tilts_by_its_vertical_pixels()
    {
        var view = Mid();
        view.Turning = true;
        Assert.True(view.Dragging);
        Assert.True(view.Drag(new Vector2(DragPixels, DragPixels)));
        Assert.Equal(DragPixels * OrbitView.DegreesPerPixelTurn, view.Yaw, Epsilon);
        Assert.Equal(30 + (DragPixels * OrbitView.DegreesPerPixelTilt), view.Elevation, Epsilon);
    }

    [Fact]
    public void A_right_drag_up_zooms_in_and_down_zooms_out_and_leaves_the_turn_alone()
    {
        var view = Mid();
        var start = view.Distance;
        view.Zooming = true;
        Assert.True(view.Dragging);
        Assert.True(view.Drag(new Vector2(DragPixels, -DragPixels)));
        Assert.True(view.Distance < start);
        Assert.Equal(0, view.Yaw);
        view.Drag(new Vector2(0, DragPixels * 2));
        Assert.True(view.Distance > start);
    }

    [Fact]
    public void With_both_buttons_held_the_left_one_wins()
    {
        var view = Mid();
        var start = view.Distance;
        view.Turning = true;
        view.Zooming = true;
        view.Drag(new Vector2(DragPixels, DragPixels));
        Assert.Equal(start, view.Distance);
        Assert.NotEqual(0, view.Yaw);
    }

    [Fact]
    public void Letting_go_of_both_buttons_ends_the_drag()
    {
        var view = Mid();
        view.Turning = true;
        view.Zooming = true;
        view.Turning = false;
        Assert.True(view.Dragging);
        view.Zooming = false;
        Assert.False(view.Dragging);
    }

    [Fact]
    public void A_zoom_step_moves_by_a_tenth_of_the_distance_in_or_out()
    {
        var view = Mid();
        var start = view.Distance;
        view.ZoomStep(zoomIn: true);
        Assert.Equal(start * (1 - OrbitView.ZoomPerStep), view.Distance, Epsilon);
        view.ZoomStep(zoomIn: false);
        Assert.Equal(start * (1 - OrbitView.ZoomPerStep) * (1 + OrbitView.ZoomPerStep), view.Distance, Epsilon);
    }
}
