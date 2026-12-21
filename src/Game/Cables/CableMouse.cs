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

        // a mark is drawn on top of what is in front of it, so a click on the mark itself means the connector even where a cable is drawn over it
        var camera = GetViewport().GetCamera3D();
        var (origin, direction) = (camera.ProjectRayOrigin(button.Position), camera.ProjectRayNormal(button.Position));
        var onAMark = _view.ConnectorAt(origin, direction, null, CableView.MarkReach) is { } marked ? marked : null;
        var part = onAMark is null ? _picker.PickAt(button.Position, out _, out _) : null;
        if (part is not null && _view.CableOf(part) is { } cable)
        {
            GetViewport().SetInputAsHandled();
            Show(_view.Machine.TryRemoveCable(cable));
            return;
        }

        // the connector the ray means: its mark is drawn through the parts, so a click on what the player sees of it means it, whatever lies in front
        if ((onAMark ?? _view.ConnectorAt(origin, direction)) is { } connector)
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
