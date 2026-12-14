using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class CoverShakeTests
{
    // A step that is a quarter of a wobble: the sine is at its peak there, so the offset is not zero.
    private const double QuarterWobbleSeconds = 1 / (CoverShake.Hertz * 4);

    // The offset is a float: it only has to match to the precision of a metre measured in float.
    private const float FloatEpsilon = 1e-6f;

    [Fact]
    public void A_new_shake_is_not_running_and_moves_nothing()
    {
        var shake = new CoverShake();
        Assert.False(shake.IsShaking);
        Assert.Equal(Vector3.Zero, shake.Offset);
    }

    [Fact]
    public void Starting_it_runs_it_with_no_offset_yet_because_the_sine_starts_at_zero()
    {
        var shake = new CoverShake();
        shake.Start();
        Assert.True(shake.IsShaking);
        Assert.Equal(Vector3.Zero, shake.Offset);
    }

    [Fact]
    public void The_cover_moves_along_x_only_while_it_shakes()
    {
        var shake = new CoverShake();
        shake.Start();
        shake.Advance(QuarterWobbleSeconds);
        var offset = shake.Offset;
        Assert.NotEqual(0f, offset.X);
        Assert.Equal(0f, offset.Y);
        Assert.Equal(0f, offset.Z);
    }

    [Fact]
    public void The_first_peak_is_the_metres_setting_faded_by_the_time_gone()
    {
        var shake = new CoverShake();
        shake.Start();
        shake.Advance(QuarterWobbleSeconds);
        var fade = 1 - (QuarterWobbleSeconds / CoverShake.Seconds);
        Assert.Equal((float)fade * CoverShake.Metres, shake.Offset.X, FloatEpsilon);
    }

    [Fact]
    public void The_shake_ends_after_its_seconds_and_moves_nothing_again()
    {
        var shake = new CoverShake();
        shake.Start();
        shake.Advance(CoverShake.Seconds);
        Assert.False(shake.IsShaking);
        Assert.Equal(Vector3.Zero, shake.Offset);
    }

    [Fact]
    public void Time_passing_with_no_shake_running_does_not_start_one()
    {
        var shake = new CoverShake();
        shake.Advance(QuarterWobbleSeconds);
        Assert.False(shake.IsShaking);
    }

    [Fact]
    public void Starting_again_while_shaking_begins_it_over()
    {
        var shake = new CoverShake();
        shake.Start();
        shake.Advance(QuarterWobbleSeconds);
        shake.Start();
        Assert.Equal(Vector3.Zero, shake.Offset);
    }
}
