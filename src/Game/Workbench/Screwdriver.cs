using System;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Domain.Chassis;

namespace PcShop.Game.Workbench;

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
    private readonly ScrewdriverState _state = new();

    /// <summary>
    /// Asks whether a part the screwdriver is pressed on can be reached (the card's bracket needs the cover off): a refusal is
    /// shown on the message line and the press does nothing. The main scene sets it; null lets every press through.
    /// </summary>
    public Func<Node, Refusal?>? Reach { get; set; }

    /// <summary>The screw being held now, or null.</summary>
    public ScrewView? Holding => _holding;

    /// <summary>Gives the screwdriver what it works with (the main scene does this when it is ready).</summary>
    public void Setup(PartPicker picker, Hud hud)
    {
        _picker = picker;
        _hud = hud;
        // a tool put down (a right-click) ends a hold in progress, keeping its progress, so no screw goes on turning without the tool
        hud.Toolbar.State.Changed += _ => Release();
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

        if (!ToolUse.Acts(_hud.Toolbar.State.Selected, ThingKind.Screw) || GetTree().Paused
            || GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var part = _picker.PickAt(button.Position, out _);
        if (part is null)
        {
            return;
        }

        if (Reach?.Invoke(part) is { } refusal)
        {
            _hud.Message.ShowRefusal(refusal);
            return;
        }

        var screw = ScrewView.Containing(part);
        var hole = screw is null ? ScrewView.OfHole(part) : null;
        var target = screw ?? hole;
        var kind = screw is not null ? ScrewTarget.Screw : hole is not null ? ScrewTarget.Hole : ScrewTarget.None;
        switch (ScrewdriverState.Classify(kind, target?.State.IsOut ?? false, target?.IsDropping ?? false, _hud.Tray.Tray.Count))
        {
            case PressAction.Unscrew:
                Begin(target!, false);
                break;
            case PressAction.Refit:
                // an empty hole, and a screw in the tray to put in it
                Begin(target!, true);
                break;
        }
    }

    private void Begin(ScrewView screw, bool refit)
    {
        _holding = screw;
        _state.Begin(refit);
        _picker!.Pinned = screw.Labelled;
        GetViewport().SetInputAsHandled();
    }

    private void Release()
    {
        if (_holding is { } screw && _state.Release(screw.State))
        {
            screw.Apply();
        }

        End();
    }

    private void End()
    {
        _holding = null;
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

        var ended = _state.Advance(_holding.State, delta);
        _holding.Apply();
        if (ended)
        {
            End();
        }
    }
}
