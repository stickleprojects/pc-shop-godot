using Godot;
using PcShop.Core.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;

namespace PcShop.Game.Chassis;

/// <summary>
/// The mains cable (change 0032): the coil on the bench while it is out, the plug in the power supply's inlet at the back while it is in. A left click on either with
/// the hand moves it (<see cref="Core.Chassis.Chassis.PressCable"/>); only one of the two is ever shown, once the job is accepted.
/// </summary>
public partial class MainsCable : Node
{
    /// <summary>The group both cable models are in.</summary>
    public const string Group = "mains_cable";

    private PartPicker? _picker;
    private Hud? _hud;
    private Core.Chassis.Chassis? _chassis;
    private Node3D? _coil;
    private Node3D? _plugged;
    private bool _accepted;

    /// <summary>The cable's model lying coiled on the bench.</summary>
    public Node3D Coil => _coil!;

    /// <summary>The cable's model in the inlet at the back of the machine.</summary>
    public Node3D Plugged => _plugged!;

    /// <summary>Gives the cable what it works with (the main scene does this when it is ready).</summary>
    public void Setup(PartPicker picker, Hud hud)
    {
        _picker = picker;
        _hud = hud;
    }

    /// <summary>Takes the two models and follows <paramref name="chassis"/>, showing neither until <see cref="ShowJob"/> says the job is accepted.</summary>
    public void Watch(Core.Chassis.Chassis chassis, Node3D coil, Node3D plugged)
    {
        _chassis = chassis;
        _coil = coil;
        _plugged = plugged;
        _coil.AddToGroup(Group);
        _plugged.AddToGroup(Group);
        chassis.PowerChanged += Apply;
        Apply();
    }

    /// <summary>Shows the cable once the job is accepted.</summary>
    public void ShowJob(bool accepted)
    {
        _accepted = accepted;
        Apply();
    }

    public override void _ExitTree()
    {
        if (_chassis is not null)
        {
            _chassis.PowerChanged -= Apply;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (_picker is null || _hud is null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } button)
        {
            return;
        }

        var tool = _hud.Toolbar.State.Selected;
        if (!ToolUse.Acts(tool, ThingKind.MainsCable) || GetTree().Paused || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        if (_picker.PickAt(button.Position, out _) is { } part && Things.KindOf(part) == ThingKind.MainsCable)
        {
            GetViewport().SetInputAsHandled();
            _chassis!.PressCable(tool);
        }
    }

    private void Apply()
    {
        var pluggedIn = _chassis!.PowerSupply?.IsPluggedIn ?? false;
        _coil!.Visible = _accepted && !pluggedIn;
        _plugged!.Visible = _accepted && pluggedIn;
    }
}
