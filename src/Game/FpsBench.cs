using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The frame-rate benchmark behind <c>make fps</c> (AC22): plays the main scene through a scripted
/// orbit, tilt and zoom with real input events at each window size, and prints the average frame
/// rate and the slowest frame. It needs a real window on the GPU (never CI's software renderer), and
/// it runs with vsync off so the figure is what the GPU can do, not the display's refresh rate.
/// </summary>
public partial class FpsBench : Node
{
    /// <summary>The window sizes the run measures, as whole multiples of the 640x480 frame.</summary>
    public static readonly Vector2I[] Sizes = { new(1280, 960), new(1920, 1440) };

    private const string MainScene = "res://scenes/main.tscn";
    private const int ResizeFrames = 2;
    private const int OrbitFrames = 300;
    private const int ZoomInFrames = 150;
    private const int ZoomOutFrames = 150;
    private const int WheelEveryFrames = 3;
    private const float TurnPixelsPerFrame = 6f;

    private readonly List<string> _results = new();
    private readonly List<double> _frames = new();
    private Node? _main;
    private int _size;
    private int _frame;
    private bool _measuring;

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        _main = GD.Load<PackedScene>(MainScene).Instantiate();
        AddChild(_main);
        StartSize();
    }

    public override void _Process(double delta)
    {
        _frame++;
        if (!_measuring)
        {
            // The scene is not interactive until it has primed itself (its first frames build the face tables
            // and compile the highlight shaders), and after a resize the window needs a frame or two to settle;
            // the clock starts at the first frame after that, with no input played beforehand.
            if (_frame >= ResizeFrames && _main!.GetNode<PartPicker>("PartPicker").Primed)
            {
                _measuring = true;
                _frame = 0;
                _frames.Clear();
            }

            return;
        }

        _frames.Add(delta);
        Drive(_frame - 1);
        if (_frame < OrbitFrames + ZoomInFrames + ZoomOutFrames)
        {
            return;
        }

        FinishSize();
    }

    private void StartSize()
    {
        var window = GetWindow();
        window.Mode = Window.ModeEnum.Windowed;
        window.Borderless = true;
        window.Size = Sizes[_size];
        _measuring = false;
        _frame = 0;
    }

    private void FinishSize()
    {
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = PressAt() });
        var stats = FrameStats.Of(_frames);
        var actual = GetWindow().Size;
        var wanted = Sizes[_size];
        var met = stats.MeetsBar;
        var note = actual == wanted ? string.Empty : $" (the window manager gave {actual.X}x{actual.Y})";
        var sorted = _frames.OrderBy(f => f).ToList();
        var median = sorted[sorted.Count / 2] * 1000.0;
        var info = string.Format(
            CultureInfo.InvariantCulture,
            "median {0:F2} ms, {1} primitives, {2} draw calls",
            median,
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
        _results.Add(string.Format(
            CultureInfo.InvariantCulture,
            "fps {0}x{1}: average {2:F1} fps, slowest frame {3:F1} ms (frame {7} of {4}): {5}{6}; {8}",
            wanted.X, wanted.Y, stats.AverageFps, stats.SlowestMs, stats.Frames, met ? "meets AC22" : "BELOW AC22", note, _frames.IndexOf(_frames.Max()) + 1, info));
        _size++;
        if (_size < Sizes.Length)
        {
            StartSize();
            return;
        }

        foreach (var line in _results)
        {
            GD.Print(line);
        }

        GD.Print(string.Format(
            CultureInfo.InvariantCulture,
            "fps bar (AC22): average at least {0:F0} fps, no frame over {1:F0} ms. Renderer: {2}, adapter: {3}.",
            FrameStats.MinimumAverageFps, FrameStats.MaximumFrameMs, RenderingServer.GetCurrentRenderingDriverName(), RenderingServer.GetVideoAdapterName()));
        GetTree().Quit(0);
    }

    private Vector2 PressAt()
    {
        // Bottom-left corner: empty bench, so the left button turns the view.
        var size = GetWindow().Size;
        return new Vector2(6, size.Y - 6);
    }

    // One scripted step a frame: turn and tilt with the left button down, then zoom in and out with the wheel.
    private void Drive(int step)
    {
        if (step == 0)
        {
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = PressAt() });
        }

        if (step < OrbitFrames)
        {
            var tilt = Mathf.Sin(step / 30f) * 3f;
            Input.ParseInputEvent(new InputEventMouseMotion
            {
                Position = PressAt(),
                Relative = new Vector2(TurnPixelsPerFrame, tilt),
                ButtonMask = MouseButtonMask.Left,
            });
            return;
        }

        if (step == OrbitFrames)
        {
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = PressAt() });
        }

        if ((step - OrbitFrames) % WheelEveryFrames != 0)
        {
            return;
        }

        var wheel = step < OrbitFrames + ZoomInFrames ? MouseButton.WheelUp : MouseButton.WheelDown;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = wheel, Pressed = true, Position = PressAt() });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = wheel, Pressed = false, Position = PressAt() });
    }
}
