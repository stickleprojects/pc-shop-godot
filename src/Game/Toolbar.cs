using Godot;
using PcShop.Core;

namespace PcShop.Game;

/// <summary>
/// The tool bar at the top left (R11): the empty hand and one button per tool, and the <see cref="ToolState"/> they set. Pressing the
/// screwdriver button chooses the screwdriver (pressing it again puts it back); pressing the hand button puts any tool back. The button
/// of the tool in hand shows pressed, and the mouse cursor is the tool's picture while it is in hand (Kieron, playtesting M5, 15 Dec 2026:
/// "change the mouse icon to a screwdriver and add another button to deselect the screwdriver (perhaps an empty hand)").
/// </summary>
public partial class Toolbar : PanelContainer
{
    // The screwdriver's cursor is its 16 by 16 picture drawn double size (tools/make_cursors.py); its tip is at this column and row of the picture, and is the hot spot.
    private const int CursorScale = 2;
    private const int TipColumn = 1;
    private const int TipRow = 14;
    private const string CursorPath = "res://assets/ui/cursor_screwdriver.png";

    private static readonly Vector2 ScrewdriverHotSpot = new((TipColumn * CursorScale) + 1, (TipRow * CursorScale) + 1);

    private Button? _screwdriver;
    private Button? _hand;

    /// <summary>Which tool is in hand.</summary>
    public ToolState State { get; } = new();

    /// <summary>The screwdriver's button.</summary>
    public Button ScrewdriverButton => _screwdriver ??= GetNode<Button>("%ScrewdriverButton");

    /// <summary>The empty hand's button, which puts any tool back.</summary>
    public Button HandButton => _hand ??= GetNode<Button>("%HandButton");

    /// <summary>The picture the mouse cursor is now, or null for the system's arrow.</summary>
    public Texture2D? CursorTexture { get; private set; }

    /// <summary>Where in <see cref="CursorTexture"/> the pointer is (the screwdriver's tip), when it is a picture.</summary>
    public Vector2 CursorHotSpot { get; private set; }

    public override void _Ready()
    {
        ScrewdriverButton.Toggled += pressed => State.Select(pressed ? Tool.Screwdriver : Tool.Hand);
        HandButton.Pressed += () =>
        {
            State.Select(Tool.Hand);
            ShowSelected();
        };
        State.Changed += tool =>
        {
            ShowSelected();
            ApplyCursor(tool);
        };
        ShowSelected();
    }

    public override void _ExitTree()
    {
        // the cursor is the window's, not the scene's: the arrow comes back with the tool bar gone
        ApplyCursor(Tool.Hand);
    }

    // The button of the tool in hand shows pressed, and the others do not; the hand's stays pressed when it is pressed again.
    private void ShowSelected()
    {
        ScrewdriverButton.SetPressedNoSignal(State.Selected == Tool.Screwdriver);
        HandButton.SetPressedNoSignal(State.Selected == Tool.Hand);
    }

    private void ApplyCursor(Tool tool)
    {
        CursorTexture = tool == Tool.Screwdriver ? GD.Load<Texture2D>(CursorPath) : null;
        CursorHotSpot = CursorTexture is null ? Vector2.Zero : ScrewdriverHotSpot;
        Input.SetCustomMouseCursor(CursorTexture, Input.CursorShape.Arrow, CursorHotSpot);
    }
}
