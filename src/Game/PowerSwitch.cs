using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The power switch (R4): a left click on the red rocker, with any tool in hand, toggles the machine's power, cover on or off. Switching on
/// sounds POST's beep code and, when the machine boots, starts the monitor; switching off blanks it.
/// </summary>
public partial class PowerSwitch : Node
{
    /// <summary>The name of the rocker's node in the case model.</summary>
    public const string PartName = "power_switch";

    private PartPicker? _picker;
    private Hud? _hud;
    private Machine? _machine;
    private SoundPlayer? _sound;
    private MonitorView? _monitor;

    /// <summary>Gives the switch what it works with (the main scene does this when it is ready).</summary>
    public void Setup(PartPicker picker, Hud hud, Machine machine, SoundPlayer sound, MonitorView monitor)
    {
        _picker = picker;
        _hud = hud;
        _machine = machine;
        _sound = sound;
        _monitor = monitor;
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
            Show(_machine!.PressSwitch(tool));
        }
    }

    /// <summary>Switches the power the way a click on the rocker does.</summary>
    public void Toggle() => Show(_machine!.TogglePower());

    private void Show(PostResult? switched)
    {
        if (switched is not { } result)
        {
            _monitor!.Blank();
            return;
        }

        _sound!.PlayBeep(result.Beep);
        if (result.Boots)
        {
            _monitor!.Boot();
        }
        else
        {
            _monitor!.Blank();
        }
    }
}
