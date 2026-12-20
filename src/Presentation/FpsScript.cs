using Godot;

namespace PcShop.Presentation;

/// <summary>Which way the wheel turns in one step of the benchmark's script.</summary>
public enum WheelStep
{
    /// <summary>The wheel does not move.</summary>
    None,

    /// <summary>One notch zooming in.</summary>
    In,

    /// <summary>One notch zooming out.</summary>
    Out,
}

/// <summary>What the benchmark's script does in one frame.</summary>
/// <param name="Press">True when the left button goes down.</param>
/// <param name="Release">True when the left button comes up.</param>
/// <param name="Motion">How far the pointer moves with the button down, in pixels, or null when it does not move.</param>
/// <param name="Wheel">The wheel notch of this frame.</param>
public readonly record struct FpsInput(bool Press, bool Release, Vector2? Motion, WheelStep Wheel);

/// <summary>
/// The frame-rate benchmark's input script (AC22): one step a frame, turning and tilting the view with the left
/// button down, then zooming in and out with the wheel. It is the same at every window size, so the figures compare.
/// </summary>
public static class FpsScript
{
    /// <summary>Frames the view is turned and tilted for.</summary>
    public const int OrbitFrames = 300;

    /// <summary>Frames the wheel zooms in for, after the orbit.</summary>
    public const int ZoomInFrames = 150;

    /// <summary>Frames the wheel zooms out for, after the zoom in.</summary>
    public const int ZoomOutFrames = 150;

    /// <summary>The wheel moves one notch every this many frames while zooming.</summary>
    public const int WheelEveryFrames = 3;

    /// <summary>Pixels the pointer moves sideways a frame while turning.</summary>
    public const float TurnPixelsPerFrame = 6f;

    /// <summary>The most pixels the pointer moves up or down a frame while tilting.</summary>
    public const float TiltPixelsAmplitude = 3f;

    // The tilt swings as a sine whose angle grows by one radian every this many frames: the larger it is, the slower the swing.
    private const float TiltFramesPerRadian = 30f;

    /// <summary>How far in from the window's bottom-left corner the pointer is pressed, in pixels (the corner is empty bench, so the left button turns the view).</summary>
    public const int CornerInsetPixels = 6;

    /// <summary>Every frame of the script.</summary>
    public const int TotalFrames = OrbitFrames + ZoomInFrames + ZoomOutFrames;

    /// <summary>Where the pointer is while the script plays, in a window of <paramref name="windowSize"/> pixels.</summary>
    public static Vector2 PressAt(Vector2I windowSize) => new(CornerInsetPixels, windowSize.Y - CornerInsetPixels);

    /// <summary>
    /// Where the pointer is as <paramref name="step"/> begins, in a window of <paramref name="windowSize"/> pixels: it goes along with the drag, as a real
    /// mouse does, until the button is let go, and is back where it was pressed for the wheel. A drag that stayed on the spot would
    /// end as a click, and a click on the background puts a held part down (0018).
    /// </summary>
    public static Vector2 PointerAt(Vector2I windowSize, int step)
    {
        var at = PressAt(windowSize);
        if (step > OrbitFrames)
        {
            return at;
        }

        for (var moved = 0; moved < step; moved++)
        {
            at += Step(moved).Motion ?? Vector2.Zero;
        }

        return at;
    }

    /// <summary>What the script does at <paramref name="step"/> (counting from 0).</summary>
    public static FpsInput Step(int step)
    {
        if (step < OrbitFrames)
        {
            var tilt = Mathf.Sin(step / TiltFramesPerRadian) * TiltPixelsAmplitude;
            return new FpsInput(step == 0, false, new Vector2(TurnPixelsPerFrame, tilt), WheelStep.None);
        }

        var wheel = WheelStep.None;
        if ((step - OrbitFrames) % WheelEveryFrames == 0)
        {
            wheel = step < OrbitFrames + ZoomInFrames ? WheelStep.In : WheelStep.Out;
        }

        return new FpsInput(false, step == OrbitFrames, null, wheel);
    }
}
