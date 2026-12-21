using Godot;
using PcShop.Core.Chassis;
using PcShop.Domain.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;

namespace PcShop.Game.Cables;

/// <summary>
/// The mouse on the cables (change 0038, R3, R4; Kieron, 21 Dec 2026): with the Cable tool, a left click on a cable removes it whole, and a left click on an empty connector a cable belongs to brings that cable
/// back, plugged in at every end; the machine says whether it may (<see cref="Core.Chassis.Machine.TryRemoveCable"/>, <see cref="Core.Chassis.Machine.TryConnect"/>), and a refusal shows its reason on the
/// message line. Without the tool a click does nothing to a cable, and with it nothing to a part, a screw or the cover. A click on a cable is never the hand view's. This node is the last of the bench's and so
/// sees the input first.
/// </summary>
public partial class CableMouse : Node
{
    private CableView? _view;
    private PartPicker? _picker;
    private Hud? _hud;

    /// <summary>The last refusal a click got, or null: tests read it with the message line.</summary>
    public Refusal? LastRefusal { get; private set; }

    /// <summary>Gives the mouse what it works with (the bench does this when it is ready).</summary>
    public void Setup(CableView view, PartPicker picker, Hud hud)
    {
        _view = view;
        _picker = picker;
        _hud = hud;
    }

    public override void _Input(InputEvent @event)
    {
        if (_view is null || _picker is null || _hud is null || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } button)
        {
            return;
        }

        if (GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null || !ToolUse.Acts(_hud.Toolbar.State.Selected, ThingKind.Cable) || !_view.Root.Visible)
        {
            return;
        }

        var part = _picker.PickAt(button.Position, out _, out _);
        if (part is not null && _view.CableOf(part) is { } cable)
        {
            GetViewport().SetInputAsHandled();
            Show(_view.Machine.TryRemoveCable(cable));
            return;
        }

        // the connector the ray means: how far along it the first part (not a cable) lies decides that none behind it is meant
        var camera = GetViewport().GetCamera3D();
        var (origin, direction) = (camera.ProjectRayOrigin(button.Position), camera.ProjectRayNormal(button.Position));
        float? surface = _picker.PickAt(button.Position, out _, out var met, node => _view.CableOf(node) is not null) is not null ? origin.DistanceTo(met) : null;
        if (_view.ConnectorAt(origin, direction, surface) is { } connector)
        {
            GetViewport().SetInputAsHandled();
            Show(_view.Machine.TryConnect(connector));
        }
    }

    private void Show(Refusal? refusal)
    {
        LastRefusal = refusal;
        if (refusal is { } reason)
        {
            _hud!.Message.ShowRefusal(reason);
        }
    }
}
