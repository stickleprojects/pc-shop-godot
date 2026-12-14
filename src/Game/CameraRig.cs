using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The bench camera. Left-drag turns the case (sideways) and moves the eye on its arc (up and down);
/// the wheel, +/- and right-drag up and down zoom. It sits on <see cref="OrbitView"/>'s arc and looks
/// at the case after every change, so turning never moves it sideways and it always faces the case.
/// </summary>
public partial class CameraRig : Camera3D
{
    // Tuning of the controls, not model limits (those come from the case model's data). Internal where the tests use the same value.
    internal const double DegreesPerPixelTurn = 0.4;
    internal const double DegreesPerPixelTilt = 0.3;
    private const double ZoomPerPixel = 0.004;
    internal const double ZoomPerStep = 0.1;

    private Node3D? _turntable;
    private Vector3 _target;
    private bool _leftHeld;
    private bool _rightHeld;

    /// <summary>Where the eye is and how the case is turned; null until <see cref="Configure"/> is called.</summary>
    public OrbitView? View { get; private set; }

    /// <summary>True while a mouse button that moves the view (left or right) is held.</summary>
    public bool Dragging => _leftHeld || _rightHeld;

    /// <summary>The point the camera looks at: on the turntable's axis, at the middle of the case.</summary>
    public Vector3 Target => _target;

    /// <summary>Sets the node that turns the case, the point to look at and the limits, then puts the eye in place.</summary>
    public void Configure(Node3D turntable, Vector3 target, ViewLimits limits)
    {
        _turntable = turntable;
        _target = target;
        if (View is null)
        {
            View = new OrbitView(limits);
        }
        else
        {
            View.SetLimits(limits);
        }

        Apply();
    }

    public override void _Process(double delta)
    {
        if (View is { IsEasing: true })
        {
            View.Advance(delta);
            Apply();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (View is null)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton button:
                OnMouseButton(button);
                break;
            case InputEventMouseMotion motion:
                OnMouseMotion(motion);
                break;
            case InputEventKey key when key.Pressed:
                OnKey(key);
                break;
        }
    }

    private void OnMouseButton(InputEventMouseButton button)
    {
        switch (button.ButtonIndex)
        {
            case MouseButton.Left:
                _leftHeld = button.Pressed;
                break;
            case MouseButton.Right:
                _rightHeld = button.Pressed;
                break;
            case MouseButton.WheelUp when button.Pressed:
                Zoom(ZoomPerStep);
                break;
            case MouseButton.WheelDown when button.Pressed:
                Zoom(-ZoomPerStep);
                break;
        }
    }

    private void OnMouseMotion(InputEventMouseMotion motion)
    {
        if (_leftHeld)
        {
            // Dragging down brings the top of the case towards you: the eye rises.
            View!.Turn(motion.Relative.X * DegreesPerPixelTurn);
            View.Tilt(motion.Relative.Y * DegreesPerPixelTilt);
            Apply();
        }
        else if (_rightHeld)
        {
            // Dragging up zooms in, as the wheel does.
            Zoom(-motion.Relative.Y * ZoomPerPixel);
        }
    }

    private void OnKey(InputEventKey key)
    {
        var code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
        if (code is Key.Plus or Key.Equal or Key.KpAdd)
        {
            Zoom(ZoomPerStep);
        }
        else if (code is Key.Minus or Key.KpSubtract)
        {
            Zoom(-ZoomPerStep);
        }
    }

    private void Zoom(double fraction)
    {
        View!.Zoom(fraction);
        Apply();
    }

    private void Apply()
    {
        if (View is null || _turntable is null)
        {
            return;
        }

        _turntable.Rotation = new Vector3(0, Mathf.DegToRad((float)View.Yaw), 0);
        var (x, y, z) = View.EyeOffset();
        GlobalPosition = _target + new Vector3((float)x, (float)y, (float)z);
        LookAt(_target, Vector3.Up);
    }
}
