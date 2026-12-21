using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Domain.Parts;
using PcShop.Presentation;

namespace PcShop.Game.Jobs;

/// <summary>
/// The list of what is in the parts bin (change 0036, R16): one row for each part, named by what it is and where it was ("hard disk (was in drive 1)"), and one counted row for the loose
/// screws. The rows are <see cref="BinList"/>'s, put through the career's hints (<see cref="Hints"/>: sorted, greyed, filtered); this panel only draws them. It is rebuilt when the rows change (a part goes in or out of the bin, a screw comes out or goes back), not
/// every frame, and hidden while the bin is empty. A click on a part's row asks for that part to be taken into the hand view (<see cref="PartChosen"/>); the screws' row is only read.
/// </summary>
public partial class BinListPanel : PanelContainer
{
    // How much of its ink a greyed row keeps: dim enough to tell from a plain row, not so dim that its text falls under 4.5:1 against the panel (measured in PanelsFramesTest).
    private const float GreyedAlpha = 0.7f;

    /// <summary>The colour a greyed row is drawn in: the same row, dimmed.</summary>
    public static readonly Color GreyedColour = new(1f, 1f, 1f, GreyedAlpha);

    private Shop? _shop;
    private IReadOnlyList<HintedRow>? _rows;
    private int _hintLevel = CareerSettings.DefaultHintLevel;
    private Place? _hovered;

    /// <summary>Raised with the hidden id of the part whose row was clicked.</summary>
    public event Action<UnitId>? PartChosen;

    /// <summary>The rows shown now, as the hints at the career's level leave them: sorted, greyed and filtered.</summary>
    public IReadOnlyList<HintedRow> Rows => _rows ?? [];

    /// <summary>The empty place the pointer is over, which filters the list to the parts that fit it when that hint is given; null for none.</summary>
    public Place? Hovered
    {
        get => _hovered;
        set
        {
            if (_hovered != value)
            {
                _hovered = value;
                Refresh();
            }
        }
    }

    /// <summary>The button of the part with the hidden id <paramref name="unit"/>, or null when it is not in the list now.</summary>
    public Button? ButtonOf(UnitId unit)
    {
        var buttons = PartButtons;
        var index = 0;
        foreach (var row in Rows.Where(row => row.Row.Unit is not null))
        {
            if (row.Row.Unit == unit)
            {
                return buttons[index];
            }

            index++;
        }

        return null;
    }

    /// <summary>Whether each part row is greyed, in the order of <see cref="PartButtons"/>.</summary>
    public IReadOnlyList<bool> Greyed => [.. Rows.Where(row => row.Row.Unit is not null).Select(row => row.Greyed)];

    /// <summary>How many times the rows have been drawn again since the panel was set up: a change to the bin draws them again, nothing else does.</summary>
    public int Rebuilds { get; private set; }

    /// <summary>The buttons of the part rows, in the order of the rows.</summary>
    public IReadOnlyList<Button> PartButtons => Lines.GetChildren().OfType<Button>().ToList();

    /// <summary>The text of each line shown, the screws' line included.</summary>
    public IReadOnlyList<string> Texts => Lines.GetChildren().OfType<Control>().Select(line => line is Button button ? button.Text : ((Label)line).Text).ToList();

    private VBoxContainer Lines => GetNode<VBoxContainer>("%Lines");

    /// <summary>Shows <paramref name="shop"/>'s bin and keeps the list as the bin, the machine and the loose screws change, with the hints of <paramref name="hintLevel"/> (1 to 10).</summary>
    public void Setup(Shop shop, int hintLevel)
    {
        _shop = shop;
        _hintLevel = hintLevel;
        shop.Box.Changed += Refresh;
        // what fits where changes when a part goes in or out of the machine
        shop.Machine.Chassis.PartsChanged += Refresh;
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
        var rows = Hints.Rows(BinList.Rows(_shop!.Box, _shop.Machine.Chassis), _shop.Box, _shop.Machine.Chassis, _hovered, _hintLevel);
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

    private Control Line(HintedRow hinted)
    {
        var row = hinted.Row;
        if (row.Unit is not { } unit)
        {
            return new Label { Text = row.Text, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        }

        var button = new Button { Text = row.Text, Flat = true, FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        button.Pressed += () => PartChosen?.Invoke(unit);
        // a part that fits nowhere yet is greyed, and can still be taken
        button.Modulate = hinted.Greyed ? GreyedColour : Colors.White;
        return button;
    }
}
