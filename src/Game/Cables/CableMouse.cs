using System;
using Godot;
using PcShop.Controller;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;

namespace PcShop.Game.Cables;

/// <summary>
/// The mouse on the cables (change 0038, R3, R4): a left click with the hand on a cable pulls out or takes the plug nearest the click; the next click is where it is dropped. What the click landed on
/// (a connector, a part, nothing) is worked out here from the picker and given to <see cref="CablePlug"/>, which asks the machine; a refusal shows its reason on the message line. A click on a cable is
/// never the hand view's, and a drop is never a card's lift: this node is the last of the bench's and so sees the input first.
/// </summary>
public partial class CableMouse : Node
{
    /// <summary>What the message line says after the cable's name when its plug, let go of where there is no room, is put down at the nearest spot with room.</summary>
    public const string MovedText = ": put down at the nearest clear spot";

    /// <summary>What the message line says before the cable's name while a plug of it is held.</summary>
    public const string HoldingText = "Holding ";

    /// <summary>What the message line says after the cable's name while a plug of it is held.</summary>
    public const string HeldText = ": click a connector, right-click to let go";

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
        view.Plug.HeldChanged += ShowHeld;
    }

    public override void _ExitTree()
    {
        if (_view is not null)
        {
            _view.Plug.HeldChanged -= ShowHeld;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_view is null || _picker is null || _hud is null || @event is not InputEventMouseButton { Pressed: true } button)
        {
            return;
        }

        var plug = _view.Plug;
        if (button.ButtonIndex == MouseButton.Right)
        {
            // putting a tool down is the right button's; it also lets go of a plug that is held
            plug.Cancel();
            return;
        }

        if (button.ButtonIndex != MouseButton.Left || GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var tool = _hud.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.Cable))
        {
            plug.Cancel();
            return;
        }

        var part = _picker.PickAt(button.Position, out _, out var point);
        if (plug.Held is null)
        {
            if (part is null || _view.CableOf(part) is not { } cable)
            {
                return;
            }

            GetViewport().SetInputAsHandled();
            Show(plug.ClickPlug(_view.PlugNear(cable, point)));
            return;
        }

        GetViewport().SetInputAsHandled();
        var camera = GetViewport().GetCamera3D();
        var held = plug.Held!;
        var (origin, direction) = (camera.ProjectRayOrigin(button.Position), camera.ProjectRayNormal(button.Position));
        // how far along the ray the first part (not a cable) lies: a connector deeper than that is behind what the click met
        float? surface = _picker.PickAt(button.Position, out _, out var met, node => _view.CableOf(node) is not null) is not null ? origin.DistanceTo(met) : null;
        var onConnector = _view.ConnectorAt(held.Kind, origin, direction, surface);
        var refusal = Drop(plug, part, onConnector);
        // a plug let go of on a part that is no connector is put down there, or at the nearest spot with room, and over nothing rests by its connector (Kieron, 21 Dec 2026); a plug dropped on a
        // connector it does not fit (the wrong kind, or taken) is refused with its reason and rests by its own connector: it is never put down beside the one it was aimed at
        if (refusal is not null && !held.IsPluggedIn)
        {
            if (onConnector is not null)
            {
                _view.PutDown(held, null);
            }
            else if (_view.PutDown(held, part is null ? null : point) && part is not null)
            {
                LastRefusal = refusal;
                _hud.Message.ShowText(held.Cable.Name + MovedText);
                return;
            }
        }

        Show(refusal);
    }

    // What the click that drops the held plug landed on: a connector the ray passes near, whatever is in front of it, then the part it met, then nothing.
    private static Refusal? Drop(CablePlug plug, Node3D? part, Connector? onConnector)
    {
        if (onConnector is { } connector)
        {
            return plug.ClickElsewhere(DropTarget.Connector, connector);
        }

        return plug.ClickElsewhere(part is null ? DropTarget.Space : DropTarget.Part);
    }

    private void Show(Refusal? refusal)
    {
        LastRefusal = refusal;
        if (refusal is { } reason)
        {
            _hud!.Message.ShowRefusal(reason);
        }
    }

    // While a plug is held the pointer is a plug and the parts' hover is off: only the connectors are lit (CableView). The tool bar's cursor and the hover come back when it is put down.
    private void ShowHeld()
    {
        var held = _view!.Plug.Held;
        _hud!.Toolbar.ShowPlugHeld(held is not null);
        _picker!.Suspended = held is not null;
        if (held is not null)
        {
            _hud.Message.ShowText(HoldingText + held.Cable.Name + HeldText);
        }
        else if (_hud.Message.Current.StartsWith(HoldingText, StringComparison.Ordinal))
        {
            // the plug is in or let go of: the line that said it was held no longer tells the truth
            _hud.Message.Clear();
        }
    }
}
