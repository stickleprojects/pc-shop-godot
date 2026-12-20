using Godot;
using PcShop.Controller;

namespace PcShop.Game.Workbench;

/// <summary>
/// The mouse and keys that turn, zoom, roll and reset a held part, for the close view and the test bench's window (change 0028) alike: a left drag turns, a right drag, the wheel and + / - zoom,
/// Q and E roll for as long as they are held, Z brings the part back. The rules are <see cref="HandHold"/>'s; this only maps the input to them, and says when the view has to be shown again.
/// </summary>
public sealed class HeldControls
{
    private bool _turning;
    private bool _zooming;
    private bool _rollCounterclockwise;
    private bool _rollClockwise;

    /// <summary>The left button went down or up: while it is down, moving the pointer turns the part.</summary>
    public void Turning(bool down) => _turning = down;

    /// <summary>The right button and the wheel.</summary>
    /// <returns>True when the view changed.</returns>
    public bool Button(InputEventMouseButton button, HandHold hold)
    {
        System.ArgumentNullException.ThrowIfNull(button);
        System.ArgumentNullException.ThrowIfNull(hold);
        switch (button.ButtonIndex)
        {
            case MouseButton.Right:
                _zooming = button.Pressed;
                return false;
            case MouseButton.WheelUp or MouseButton.WheelDown when button.Pressed:
                hold.ZoomStep(button.ButtonIndex == MouseButton.WheelUp);
                return true;
            default:
                return false;
        }
    }

    /// <summary>The pointer moved: turns and zooms by it, as the buttons held say.</summary>
    public void Move(Vector2 relative, HandHold hold)
    {
        System.ArgumentNullException.ThrowIfNull(hold);
        if (_turning)
        {
            hold.Turn(relative);
        }

        if (_zooming)
        {
            hold.RightDrag(relative);
        }
    }

    /// <summary>A key: Q and E, Z, + and -.</summary>
    /// <returns>True when the key is one of these, pressed or released.</returns>
    public bool Key(InputEventKey key, HandHold hold)
    {
        System.ArgumentNullException.ThrowIfNull(key);
        System.ArgumentNullException.ThrowIfNull(hold);
        var code = key.Keycode != Godot.Key.None ? key.Keycode : key.PhysicalKeycode;
        switch (code)
        {
            case Godot.Key.Q:
                _rollCounterclockwise = key.Pressed;
                return true;
            case Godot.Key.E:
                _rollClockwise = key.Pressed;
                return true;
            case Godot.Key.Z:
                if (key.Pressed && !key.Echo)
                {
                    hold.Reset();
                }

                return true;
            case Godot.Key.Plus or Godot.Key.Equal or Godot.Key.KpAdd:
                if (key.Pressed)
                {
                    hold.ZoomStep(true);
                }

                return true;
            case Godot.Key.Minus or Godot.Key.KpSubtract:
                if (key.Pressed)
                {
                    hold.ZoomStep(false);
                }

                return true;
            default:
                return false;
        }
    }

    /// <summary>Rolls the part for the time passed, while Q or E is held (both, or neither, roll nothing).</summary>
    /// <returns>True when the part rolled.</returns>
    public bool Roll(double delta, HandHold hold)
    {
        System.ArgumentNullException.ThrowIfNull(hold);
        if (_rollCounterclockwise == _rollClockwise)
        {
            return false;
        }

        if (_rollCounterclockwise)
        {
            hold.RollCounterclockwise(delta);
        }
        else
        {
            hold.RollClockwise(delta);
        }

        return true;
    }

    /// <summary>Forgets every button and key held down: the part has been put down.</summary>
    public void Release() => _turning = _zooming = _rollCounterclockwise = _rollClockwise = false;
}
