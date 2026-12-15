using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC7: the 640x480 frame is scaled to the window by whole multiples, with no blur, and the window cannot be made smaller than 1280x960.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScalingTest
{
    // Chosen, not derived: frames let pass once the window has its size, for the stretch to apply to it and the
    // window to be presented at it before its pixels are read from the screen.
    private const int ResizeSettleFrames = 10;

    // A pixel of an Image.Format.Rgb8 image is one byte each of red, green and blue.
    private const int BytesPerPixel = 3;

    private static async Task SizeWindow(ISceneRunner runner, Vector2I size)
    {
        var window = runner.Scene().GetWindow();
        window.Position = Vector2I.Zero;
        window.Size = size;
        await Wait.Until(runner, () => window.Size == size, TestTimings.Slack, $"the window to take the size {size}");
        await runner.SimulateFrames(ResizeSettleFrames);
        await runner.Scene().ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
    }

    // The window's own pixels, read back from the screen.
    private static Image Screen(Window window)
    {
        var screen = DisplayServer.ScreenGetImage(window.CurrentScreen);
        AssertThat(screen.GetWidth() >= window.Size.X && screen.GetHeight() >= window.Size.Y)
            .OverrideFailureMessage($"the display is {screen.GetSize()}, too small for a {window.Size} window (run `make frames`: it starts a 2048x1536 display)")
            .IsTrue();
        return screen;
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
        AssertThat(window.GetFinalTransform().Scale.X % 1f).IsEqual(0f);

        // every source pixel shows as an exact scale x scale block: no blur, no half pixels
        var screen = Screen(window);
        screen.Convert(Image.Format.Rgb8);
        var data = screen.GetData();
        var stride = screen.GetWidth() * BytesPerPixel;
        var bad = 0;
        for (var y = 0; y < size.Y; y++)
        {
            for (var x = 0; x < size.X; x++)
            {
                var here = (y * stride) + (x * BytesPerPixel);
                var corner = (y / scale * scale * stride) + (x / scale * scale * BytesPerPixel);
                var same = true;
                for (var channel = 0; channel < BytesPerPixel; channel++)
                {
                    same &= data[here + channel] == data[corner + channel];
                }

                if (!same)
                {
                    bad++;
                }
            }
        }

        AssertThat(bad).OverrideFailureMessage($"{bad} pixels differ from the top left pixel of their {scale}x{scale} block").IsEqual(0);
    }

    [TestCase]
    public async Task At_1280x960_each_frame_pixel_is_an_exact_2x2_block() => await CheckScale(LookSettings.MinimumScale);

    // the next whole multiple up from the lowest
    [TestCase]
    public async Task At_1920x1440_each_frame_pixel_is_an_exact_3x3_block() => await CheckScale(LookSettings.MinimumScale + 1);

    [TestCase]
    public async Task The_window_cannot_be_made_smaller_than_1280x960()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        window.Size = TestFrames.Size;
        await runner.SimulateFrames(ResizeSettleFrames);
        AssertThat(window.Size.X).IsGreaterEqual(LookSettings.MinimumScale * TestFrames.Width);
        AssertThat(window.Size.Y).IsGreaterEqual(LookSettings.MinimumScale * TestFrames.Height);
    }
}
