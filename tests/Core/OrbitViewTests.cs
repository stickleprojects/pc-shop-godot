using System;
using System.Collections.Generic;
using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class OrbitViewTests
{
    // The limits most tests use: the elevation range, and the zoom-in and zoom-out limits.
    private const double MaxElevation = 50;
    private const double StartElevation = 20;
    private const double ZoomIn = 1;
    private const double ZoomOut = 4;

    // Shares of a usual limit, for limits that differ from the usual ones.
    private const double Taller = 1.2;
    private const double Wider = 1.5;
    private const double Narrower = 0.6;

    // The distance the eye starts at: between the zoom limits, at their geometric mean.
    private static readonly double StartDistance = Math.Sqrt(ZoomIn * ZoomOut);

    // A lowest elevation above 0, for the test that stops the tilt at both ends.
    private const double LowestElevation = 5;

    // Limits that differ from the usual ones: a taller range with another start, and a narrower and a wider range.
    private const double TallMax = MaxElevation * Taller;
    private const double OtherStart = StartElevation * Taller;
    private const double SlantedElevation = MaxElevation * 0.5;
    private const double NarrowMax = MaxElevation * Narrower;
    private const double WideMax = MaxElevation * Wider;
    private const double NarrowStart = NarrowMax * 0.5;
    private const double NarrowZoomOut = ZoomOut * Narrower;

    // A new zoom-in limit between the start distance and the narrow zoom-out limit, above where the ease back would
    // end: this share of the way from the one to the other.
    private const double NewZoomInShare = 0.5;
    private static readonly double NewZoomIn = StartDistance + ((NarrowZoomOut - StartDistance) * NewZoomInShare);

    // Turns, in degrees; the yaw is not limited, so a turn left past the start is allowed.
    private const double TurnRight = 100;
    private const double TurnLeft = 250;

    // Far more than any limit allows, so the movement is cut off at the limit.
    private const double Overshoot = 1000;

    // A tilt that stays between the limits, in degrees.
    private const double TiltBy = 7.5;

    // A zoom step, as a share of the distance: in by it, then back out by it.
    private const double ZoomStep = 0.1;

    // A zoom big enough that ManySteps of them reach a limit.
    private const double HardZoom = 0.5;
    private const int ManySteps = 100;

    // The eye's height is the distance times the sine of the elevation, which is given in degrees.
    private const double DegreesInHalfTurn = 180;

    // A point part-way through the ease, before it ends: the distance is then between the ease's two ends.
    private const double MidEase = 0.5;

    // How far inside the ease's two ends the distance must be part-way through: not yet at either.
    private const double EndMargin = 0.01;

    // A zoom, as a share of the distance, made after the ease has ended.
    private const double ZoomAfterEase = 0.25;

    // A time well past the end of an ease.
    private const double LongTime = OrbitView.EaseSeconds * TestValues.WellPast;

    private static ViewLimits Limits(double min, double max, double start, double zoomOut, double zoomIn) =>
        new(min, max, start, zoomOut, zoomIn);

    private static ViewLimits Standard() => Limits(0, MaxElevation, StartElevation, ZoomOut, ZoomIn);

    private static ViewLimits FromData(params object[] numbers)
    {
        var extras = new Dictionary<string, object?> { [ModelData.ViewClosedKey] = numbers };
        return ModelData.ParseView(extras).Value;
    }

    [Fact]
    public void Starts_at_the_model_start_elevation_square_on_and_between_the_zoom_limits()
    {
        var view = new OrbitView(Standard());
        Assert.Equal(StartElevation, view.Elevation);
        Assert.Equal(0, view.Yaw);
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);
    }

    [Fact]
    public void Turn_adds_to_the_yaw_and_is_not_limited()
    {
        var view = new OrbitView(Standard());
        view.Turn(TurnRight);
        view.Turn(-TurnLeft);
        Assert.Equal(TurnRight - TurnLeft, view.Yaw);
    }

    [Fact]
    public void Tilt_stops_at_both_limits()
    {
        var view = new OrbitView(Limits(LowestElevation, MaxElevation, StartElevation, ZoomOut, ZoomIn));
        view.Tilt(Overshoot);
        Assert.Equal(MaxElevation, view.Elevation);
        view.Tilt(-Overshoot);
        Assert.Equal(LowestElevation, view.Elevation);
    }

    [Fact]
    public void Tilt_moves_by_the_amount_between_the_limits()
    {
        var view = new OrbitView(Standard());
        view.Tilt(TiltBy);
        Assert.Equal(StartElevation + TiltBy, view.Elevation);
    }

    [Fact]
    public void Zoom_in_and_out_move_the_distance_and_stop_at_both_limits()
    {
        var view = new OrbitView(Standard());
        view.Zoom(ZoomStep);
        Assert.Equal(StartDistance * (1 - ZoomStep), view.Distance, TestValues.Precision);
        view.Zoom(-ZoomStep);
        Assert.Equal(StartDistance * (1 - ZoomStep) * (1 + ZoomStep), view.Distance, TestValues.Precision);
        for (var i = 0; i < ManySteps; i++)
        {
            view.Zoom(HardZoom);
        }

        Assert.Equal(ZoomIn, view.Distance);
        for (var i = 0; i < ManySteps; i++)
        {
            view.Zoom(-HardZoom);
        }

        Assert.Equal(ZoomOut, view.Distance);
    }

    [Fact]
    public void LimitsFromData_the_clamp_follows_the_model_data()
    {
        var narrow = new OrbitView(FromData(0, NarrowMax, NarrowStart, NarrowZoomOut, ZoomIn));
        narrow.Tilt(Overshoot);
        Assert.Equal(NarrowMax, narrow.Elevation);

        var wide = new OrbitView(FromData(0, WideMax, NarrowStart, NarrowZoomOut, ZoomIn));
        wide.Tilt(Overshoot);
        Assert.Equal(WideMax, wide.Elevation);

        wide.Zoom(Overshoot);
        Assert.Equal(ZoomIn, wide.Distance);
    }

    [Fact]
    public void SetLimits_pulls_elevation_and_distance_inside_the_new_limits()
    {
        var view = new OrbitView(Limits(0, TallMax, OtherStart, ZoomOut, ZoomIn));
        view.Tilt(Overshoot);
        view.Zoom(-Overshoot);
        view.SetLimits(Limits(0, NarrowMax, NarrowStart, NarrowZoomOut, ZoomIn));
        Assert.Equal(NarrowMax, view.Elevation);
        Assert.Equal(NarrowZoomOut, view.Distance);
        Assert.Equal(NarrowMax, view.Limits.ElevationMax);
    }

    [Fact]
    public void Eye_is_in_front_and_above_at_the_distance()
    {
        var view = new OrbitView(Limits(0, TallMax, SlantedElevation, ZoomOut, ZoomIn));
        var eye = view.EyeOffset();
        Assert.Equal(0, eye.X);
        Assert.Equal(view.Distance * Math.Sin(SlantedElevation * Math.PI / DegreesInHalfTurn), eye.Y, TestValues.Precision);
        Assert.Equal(view.Distance, eye.Length(), TestValues.Precision);
        Assert.True(eye.Z > 0);
    }

    [Fact]
    public void Eye_is_level_with_the_bench_at_zero_elevation()
    {
        var view = new OrbitView(Limits(0, TallMax, 0, ZoomOut, ZoomIn));
        var eye = view.EyeOffset();
        Assert.Equal(0, eye.Y, TestValues.TightPrecision);
        Assert.Equal(view.Distance, eye.Z, TestValues.TightPrecision);
    }

    [Fact]
    public void Constructor_and_setters_refuse_null_limits()
    {
        Assert.Throws<ArgumentNullException>(() => new OrbitView(null!));
        var view = new OrbitView(Limits(0, TallMax, OtherStart, ZoomOut, ZoomIn));
        Assert.Throws<ArgumentNullException>(() => view.SetLimits(null!));
    }

    [Fact]
    public void Frame_wide_eases_out_to_the_zoom_limit_in_the_ease_time_and_frame_back_returns_to_where_it_was()
    {
        var view = new OrbitView(Standard());
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);
        view.FrameWide();
        Assert.True(view.IsEasing);
        view.Advance(OrbitView.EaseSeconds * MidEase);
        Assert.InRange(view.Distance, StartDistance + EndMargin, ZoomOut - EndMargin);
        view.Advance(OrbitView.EaseSeconds);
        Assert.Equal(ZoomOut, view.Distance);
        Assert.False(view.IsEasing);
        view.FrameBack();
        Assert.True(view.IsEasing);
        view.Advance(LongTime);
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);
        Assert.False(view.IsEasing);
    }

    [Fact]
    public void The_players_zoom_ends_the_ease_and_then_frame_back_leaves_their_zoom_alone()
    {
        var view = new OrbitView(Standard());
        view.FrameWide();
        view.Advance(LongTime);
        view.Zoom(ZoomAfterEase);
        var zoomed = ZoomOut * (1 - ZoomAfterEase);
        Assert.Equal(zoomed, view.Distance, TestValues.Precision);
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(LongTime);
        Assert.Equal(zoomed, view.Distance, TestValues.Precision);

        var other = new OrbitView(Standard());
        other.FrameWide();
        other.Advance(OrbitView.EaseSeconds * MidEase);
        other.Zoom(0);
        Assert.False(other.IsEasing);
    }

    [Fact]
    public void Frame_back_without_a_frame_wide_does_nothing_and_new_limits_pull_the_ease_inside_them()
    {
        var view = new OrbitView(Standard());
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(LongTime);
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);

        view.FrameWide();
        view.SetLimits(Limits(0, MaxElevation, StartElevation, NarrowZoomOut, ZoomIn));
        view.Advance(LongTime);
        Assert.Equal(NarrowZoomOut, view.Distance, TestValues.Precision);
        view.Advance(0);
        view.FrameBack();
        view.SetLimits(Limits(0, MaxElevation, StartElevation, NarrowZoomOut, NewZoomIn));
        view.Advance(LongTime);
        Assert.Equal(NewZoomIn, view.Distance, TestValues.Precision);
    }

    // A pointer drag, in pixels, small enough that the view (which starts inside its limits) is not stopped by one.
    private const float DragPixels = 10;

    private static OrbitView Started() => new(Limits(0, MaxElevation, StartElevation, ZoomOut, ZoomIn));

    [Fact]
    public void No_button_held_a_drag_moves_nothing()
    {
        var view = Started();
        Assert.False(view.Dragging);
        Assert.False(view.Drag(new Vector2(DragPixels, DragPixels)));
        Assert.Equal(0, view.Yaw);
        Assert.Equal(StartElevation, view.Elevation);
    }

    [Fact]
    public void A_left_drag_turns_by_its_sideways_pixels_and_tilts_by_its_vertical_pixels()
    {
        var view = Started();
        view.Turning = true;
        Assert.True(view.Dragging);
        Assert.True(view.Drag(new Vector2(DragPixels, DragPixels)));
        Assert.Equal(DragPixels * OrbitView.DegreesPerPixelTurn, view.Yaw, TestValues.TightPrecision);
        Assert.Equal(StartElevation + (DragPixels * OrbitView.DegreesPerPixelTilt), view.Elevation, TestValues.TightPrecision);
    }

    [Fact]
    public void A_right_drag_up_zooms_in_and_down_zooms_out_and_leaves_the_turn_alone()
    {
        var view = Started();
        view.Zooming = true;
        Assert.True(view.Dragging);
        Assert.True(view.Drag(new Vector2(DragPixels, -DragPixels)));
        Assert.True(view.Distance < StartDistance);
        Assert.Equal(0, view.Yaw);
        Assert.True(view.Drag(new Vector2(0, DragPixels * DragPixels)));
        Assert.True(view.Distance > StartDistance);
    }

    [Fact]
    public void With_both_buttons_held_the_left_one_wins()
    {
        var view = Started();
        view.Turning = true;
        view.Zooming = true;
        view.Drag(new Vector2(DragPixels, DragPixels));
        Assert.Equal(StartDistance, view.Distance);
        Assert.NotEqual(0, view.Yaw);
    }

    [Fact]
    public void The_drag_ends_only_when_both_buttons_are_let_go()
    {
        var view = Started();
        view.Turning = true;
        view.Zooming = true;
        view.Turning = false;
        Assert.True(view.Dragging);
        view.Zooming = false;
        Assert.False(view.Dragging);
    }

    [Fact]
    public void A_zoom_step_moves_by_the_step_share_of_the_distance_in_or_out()
    {
        var view = Started();
        view.ZoomStep(zoomIn: true);
        Assert.Equal(StartDistance * (1 - OrbitView.ZoomPerStep), view.Distance, TestValues.TightPrecision);
        view.ZoomStep(zoomIn: false);
        Assert.Equal(StartDistance * (1 - OrbitView.ZoomPerStep) * (1 + OrbitView.ZoomPerStep), view.Distance, TestValues.TightPrecision);
    }
}
