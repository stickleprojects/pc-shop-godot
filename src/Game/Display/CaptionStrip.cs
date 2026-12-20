using Godot;
using PcShop.Presentation;

namespace PcShop.Game.Display;

/// <summary>The strip that shows a sound's caption (R16), like a closed caption: empty and hidden until a caption is shown, and gone again after a few seconds (<see cref="MessageState"/>'s timing).</summary>
public partial class CaptionStrip : PanelContainer
{
    private readonly MessageState _state = new();

    /// <summary>The label with the caption.</summary>
    public Label Text => GetNode<Label>("%CaptionText");

    public override void _Ready()
    {
        _state.Changed += Refresh;
        Refresh();
    }

    public override void _Process(double delta) => _state.Tick(delta);

    /// <summary>Shows <paramref name="caption"/> as written.</summary>
    public void ShowCaption(string caption) => _state.Show(caption);

    private void Refresh()
    {
        Text.Text = _state.Text;
        Visible = _state.IsShown;
    }
}
