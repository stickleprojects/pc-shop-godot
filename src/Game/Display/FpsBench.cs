using System.Collections.Generic;
using System.Globalization;
using Godot;
using PcShop.Controller;
using PcShop.Core.Audio;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Workbench;
using PcShop.Presentation;

namespace PcShop.Game.Display;

/// <summary>
/// The frame-rate benchmark behind <c>make fps</c> (AC22): plays the main scene through a scripted
/// orbit, tilt and zoom with real input events at each window size, and prints the average frame
/// rate and the slowest frame. Each window size is played twice: first the bench as it is, then again with
/// the burnt card held up in the close view, turned and zoomed by the same script, reported apart from the first
/// (0018's AC19). It needs a real window on the GPU (never CI's software renderer), and
/// it runs with vsync off so the figure is what the GPU can do, not the display's refresh rate.
/// </summary>
public partial class FpsBench : Node
{
    /// <summary>The window sizes the run measures, as whole multiples of the 640x480 frame.</summary>
    public static readonly Vector2I[] Sizes = { new(1280, 960), new(1920, 1440) };

    private const string MainScene = "res://scenes/main.tscn";
    private const int ResizeFrames = 2;

    // Frames the held card is left to settle in the close view before the clock starts.
    private const int HeldSettleFrames = 3;

    // A run is the bench as it is, then the same script with a card held: two runs a window size.
    private const int RunsPerSize = 2;

    // The held card turned or zoomed if it moved at least this much (a basis element, or metres of camera distance).
    private const float MovedAtLeast = 0.01f;

    private readonly List<string> _results = new();
    private readonly List<double> _frames = new();
    private Node? _main;
    private int _run;
    private int _heldReadyAt;
    private bool _heldOpened;
    private Basis _heldStartBasis;
    private float _heldNearest;
    private float _heldFurthest;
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
                if (IsHeldRun && !_heldOpened)
                {
                    OpenCard();
                    _heldReadyAt = _frame + HeldSettleFrames;
                    return;
                }

                if (_frame < _heldReadyAt)
                {
                    return;
                }

                _measuring = true;
                _frame = 0;
                _frames.Clear();
                if (IsHeldRun)
                {
                    var hand = HandViewNode();
                    _heldStartBasis = hand.Pivot.Basis;
                    _heldNearest = _heldFurthest = HeldDistance(hand);
                }
            }

            return;
        }

        _frames.Add(delta);
        Drive(_frame - 1);
        if (IsHeldRun)
        {
            var distance = HeldDistance(HandViewNode());
            _heldNearest = Mathf.Min(_heldNearest, distance);
            _heldFurthest = Mathf.Max(_heldFurthest, distance);
        }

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
        window.Size = Sizes[_run / RunsPerSize];
        _measuring = false;
        _frame = 0;
        _heldOpened = false;
        _heldReadyAt = 0;
        if (IsHeldRun)
        {
            PutDeadCardInBox();
        }
    }

    private bool IsHeldRun => _run % RunsPerSize == 1;

    private HandView HandViewNode() => _main!.GetNode<HandView>("HandView");

    private static float HeldDistance(HandView hand) => hand.Camera.GlobalPosition.DistanceTo(hand.Pivot.GlobalPosition);

    private void OpenCard()
    {
        _heldOpened = true;
        HoldCard();
    }

    /// <summary>
    /// Puts the customer's burnt card in the parts box, if it is not there yet. It is the card a player looks at longest, and the one with the most
    /// to draw (its burn and soot); its model is ready to be held a frame or two later.
    /// </summary>
    public void PutDeadCardInBox()
    {
        var box = ((Bench)_main!).Shop.Box;
        if (box.Count == 0)
        {
            box.Put(Card.DeadVga);
        }
    }

    /// <summary>Picks the burnt card up from the parts box, as a click with the hand does, so the close view is open.</summary>
    public void HoldCard() =>
        HandViewNode().TakeUp(MachineAssembly.BodyOf(((Bench)_main!).BoxView.Cards[0]), PartPlace.Box);

    private void FinishSize()
    {
        Button(MouseButton.Left, false, FpsScript.PressAt(GetWindow().Size));
        var stats = FrameStats.Of(_frames);
        var actual = GetWindow().Size;
        var wanted = Sizes[_run / RunsPerSize];
        var met = stats.MeetsBar;
        var held = string.Empty;
        if (IsHeldRun)
        {
            // The run counts only if the card really was held, turned and zoomed while it was measured.
            var hand = HandViewNode();
            var open = hand.IsOpen;
            var turned = !hand.Pivot.Basis.IsEqualApprox(_heldStartBasis);
            var zoomed = _heldFurthest - _heldNearest >= MovedAtLeast;
            met = met && open && turned && zoomed;
            held = string.Format(
                CultureInfo.InvariantCulture,
                " with the burnt card held (close view open: {0}, card turned: {1}, card zoomed: {2})",
                open ? "yes" : "NO", turned ? "yes" : "NO", zoomed ? "yes" : "NO");
            hand.Close();
        }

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
            "fps {0}x{1}{9}: average {2:F1} fps, slowest frame {3:F1} ms (frame {7} of {4}): {5}{6}; {8}",
            wanted.X, wanted.Y, stats.AverageFps, stats.SlowestMs, stats.Frames, met ? "meets AC22" : "BELOW AC22", note, FrameStats.SlowestFrameNumber(_frames), info, held));
        _run++;
        if (_run < Sizes.Length * RunsPerSize)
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

    private void Drive(int step)
    {
        var input = FpsScript.Step(step);
        var pointer = FpsScript.PointerAt(GetWindow().Size, step);
        if (input.Press)
        {
            Button(MouseButton.Left, true, pointer);
        }

        if (input.Motion is { } motion)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = pointer, Relative = motion, ButtonMask = MouseButtonMask.Left });
        }

        if (input.Release)
        {
            Button(MouseButton.Left, false, pointer);
        }

        if (input.Wheel != WheelStep.None)
        {
            var wheel = input.Wheel == WheelStep.In ? MouseButton.WheelUp : MouseButton.WheelDown;
            Button(wheel, true, pointer);
            Button(wheel, false, pointer);
        }
    }

    private static void Button(MouseButton button, bool pressed, Vector2 at) =>
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, Position = at });
}
