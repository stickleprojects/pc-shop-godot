using System;
using System.Collections.Generic;
using Xunit;

namespace PcShop.Core.Tests;

public class OrbitViewTests
{
    // The limits most tests use: the model's elevation range and zoom limits, and the distance they start the eye at.
    private const double MaxElevation = 50;
    private const double StartElevation = 20;
    private const double ZoomOut = 4;
    private const double StartDistance = 2;

    // A lowest elevation above 0, for the test that stops the tilt at both ends.
    private const double LowestElevation = 5;

    // Limits that differ from the usual ones: a taller range with another start, and a narrower and a wider range.
    private const double TallMax = 60;
    private const double OtherStart = 22;
    private const double ThirtyDegrees = 30;
    private const double NarrowMax = 30;
    private const double WideMax = 75;
    private const double NarrowStart = 10;
    private const double NarrowZoomOut = 3;

    // A new zoom-in limit, above the distance the eye is at.
    private const double NewZoomIn = 2.5;

    // Turns, in degrees; the yaw is not limited, so a turn left past the start is allowed.
    private const double TurnRight = 100;
    private const double TurnLeft = 250;

    // Far more than any limit allows, so the movement is cut off at the limit.
    private const double Overshoot = 1000;

    // A tilt that stays between the limits, in degrees.
    private const double TiltBy = 7.5;

    // A zoom of a tenth of the distance, and the distances it leaves from the start of 2: 10% closer, then 10% back out.
    private const double ZoomStep = 0.1;
    private const double DistanceAfterZoomIn = 1.8;
    private const double DistanceAfterZoomOut = 1.98;

    // A zoom of half the distance, repeated ManySteps times, reaches a limit.
    private const double HardZoom = 0.5;
    private const int ManySteps = 100;

    // The eye's height is the distance times the sine of the elevation: the sine of 30 degrees.
    private const double SineOfThirty = 0.5;

    // The ease: half way through it, twice its length, and the distances strictly between its two ends (2 and 4).
    private const double HalfWay = 0.5;
    private const double TwiceTheEase = 2;
    private const double MidEaseLow = 2.01;
    private const double MidEaseHigh = 3.99;

    // A zoom of a quarter ends the ease: from the far end (4) it leaves the eye at 3.
    private const double QuarterZoom = 0.25;
    private const double DistanceAfterQuarterZoom = 3;

    // A short time into the ease, and a time longer than any ease.
    private const double ShortEase = 0.1;
    private const double LongTime = 10;

    private static ViewLimits Limits(double min, double max, double start, double zoomOut, double zoomIn) =>
        new(min, max, start, zoomOut, zoomIn);

    private static ViewLimits Standard() => Limits(0, MaxElevation, StartElevation, ZoomOut, 1);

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
        var view = new OrbitView(Limits(LowestElevation, MaxElevation, StartElevation, ZoomOut, 1));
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
        Assert.Equal(DistanceAfterZoomIn, view.Distance, TestValues.Precision);
        view.Zoom(-ZoomStep);
        Assert.Equal(DistanceAfterZoomOut, view.Distance, TestValues.Precision);
        for (var i = 0; i < ManySteps; i++)
        {
            view.Zoom(HardZoom);
        }

        Assert.Equal(1, view.Distance);
        for (var i = 0; i < ManySteps; i++)
        {
            view.Zoom(-HardZoom);
        }

        Assert.Equal(ZoomOut, view.Distance);
    }

    [Fact]
    public void LimitsFromData_the_clamp_follows_the_model_data()
    {
        var narrow = new OrbitView(FromData(0, NarrowMax, NarrowStart, NarrowZoomOut, 1));
        narrow.Tilt(Overshoot);
        Assert.Equal(NarrowMax, narrow.Elevation);

        var wide = new OrbitView(FromData(0, WideMax, NarrowStart, NarrowZoomOut, 1));
        wide.Tilt(Overshoot);
        Assert.Equal(WideMax, wide.Elevation);

        wide.Zoom(Overshoot);
        Assert.Equal(1, wide.Distance);
    }

    [Fact]
    public void SetLimits_pulls_elevation_and_distance_inside_the_new_limits()
    {
        var view = new OrbitView(Limits(0, TallMax, OtherStart, ZoomOut, 1));
        view.Tilt(Overshoot);
        view.Zoom(-Overshoot);
        view.SetLimits(Limits(0, NarrowMax, NarrowStart, NarrowZoomOut, 1));
        Assert.Equal(NarrowMax, view.Elevation);
        Assert.Equal(NarrowZoomOut, view.Distance);
        Assert.Equal(NarrowMax, view.Limits.ElevationMax);
    }

    [Fact]
    public void Eye_is_in_front_and_above_at_the_distance()
    {
        var view = new OrbitView(Limits(0, TallMax, ThirtyDegrees, ZoomOut, 1));
        var (x, y, z) = view.EyeOffset();
        Assert.Equal(0, x);
        Assert.Equal(view.Distance * SineOfThirty, y, TestValues.Precision);
        Assert.Equal(view.Distance, Math.Sqrt((x * x) + (y * y) + (z * z)), TestValues.Precision);
        Assert.True(z > 0);
    }

    [Fact]
    public void Eye_is_level_with_the_bench_at_zero_elevation()
    {
        var view = new OrbitView(Limits(0, TallMax, 0, ZoomOut, 1));
        var (_, y, z) = view.EyeOffset();
        Assert.Equal(0, y, TestValues.TightPrecision);
        Assert.Equal(view.Distance, z, TestValues.TightPrecision);
    }

    [Fact]
    public void Constructor_and_setters_refuse_null_limits()
    {
        Assert.Throws<ArgumentNullException>(() => new OrbitView(null!));
        var view = new OrbitView(Limits(0, TallMax, OtherStart, ZoomOut, 1));
        Assert.Throws<ArgumentNullException>(() => view.SetLimits(null!));
    }

    [Fact]
    public void Frame_wide_eases_out_to_the_zoom_limit_in_the_ease_time_and_frame_back_returns_to_where_it_was()
    {
        var view = new OrbitView(Standard());
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);
        view.FrameWide();
        Assert.True(view.IsEasing);
        view.Advance(OrbitView.EaseSeconds * HalfWay);
        Assert.InRange(view.Distance, MidEaseLow, MidEaseHigh);
        view.Advance(OrbitView.EaseSeconds);
        Assert.Equal(ZoomOut, view.Distance);
        Assert.False(view.IsEasing);
        view.FrameBack();
        Assert.True(view.IsEasing);
        view.Advance(OrbitView.EaseSeconds * TwiceTheEase);
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);
        Assert.False(view.IsEasing);
    }

    [Fact]
    public void The_players_zoom_ends_the_ease_and_then_frame_back_leaves_their_zoom_alone()
    {
        var view = new OrbitView(Standard());
        view.FrameWide();
        view.Advance(OrbitView.EaseSeconds * TwiceTheEase);
        view.Zoom(QuarterZoom);
        Assert.Equal(DistanceAfterQuarterZoom, view.Distance, TestValues.Precision);
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(1);
        Assert.Equal(DistanceAfterQuarterZoom, view.Distance, TestValues.Precision);

        var other = new OrbitView(Standard());
        other.FrameWide();
        other.Advance(ShortEase);
        other.Zoom(0);
        Assert.False(other.IsEasing);
    }

    [Fact]
    public void Frame_back_without_a_frame_wide_does_nothing_and_new_limits_pull_the_ease_inside_them()
    {
        var view = new OrbitView(Standard());
        view.FrameBack();
        Assert.False(view.IsEasing);
        view.Advance(1);
        Assert.Equal(StartDistance, view.Distance, TestValues.Precision);

        view.FrameWide();
        view.SetLimits(Limits(0, MaxElevation, StartElevation, NarrowZoomOut, 1));
        view.Advance(LongTime);
        Assert.Equal(NarrowZoomOut, view.Distance, TestValues.Precision);
        view.Advance(0);
        view.FrameBack();
        view.SetLimits(Limits(0, MaxElevation, StartElevation, NarrowZoomOut, NewZoomIn));
        view.Advance(LongTime);
        Assert.Equal(NewZoomIn, view.Distance, TestValues.Precision);
    }
}
