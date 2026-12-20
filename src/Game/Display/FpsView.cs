using Godot;
using PcShop.Presentation;

namespace PcShop.Game.Display;

/// <summary>The frame rate and frame time in the top right corner. On at the start; F3 shows and hides it.</summary>
public partial class FpsView : PanelContainer
{
    private readonly FpsCounter _counter = new();
    private Label? _label;

    /// <summary>The label with the reading.</summary>
    public Label Text => _label ??= GetNode<Label>("%FpsText");

    public override void _Ready()
    {
        // The Esc menu pauses the tree; F3 and the reading keep working under it.
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Process(double delta)
    {
        if (delta > 0 && Visible && _counter.Add(delta))
        {
            Text.Text = _counter.Text;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F3 })
        {
            Visible = !Visible;
            GetViewport().SetInputAsHandled();
        }
    }
}
