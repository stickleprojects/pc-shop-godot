using Godot;
using PcShop.Presentation;
using PcShop.Domain.Chassis;

namespace PcShop.Game.Display;

/// <summary>The line that says why a guard refused (R11): shown for a few seconds, then gone. The timing is <see cref="MessageState"/>'s.</summary>
public partial class MessageLine : PanelContainer
{
    private readonly MessageState _state = new();

    /// <summary>The label with the message.</summary>
    public Label Text => GetNode<Label>("%MessageText");

    public override void _Ready()
    {
        _state.Changed += Refresh;
        Refresh();
    }

    public override void _Process(double delta) => _state.Tick(delta);

    /// <summary>Shows why <paramref name="refusal"/> happened.</summary>
    public void ShowRefusal(Refusal refusal) => _state.Show(refusal);

    /// <summary>Shows <paramref name="text"/>, a message that is not one of the refusals.</summary>
    public void ShowText(string text) => _state.Show(text);

    /// <summary>The text now on the line, empty when none is shown.</summary>
    public string Current => _state.Text;

    /// <summary>Takes the message away at once.</summary>
    public void Clear() => _state.Clear();

    private void Refresh()
    {
        Text.Text = _state.Text;
        Visible = _state.IsShown;
    }
}
