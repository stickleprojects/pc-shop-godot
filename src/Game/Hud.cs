using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The on-screen layer above the 3D view: the tool bar and the hover label, drawn at 640x480 like
/// everything else (the colour limit covers it).
/// </summary>
public partial class Hud : CanvasLayer
{
    private Control? _panel;
    private Label? _text;

    /// <summary>The tool bar.</summary>
    public Toolbar Toolbar => GetNode<Toolbar>("%Toolbar");

    /// <summary>The tray at the bottom right.</summary>
    public TrayView Tray => GetNode<TrayView>("%Tray");

    /// <summary>The label's text control (what the player reads).</summary>
    public Label LabelText => _text ??= GetNode<Label>("%HoverText");

    /// <summary>The label's background panel, around the text.</summary>
    public Control LabelPanel => _panel ??= GetNode<Control>("%HoverPanel");

    /// <summary>True while the hover label is shown.</summary>
    public bool LabelVisible => LabelPanel.Visible;

    /// <summary>Shows <paramref name="text"/> beside the pointer at <paramref name="cursor"/>, kept inside the frame.</summary>
    public void ShowLabel(string text, Vector2 cursor)
    {
        LabelText.Text = text;
        LabelPanel.Visible = true;
        LabelPanel.ResetSize();
        var size = LabelPanel.GetCombinedMinimumSize();
        var frame = GetViewport().GetVisibleRect().Size;
        LabelPanel.Position = LabelPlacement.Place(cursor, size, frame);
    }

    /// <summary>Hides the label.</summary>
    public void HideLabel() => LabelPanel.Visible = false;
}
