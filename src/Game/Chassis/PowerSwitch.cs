using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Game.Audio;
using PcShop.Game.Peripherals;
using PcShop.Game.Display;
using PcShop.Game.Workbench;

namespace PcShop.Game.Chassis;

/// <summary>
/// The power switch (R4): a left click on the red rocker, with any tool in hand, toggles the machine's power, cover on or off. Switching on starts
/// the machine up (the LED and the fan come on at once); this node passes the time on to the machine every frame, and when the machine's power-on
/// checks have run (<see cref="Machine.Checked"/>) it sounds POST's beep code and, when the machine boots, starts the monitor. Switching off blanks the
/// monitor. It is a pausable node, so the Esc menu stops the time that reaches the machine.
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
        machine.Checked += ShowChecks;
    }

    public override void _ExitTree()
    {
        if (_machine is not null)
        {
            _machine.Checked -= ShowChecks;
        }
    }

    public override void _Process(double delta) => _machine?.Advance(delta);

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
            _machine!.PressSwitch(tool);
            BlankIfOff();
        }
    }

    /// <summary>Switches the power the way a click on the rocker does.</summary>
    public void Toggle()
    {
        _machine!.TogglePower();
        BlankIfOff();
    }

    private void BlankIfOff()
    {
        if (!_machine!.IsPoweredOn)
        {
            _monitor!.Blank();
        }
    }

    private void ShowChecks(PostResult result)
    {
        if (result.Beep is { } beep)
        {
            _sound!.PlayBeep(beep);
        }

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
