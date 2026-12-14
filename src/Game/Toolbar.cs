using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The tool bar at the top left (R11): one button per tool, and the <see cref="ToolState"/> they set.
/// Pressing the screwdriver button chooses the screwdriver; pressing it again puts it back.
/// </summary>
public partial class Toolbar : PanelContainer
{
    private Button? _screwdriver;

    /// <summary>Which tool is in hand.</summary>
    public ToolState State { get; } = new();

    /// <summary>The screwdriver's button.</summary>
    public Button ScrewdriverButton => _screwdriver ??= GetNode<Button>("%ScrewdriverButton");

    public override void _Ready()
    {
        ScrewdriverButton.Toggled += pressed => State.Select(pressed ? Tool.Screwdriver : Tool.None);
        State.Changed += tool => ScrewdriverButton.SetPressedNoSignal(tool == Tool.Screwdriver);
    }
}
