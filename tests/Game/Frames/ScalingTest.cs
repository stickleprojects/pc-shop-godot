using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC7: the 640x480 frame is scaled to the window by whole multiples, with no blur, and the window cannot be made smaller than 1280x960.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScalingTest
{
    private const int FrameWidth = 640;
    private const int FrameHeight = 480;

    private static async Task SizeWindow(ISceneRunner runner, Vector2I size)
    {
        var window = runner.Scene().GetWindow();
        window.Position = Vector2I.Zero;
        window.Size = size;
        for (var attempt = 0; attempt < 30 && window.Size != size; attempt++)
        {
            await runner.SimulateFrames(2);
        }

        await runner.SimulateFrames(10);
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
        var runner = ISceneRunner.Load(MainScene);
        var window = runner.Scene().GetWindow();
        var size = new Vector2I(FrameWidth * scale, FrameHeight * scale);
        await SizeWindow(runner, size);

        AssertThat(window.Size).IsEqual(size);
        AssertThat(window.GetVisibleRect().Size).IsEqual(new Vector2(FrameWidth, FrameHeight));
        AssertThat(window.GetFinalTransform().Scale).IsEqual(new Vector2(scale, scale));
        AssertThat(window.GetFinalTransform().Scale.X % 1f).IsEqual(0f);

        // every source pixel shows as an exact scale x scale block: no blur, no half pixels
        var screen = Screen(window);
        screen.Convert(Image.Format.Rgb8);
        var data = screen.GetData();
        var stride = screen.GetWidth() * 3;
        var bad = 0;
        for (var y = 0; y < FrameHeight * scale; y++)
        {
            for (var x = 0; x < FrameWidth * scale; x++)
            {
                var here = (y * stride) + (x * 3);
                var corner = ((y / scale * scale) * stride) + (x / scale * scale * 3);
                if (data[here] != data[corner] || data[here + 1] != data[corner + 1] || data[here + 2] != data[corner + 2])
                {
                    bad++;
                }
            }
        }

        AssertThat(bad).OverrideFailureMessage($"{bad} pixels differ from the top left pixel of their {scale}x{scale} block").IsEqual(0);
    }

    [TestCase]
    public async Task At_1280x960_each_frame_pixel_is_an_exact_2x2_block() => await CheckScale(2);

    [TestCase]
    public async Task At_1920x1440_each_frame_pixel_is_an_exact_3x3_block() => await CheckScale(3);

    [TestCase]
    public async Task The_window_cannot_be_made_smaller_than_1280x960()
    {
        var runner = ISceneRunner.Load(MainScene);
        var window = runner.Scene().GetWindow();
        window.Size = new Vector2I(FrameWidth, FrameHeight);
        await runner.SimulateFrames(10);
        AssertThat(window.Size.X).IsGreaterEqual(2 * FrameWidth);
        AssertThat(window.Size.Y).IsGreaterEqual(2 * FrameHeight);
    }
}
