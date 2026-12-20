using Godot;
using PcShop.Core.Workbench;

namespace PcShop.Game.Workbench;

/// <summary>The tray at the bottom right of the screen: it shows how many screws are in it.</summary>
public partial class TrayView : PanelContainer
{
    private Label? _label;

    /// <summary>What the tray holds.</summary>
    public Tray Tray { get; private set; } = new(0);

    /// <summary>The label with the count.</summary>
    public Label Text => _label ??= GetNode<Label>("%TrayText");

    public override void _Ready() => Show(Tray);

    /// <summary>Starts a tray with room for <paramref name="capacity"/> screws (the number the case has).</summary>
    public void Setup(int capacity) => Show(new Tray(capacity));

    private void Show(Tray tray)
    {
        Tray = tray;
        tray.Changed += _ => Text.Text = tray.Text;
        Text.Text = tray.Text;
    }
}
