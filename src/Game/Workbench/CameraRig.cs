using Godot;
using PcShop.Controller;
using PcShop.Core.Parts;

namespace PcShop.Game.Workbench;

/// <summary>
/// The bench camera. Left-drag turns the case (sideways) and moves the eye on its arc (up and down);
/// the wheel, +/- and right-drag up and down zoom. It sits on <see cref="OrbitView"/>'s arc and looks
/// at the case after every change, so turning never moves it sideways and it always faces the case.
/// </summary>
public partial class CameraRig : Camera3D
{
    private Node3D? _turntable;
    private Vector3 _target;

    /// <summary>Where the eye is and how the case is turned; null until <see cref="Configure"/> is called.</summary>
    public OrbitView? View { get; private set; }

    /// <summary>True while a mouse button that moves the view (left or right) is held.</summary>
    public bool Dragging => View is { Dragging: true };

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

    /// <summary>Puts the eye at the furthest zoom, where the whole parts box shows, before the job is accepted.</summary>
    public void StartWide()
    {
        View?.StartWide();
        Apply();
    }

    /// <summary>Starts the move in to the start view, which the player's own zoom or turn stops.</summary>
    public void MoveIn()
    {
        View?.MoveIn();
        Apply();
    }

    public override void _Process(double delta)
    {
        if (View is { IsEasing: true } or { IsMoving: true })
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
                View!.Turning = button.Pressed;
                break;
            case MouseButton.Right:
                View!.Zooming = button.Pressed;
                break;
            case MouseButton.WheelUp when button.Pressed:
                Zoom(true);
                break;
            case MouseButton.WheelDown when button.Pressed:
                Zoom(false);
                break;
        }
    }

    private void OnMouseMotion(InputEventMouseMotion motion)
    {
        if (View!.Drag(motion.Relative))
        {
            Apply();
        }
    }

    private void OnKey(InputEventKey key)
    {
        var code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
        if (code is Key.Plus or Key.Equal or Key.KpAdd)
        {
            Zoom(true);
        }
        else if (code is Key.Minus or Key.KpSubtract)
        {
            Zoom(false);
        }
    }

    private void Zoom(bool zoomIn)
    {
        View!.ZoomStep(zoomIn);
        Apply();
    }

    private void Apply()
    {
        if (View is null || _turntable is null)
        {
            return;
        }

        _turntable.Rotation = new Vector3(0, Mathf.DegToRad((float)View.Yaw), 0);
        GlobalPosition = _target + View.EyeOffset();
        LookAt(_target, Vector3.Up);
    }
}
