using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The screwdriver at work (R12, R16). With it chosen, pressing the left button on a screw starts a
/// hold: while the button stays down the screw turns and backs out, and a full hold takes it out. Letting
/// go keeps the progress. A press on a screw does not reach the camera, so it does not turn the view; a
/// press anywhere else is the camera's, as ever. Holding on an empty screw hole (the cover on, a screw in the
/// tray) does the opposite for about a second and puts a screw back from the tray (R15). With no tool, none of
/// this happens. While a hold is in progress the screw stays highlighted and named, wherever the pointer is.
/// </summary>
public partial class Screwdriver : Node
{
    private PartPicker? _picker;
    private Hud? _hud;
    private ScrewView? _holding;
    private bool _refitting;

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
            Release();
            return;
        }

        if (_hud.Toolbar.State.Selected != Tool.Screwdriver || GetTree().Paused
            || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var part = _picker.PickAt(button.Position, out _);
        if (part is null)
        {
            return;
        }

        var screw = ScrewView.Containing(part);
        var hole = screw is null ? ScrewView.OfHole(part) : null;
        if (screw is not null && !screw.State.IsOut)
        {
            Begin(screw, false);
        }
        else if (hole is not null && hole.State.IsOut && !hole.IsDropping && _hud.Tray.Tray.Count > 0)
        {
            // an empty hole, and a screw in the tray to put in it
            Begin(hole, true);
        }
    }

    private void Begin(ScrewView screw, bool refit)
    {
        _holding = screw;
        _refitting = refit;
        _picker!.Pinned = screw.Labelled;
        GetViewport().SetInputAsHandled();
    }

    private void Release()
    {
        if (_holding is { } screw && _refitting)
        {
            screw.State.CancelRefit();
            screw.Apply();
        }

        End();
    }

    private void End()
    {
        _holding = null;
        _refitting = false;
        if (_picker is not null)
        {
            _picker.Pinned = null;
        }
    }

    public override void _Process(double delta)
    {
        if (_holding is null || GetTree().Paused)
        {
            return;
        }

        if (_refitting)
        {
            _holding.State.Refit(delta);
        }
        else
        {
            _holding.State.Hold(delta);
        }

        _holding.Apply();
        if (_refitting ? !_holding.State.IsRefitting : _holding.State.IsOut)
        {
            End();
        }
    }
}
