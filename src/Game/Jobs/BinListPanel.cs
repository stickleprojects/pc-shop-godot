using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Jobs;
using PcShop.Domain.Parts;
using PcShop.Presentation;

namespace PcShop.Game.Jobs;

/// <summary>
/// The list of what is in the parts bin (change 0036, R16): one row for each part, named by what it is and where it was ("hard disk (was in drive 1)"), and one counted row for the loose
/// screws. The rows are <see cref="BinList"/>'s; this panel only draws them. It is rebuilt when the rows change (a part goes in or out of the bin, a screw comes out or goes back), not
/// every frame, and hidden while the bin is empty. A click on a part's row asks for that part to be taken into the hand view (<see cref="PartChosen"/>); the screws' row is only read.
/// </summary>
public partial class BinListPanel : PanelContainer
{
    private Shop? _shop;
    private IReadOnlyList<BinRow>? _rows;

    /// <summary>Raised with the hidden id of the part whose row was clicked.</summary>
    public event Action<UnitId>? PartChosen;

    /// <summary>The rows shown now.</summary>
    public IReadOnlyList<BinRow> Rows => _rows ?? [];

    /// <summary>How many times the rows have been drawn again since the panel was set up: a change to the bin draws them again, nothing else does.</summary>
    public int Rebuilds { get; private set; }

    /// <summary>The buttons of the part rows, in the order of the rows.</summary>
    public IReadOnlyList<Button> PartButtons => Lines.GetChildren().OfType<Button>().ToList();

    /// <summary>The text of each line shown, the screws' line included.</summary>
    public IReadOnlyList<string> Texts => Lines.GetChildren().OfType<Control>().Select(line => line is Button button ? button.Text : ((Label)line).Text).ToList();

    private VBoxContainer Lines => GetNode<VBoxContainer>("%Lines");

    /// <summary>Shows <paramref name="shop"/>'s bin and keeps the list as the bin and the loose screws change.</summary>
    public void Setup(Shop shop)
    {
        _shop = shop;
        shop.Box.Changed += Refresh;
        foreach (var screw in shop.Machine.Chassis.Screws)
        {
            screw.Removed += Refresh;
            screw.Refitted += Refresh;
        }

        Refresh();
    }

    /// <summary>Works the rows out again and draws them when they differ from those shown.</summary>
    public void Refresh()
    {
        var rows = BinList.Rows(_shop!.Box, _shop.Machine.Chassis);
        if (_rows is not null && rows.SequenceEqual(_rows))
        {
            return;
        }

        _rows = rows;
        Rebuilds++;
        foreach (var line in Lines.GetChildren())
        {
            // freed at once, not queued: the rows are only ever rebuilt by a change to the bin, never from inside a row's own press
            Lines.RemoveChild(line);
            line.Free();
        }

        foreach (var row in rows)
        {
            Lines.AddChild(Line(row));
        }

        Visible = rows.Count > 0;
    }

    private Control Line(BinRow row)
    {
        if (row.Unit is not { } unit)
        {
            return new Label { Text = row.Text, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        }

        var button = new Button { Text = row.Text, Flat = true, FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        button.Pressed += () => PartChosen?.Invoke(unit);
        return button;
    }
}
