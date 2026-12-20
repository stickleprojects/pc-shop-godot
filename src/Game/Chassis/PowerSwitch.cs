using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;

namespace PcShop.Game.Chassis;

/// <summary>
/// The power switch (R4): a left click on the red rocker, with any tool in hand, flips the chassis's switch, cover on or off. That is all it does: the machine,
/// its lamps, its beep and its screen follow the chassis by themselves. Without mains the chassis's switch does nothing.
/// </summary>
public partial class PowerSwitch : Node
{
    /// <summary>The name of the rocker's node in the case model.</summary>
    public const string PartName = "power_switch";

    private PartPicker? _picker;
    private Hud? _hud;
    private Core.Chassis.Chassis? _chassis;

    /// <summary>Gives the switch what it works with (the main scene does this when it is ready).</summary>
    public void Setup(PartPicker picker, Hud hud, Core.Chassis.Chassis chassis)
    {
        _picker = picker;
        _hud = hud;
        _chassis = chassis;
    }

    public override void _Input(InputEvent @event)
    {
        if (_picker is null || _hud is null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } button)
        {
            return;
        }

        var tool = _hud.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.PowerSwitch) || GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        if (_picker.PickAt(button.Position, out _) is { } part && Things.KindOf(part) == ThingKind.PowerSwitch)
        {
            GetViewport().SetInputAsHandled();
            _chassis!.PressSwitch(tool);
        }
    }

    /// <summary>Flips the switch the way a click on the rocker does.</summary>
    public void Toggle() => _chassis!.ToggleSwitch();
}
