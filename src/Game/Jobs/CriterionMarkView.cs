using System;
using Godot;
using PcShop.Core.Jobs;

namespace PcShop.Game.Jobs;

/// <summary>The mark beside a criterion on the ticket: an empty box, a green tick or a red cross. Drawn here, because the label font has neither sign.</summary>
public partial class CriterionMarkView : Control
{
    /// <summary>The tick's colour.</summary>
    public static readonly Color MetColour = new(0.3f, 0.95f, 0.35f);

    /// <summary>The cross's colour.</summary>
    public static readonly Color NotMetColour = new(1f, 0.35f, 0.3f);

    private const float LineWidth = 2;

    // As big as a line of the label font is high, so a row with a mark is no taller than a row of text.
    private static readonly Vector2 MarkSize = new(14, 14);
    private static readonly Color BoxColour = new(0.75f, 0.75f, 0.75f);
    private static readonly Rect2 Box = new(2.5f, 2.5f, 9, 9);
    private static readonly Vector2[] Tick = [new(2, 7), new(5, 11), new(12, 3)];
    private static readonly Vector2[] CrossDown = [new(3, 3), new(11, 11)];
    private static readonly Vector2[] CrossUp = [new(3, 11), new(11, 3)];

    private CriterionMark _mark;

    /// <summary>A mark that lets the pointer through, like the ticket's text.</summary>
    public CriterionMarkView()
    {
        CustomMinimumSize = MarkSize;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>What is shown now.</summary>
    public CriterionMark Mark
    {
        get => _mark;
        set
        {
            _mark = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        switch (_mark)
        {
            case CriterionMark.NotChecked:
                DrawRect(Box, BoxColour, filled: false);
                break;
            case CriterionMark.Met:
                DrawPolyline(Tick, MetColour, LineWidth);
                break;
            case CriterionMark.NotMet:
                DrawPolyline(CrossDown, NotMetColour, LineWidth);
                DrawPolyline(CrossUp, NotMetColour, LineWidth);
                break;
            default:
                throw new InvalidOperationException($"a criterion mark without a drawing: {_mark}");
        }
    }
}
