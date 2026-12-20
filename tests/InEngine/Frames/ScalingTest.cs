using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// AC14 to AC16 (R7, R8): the 640x480 frame fills the window at any size, scaled smoothly by any factor, keeping its 4:3 shape with
/// black bars, with no blur, and the window cannot be made smaller than the frame.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ScalingTest
{
    // Chosen, not derived: frames let pass once the window has its size, for the stretch to apply to it and the
    // window to be presented at it before its pixels are read from the screen.
    private const int ResizeSettleFrames = 10;

    // A pixel of an Image.Format.Rgb8 image is one byte each of red, green and blue.
    private const int BytesPerPixel = 3;

    // Chosen, not derived: the in-between window size of AC15 and AC16, 4:3, which is not a whole multiple of the frame.
    private static readonly Vector2I InBetween = new(1000, 750);

    // Chosen, not derived: a wide window, to show the bars at the sides.
    private static readonly Vector2I Wide = new(1600, 900);

    // How far from the source pixel a screen pixel's colour may come from, in source pixels, for the rounding of where the
    // scaling puts the edge between two source pixels.
    private const int EdgeRounding = 1;

    // One pixel of black, as bytes of red, green and blue.
    private static readonly byte[] Black = new byte[BytesPerPixel];

    // Dividing by this halves.
    private const int Half = 2;

    // Chosen, not derived: how far inside a black bar's edge a pixel is read, so the edge itself (where the picture's own rounding falls) is left out.
    private const int BarEdgeMargin = 2;

    // The sizes of whole multiples of the frame: where the game opens, and the next one up.
    private static readonly Vector2I OpeningSize = WindowFit.OpeningSize(TestFrames.Size);
    private static readonly Vector2I NextSizeUp = TestFrames.Size * (WindowFit.OpeningScale + 1);

    private static async Task SizeWindow(ISceneRunner runner, Vector2I size)
    {
        var window = runner.Scene().GetWindow();
        window.Position = Vector2I.Zero;
        window.Size = size;
        await Wait.Until(runner, () => window.Size == size, TestTimings.Slack, $"the window to take the size {size}");
        await runner.SimulateFrames(ResizeSettleFrames);
        await runner.Scene().ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    }

    // The window's own pixels, read back from the screen, as bytes of red, green and blue and the width of a row.
    private static (byte[] Data, int Stride) Screen(Window window)
    {
        var screen = DisplayServer.ScreenGetImage(window.CurrentScreen);
        AssertThat(screen.GetWidth() >= window.Size.X && screen.GetHeight() >= window.Size.Y)
            .OverrideFailureMessage($"the display is {screen.GetSize()}, too small for a {window.Size} window (run `make frames`: it starts a 2048x1536 display)")
            .IsTrue();
        screen.Convert(Image.Format.Rgb8);
        return (screen.GetData(), screen.GetWidth() * BytesPerPixel);
    }

    private static bool SameColour(byte[] a, int at, byte[] b, int other)
    {
        for (var channel = 0; channel < BytesPerPixel; channel++)
        {
            if (a[at + channel] != b[other + channel])
            {
                return false;
            }
        }

        return true;
    }

    private static async Task CheckScale(int scale)
    {
        // the scale divides the pixel positions below
        AssertThat(scale).OverrideFailureMessage("a window holds at least the whole frame, so its scale is at least one").IsGreater(0);
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        var size = TestFrames.Size * scale;
        await SizeWindow(runner, size);

        AssertThat(window.Size).IsEqual(size);
        AssertThat(window.GetVisibleRect().Size).IsEqual(new Vector2(TestFrames.Width, TestFrames.Height));
        AssertThat(window.GetFinalTransform().Scale).IsEqual(new Vector2(scale, scale));

        // every source pixel shows as an exact scale x scale block: no blur, no half pixels
        var (data, stride) = Screen(window);
        var bad = 0;
        for (var y = 0; y < size.Y; y++)
        {
            for (var x = 0; x < size.X; x++)
            {
                var here = (y * stride) + (x * BytesPerPixel);
                var corner = (y / scale * scale * stride) + (x / scale * scale * BytesPerPixel);
                if (!SameColour(data, here, data, corner))
                {
                    bad++;
                }
            }
        }

        AssertThat(bad).OverrideFailureMessage($"{bad} pixels differ from the top left pixel of their {scale}x{scale} block").IsEqual(0);
    }

    [TestCase]
    public async Task At_1280x960_each_frame_pixel_is_an_exact_2x2_block() => await CheckScale(WindowFit.OpeningScale);

    // the next whole multiple up from the opening size
    [TestCase]
    public async Task At_1920x1440_each_frame_pixel_is_an_exact_3x3_block() => await CheckScale(WindowFit.OpeningScale + 1);

    [TestCase]
    public async Task The_window_cannot_be_made_smaller_than_640x480()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        window.Size = TestFrames.Size / Half;
        await runner.SimulateFrames(ResizeSettleFrames);
        AssertThat(window.MinSize).IsEqual(TestFrames.Size);
        AssertThat(window.Size).IsEqual(TestFrames.Size);
    }

    [TestCase]
    public async Task The_frame_fills_the_window_at_every_4_to_3_size()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        foreach (var size in new[] { TestFrames.Size, InBetween, OpeningSize, NextSizeUp })
        {
            await SizeWindow(runner, size);
            var scale = (float)size.X / TestFrames.Width;
            AssertThat(window.Size).IsEqual(size);
            AssertThat(window.GetVisibleRect().Size).IsEqual(new Vector2(TestFrames.Width, TestFrames.Height));
            AssertThat(window.GetFinalTransform().Scale.X).IsEqualApprox(scale, Tolerances.Scale);
            AssertThat(window.GetFinalTransform().Scale.Y).IsEqualApprox(scale, Tolerances.Scale);
            AssertThat(window.GetFinalTransform().Origin).IsEqual(Vector2.Zero);
        }
    }

    [TestCase]
    public async Task In_a_wide_window_the_frame_keeps_its_4_to_3_shape_with_black_bars_at_the_sides()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        await SizeWindow(runner, Wide);

        var transform = window.GetFinalTransform();
        var height = Wide.Y;
        var width = height * TestFrames.Width / TestFrames.Height;
        var bar = (Wide.X - width) / Half;
        AssertThat(transform.Scale.X).IsEqualApprox((float)height / TestFrames.Height, Tolerances.Scale);
        AssertThat(transform.Scale.Y).IsEqualApprox((float)height / TestFrames.Height, Tolerances.Scale);
        AssertThat(transform.Origin.X).IsEqualApprox(bar, 1f);

        var (data, stride) = Screen(window);
        var notBlack = 0;
        foreach (var x in new[] { 0, bar / Half, bar - BarEdgeMargin, Wide.X - bar + BarEdgeMargin, Wide.X - (bar / Half), Wide.X - 1 })
        {
            for (var y = 0; y < height; y++)
            {
                var at = (y * stride) + (x * BytesPerPixel);
                if (!SameColour(data, at, Black, 0))
                {
                    notBlack++;
                }
            }
        }

        AssertThat(notBlack).OverrideFailureMessage($"{notBlack} pixels in the bars at the sides are not black").IsEqual(0);
    }

    // The in-between size: the frame's own pixels, read from the exact 2x2 blocks at 1280x960, against what the screen shows at 1000x750.
    // Every screen pixel must be a colour of the frame pixel it falls on (or its neighbour, where the edge between two source pixels rounds the
    // other way): a blur would make colours the frame does not have.
    [TestCase]
    public async Task At_1000x750_every_screen_pixel_is_an_unblended_pixel_of_the_frame()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        var wholeScale = WindowFit.OpeningScale;
        // the HUD's text changes from one capture to the next, and this check compares two captures
        BenchHelpers.HudOf(runner).Visible = false;
        await SizeWindow(runner, OpeningSize);
        var (whole, wholeStride) = Screen(window);

        await SizeWindow(runner, InBetween);
        var (data, stride) = Screen(window);

        var bad = 0;
        var exact = 0;
        for (var y = 0; y < InBetween.Y; y++)
        {
            for (var x = 0; x < InBetween.X; x++)
            {
                var here = (y * stride) + (x * BytesPerPixel);
                var sourceX = x * TestFrames.Width / InBetween.X;
                var sourceY = y * TestFrames.Height / InBetween.Y;
                var found = false;
                if (SameColour(data, here, whole, (sourceY * wholeScale * wholeStride) + (sourceX * wholeScale * BytesPerPixel)))
                {
                    exact++;
                }

                for (var dy = -EdgeRounding; dy <= EdgeRounding && !found; dy++)
                {
                    for (var dx = -EdgeRounding; dx <= EdgeRounding && !found; dx++)
                    {
                        var otherX = Math.Clamp(sourceX + dx, 0, TestFrames.Width - 1);
                        var otherY = Math.Clamp(sourceY + dy, 0, TestFrames.Height - 1);
                        var there = (otherY * wholeScale * wholeStride) + (otherX * wholeScale * BytesPerPixel);
                        found = SameColour(data, here, whole, there);
                    }
                }

                if (!found)
                {
                    bad++;
                }
            }
        }

        GD.Print($"scaling at {InBetween}: {bad} blended pixels, {exact} of {InBetween.X * InBetween.Y} on the expected source pixel");
        AssertThat(bad).OverrideFailureMessage($"{bad} pixels are not a colour of the frame pixel they fall on: the scaling blends").IsEqual(0);
    }
}
