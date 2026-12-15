using System.Collections.Generic;
using System.Globalization;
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
        // measured with the job accepted: the machine on the bench and the view settled at the start view
        ((Bench)_main).AcceptOnReady = true;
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
        if (_frame < FpsScript.TotalFrames)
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
        Button(MouseButton.Left, false);
        var stats = FrameStats.Of(_frames);
        var actual = GetWindow().Size;
        var wanted = Sizes[_size];
        var met = stats.MeetsBar;
        var note = actual == wanted ? string.Empty : $" (the window manager gave {actual.X}x{actual.Y})";
        var median = FrameStats.MedianMs(_frames);
        var info = string.Format(
            CultureInfo.InvariantCulture,
            "median {0:F2} ms, {1} primitives, {2} draw calls",
            median,
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
        _results.Add(string.Format(
            CultureInfo.InvariantCulture,
            "fps {0}x{1}: average {2:F1} fps, slowest frame {3:F1} ms (frame {7} of {4}): {5}{6}; {8}",
            wanted.X, wanted.Y, stats.AverageFps, stats.SlowestMs, stats.Frames, met ? "meets AC22" : "BELOW AC22", note, FrameStats.SlowestFrameNumber(_frames), info));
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

    private Vector2 PressAt() => FpsScript.PressAt(GetWindow().Size);

    private void Drive(int step)
    {
        var input = FpsScript.Step(step);
        if (input.Press)
        {
            Button(MouseButton.Left, true);
        }

        if (input.Motion is { } motion)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = PressAt(), Relative = motion, ButtonMask = MouseButtonMask.Left });
        }

        if (input.Release)
        {
            Button(MouseButton.Left, false);
        }

        if (input.Wheel != WheelStep.None)
        {
            var wheel = input.Wheel == WheelStep.In ? MouseButton.WheelUp : MouseButton.WheelDown;
            Button(wheel, true);
            Button(wheel, false);
        }
    }

    private void Button(MouseButton button, bool pressed) =>
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, Position = PressAt() });
}
