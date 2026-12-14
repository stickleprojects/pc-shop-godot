using Godot;

namespace PcShop.Game;

/// <summary>The strip that shows a sound's caption (R16), like a closed caption; empty and hidden until a caption is shown.</summary>
public partial class CaptionStrip : PanelContainer
{
    /// <summary>The label with the caption.</summary>
    public Label Text => GetNode<Label>("%CaptionText");

    public override void _Ready() => Clear();

    /// <summary>Shows <paramref name="caption"/> as written.</summary>
    public void ShowCaption(string caption)
    {
        Text.Text = caption;
        Visible = true;
    }

    /// <summary>Takes the caption away.</summary>
    public void Clear()
    {
        Text.Text = string.Empty;
        Visible = false;
    }
}
