using Godot;
using PcShop.Controller;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class FpsScriptTests
{
    // A mid-orbit step that is not the first, with a tilt that is not zero.
    private const int MidOrbit = 45;
    // A window size the benchmark runs at, in pixels.
    private static readonly Vector2I Window = new(1280, 960);

    private const float Epsilon = 1e-5f;

    // Pixel positions are hundreds of times larger than a step, so their difference is less exact.
    private const float DragEpsilon = 1e-2f;

    [Fact]
    public void The_script_is_the_orbit_then_the_zoom_in_then_the_zoom_out()
    {
        Assert.Equal(FpsScript.OrbitFrames + FpsScript.ZoomInFrames + FpsScript.ZoomOutFrames, FpsScript.TotalFrames);
    }

    [Fact]
    public void The_first_step_presses_the_button_and_turns_with_no_tilt()
    {
        var input = FpsScript.Step(0);
        Assert.True(input.Press);
        Assert.False(input.Release);
        Assert.Equal(new Vector2(FpsScript.TurnPixelsPerFrame, 0), input.Motion);
        Assert.Equal(WheelStep.None, input.Wheel);
    }

    [Fact]
    public void A_later_orbit_step_only_moves_the_pointer_and_tilts_by_a_sine()
    {
        var input = FpsScript.Step(MidOrbit);
        Assert.False(input.Press);
        Assert.False(input.Release);
        Assert.NotNull(input.Motion);
        Assert.Equal(FpsScript.TurnPixelsPerFrame, input.Motion!.Value.X);
        Assert.NotEqual(0f, input.Motion.Value.Y);
        Assert.True(Mathf.Abs(input.Motion.Value.Y) <= FpsScript.TiltPixelsAmplitude + Epsilon);
    }

    [Fact]
    public void The_step_after_the_orbit_releases_the_button_and_starts_zooming_in()
    {
        var input = FpsScript.Step(FpsScript.OrbitFrames);
        Assert.True(input.Release);
        Assert.False(input.Press);
        Assert.Null(input.Motion);
        Assert.Equal(WheelStep.In, input.Wheel);
    }

    [Fact]
    public void The_wheel_moves_a_notch_every_few_frames_only()
    {
        Assert.Equal(WheelStep.None, FpsScript.Step(FpsScript.OrbitFrames + 1).Wheel);
        Assert.Equal(WheelStep.None, FpsScript.Step(FpsScript.OrbitFrames + FpsScript.WheelEveryFrames - 1).Wheel);
        Assert.Equal(WheelStep.In, FpsScript.Step(FpsScript.OrbitFrames + FpsScript.WheelEveryFrames).Wheel);
    }

    [Fact]
    public void The_wheel_zooms_out_once_the_zoom_in_frames_are_over()
    {
        var firstOut = FpsScript.OrbitFrames + FpsScript.ZoomInFrames;
        Assert.Equal(WheelStep.In, FpsScript.Step(firstOut - FpsScript.WheelEveryFrames).Wheel);
        Assert.Equal(WheelStep.Out, FpsScript.Step(firstOut).Wheel);
        Assert.Equal(WheelStep.Out, FpsScript.Step(FpsScript.TotalFrames - FpsScript.WheelEveryFrames).Wheel);
    }

    [Fact]
    public void The_pointer_is_pressed_in_the_windows_bottom_left_corner()
    {
        Assert.Equal(new Vector2(FpsScript.CornerInsetPixels, Window.Y - FpsScript.CornerInsetPixels), FpsScript.PressAt(Window));
    }

    [Fact]
    public void The_drag_is_never_a_click_so_it_does_not_put_a_held_part_down()
    {
        var pressedAt = FpsScript.PointerAt(Window, 0);
        var wandered = false;
        for (var step = 0; step <= FpsScript.OrbitFrames; step++)
        {
            wandered = PointerClick.HasWandered(wandered, pressedAt, FpsScript.PointerAt(Window, step));
        }

        Assert.Equal(FpsScript.PressAt(Window), pressedAt);
        Assert.False(PointerClick.IsClick(wandered, pressedAt, FpsScript.PointerAt(Window, FpsScript.OrbitFrames)));
    }

    [Fact]
    public void The_pointer_moves_as_the_drag_does_and_is_back_where_it_was_pressed_for_the_wheel()
    {
        var moved = FpsScript.PointerAt(Window, MidOrbit + 1) - FpsScript.PointerAt(Window, MidOrbit);
        Assert.True(moved.DistanceTo(FpsScript.Step(MidOrbit).Motion!.Value) < DragEpsilon);
        Assert.Equal(FpsScript.PressAt(Window), FpsScript.PointerAt(Window, FpsScript.OrbitFrames + 1));
    }
}
