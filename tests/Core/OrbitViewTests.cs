using System;
using System.Collections.Generic;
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
        var (x, y, z) = view.EyeOffset();
        Assert.Equal(0, x);
        Assert.Equal(view.Distance * 0.5, y, 6);
        Assert.Equal(view.Distance, Math.Sqrt((x * x) + (y * y) + (z * z)), 6);
        Assert.True(z > 0);
    }

    [Fact]
    public void Eye_is_level_with_the_bench_at_zero_elevation()
    {
        var view = new OrbitView(Limits(0, 60, 0, 4, 1));
        var (_, y, z) = view.EyeOffset();
        Assert.Equal(0, y, 9);
        Assert.Equal(view.Distance, z, 9);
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
}
