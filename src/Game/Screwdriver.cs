using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The screwdriver at work (R12, R16). With it chosen, pressing the left button on a screw starts a
/// hold: while the button stays down the screw turns and backs out, and a full hold takes it out. Letting
/// go keeps the progress. A press on a screw does not reach the camera, so it does not turn the view; a
/// press anywhere else is the camera's, as ever. With no tool, none of this happens.
/// </summary>
public partial class Screwdriver : Node
{
    private PartPicker? _picker;
    private Hud? _hud;
    private ScrewView? _holding;

    /// <summary>The screw being held now, or null.</summary>
    public ScrewView? Holding => _holding;

    /// <summary>Gives the screwdriver what it works with (the main scene does this when it is ready).</summary>
    public void Setup(PartPicker picker, Hud hud)
    {
        _picker = picker;
        _hud = hud;
    }

    public override void _Input(InputEvent @event)
    {
        if (_picker is null || _hud is null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            return;
        }

        if (!button.Pressed)
        {
            _holding = null;
            return;
        }

        if (_hud.Toolbar.State.Selected != Tool.Screwdriver || GetTree().Paused
            || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var part = _picker.PickAt(button.Position, out _);
        var screw = part is null ? null : ScrewView.Containing(part);
        if (screw is null || screw.State.IsOut)
        {
            return;
        }

        _holding = screw;
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        if (_holding is null || GetTree().Paused)
        {
            return;
        }

        _holding.State.Hold(delta);
        _holding.Apply();
        if (_holding.State.IsOut)
        {
            _holding = null;
        }
    }
}
