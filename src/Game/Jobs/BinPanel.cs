using Godot;
using PcShop.Game.Display;

namespace PcShop.Game.Jobs;

/// <summary>
/// The bin (R6): a panel a dead card is dropped on to be gone from the bench. The drop itself is the card's (a later milestone); the panel is where it lands.
/// Hovered with a tool that works on it, its border is drawn in the hover outline's colour (<see cref="Outlines.HighlightColour"/>), twice as thick.
/// </summary>
public partial class BinPanel : PanelContainer
{
    private const string PanelStyle = "panel";
    private const int HighlightBorder = 2;

    private StyleBoxFlat? _style;
    private Color _idleColour;
    private int _idleBorder;
    private bool _highlighted;

    /// <summary>True while the bin is drawn as hovered.</summary>
    public bool Highlighted
    {
        get => _highlighted;
        set
        {
            _highlighted = value;
            ApplyBorder();
        }
    }

    /// <summary>The colour the border is drawn in now.</summary>
    public Color BorderColour => Style.BorderColor;

    /// <summary>The panel's own background colour.</summary>
    public Color FillColour => Style.BgColor;

    private StyleBoxFlat Style
    {
        get
        {
            if (_style is null)
            {
                // an own copy, so the tool bar's and the tray's panels (the same sub-resource) keep their border
                _style = (StyleBoxFlat)GetThemeStylebox(PanelStyle).Duplicate();
                _idleColour = _style.BorderColor;
                _idleBorder = _style.BorderWidthLeft;
                AddThemeStyleboxOverride(PanelStyle, _style);
            }

            return _style;
        }
    }

    /// <summary>True when the screen position <paramref name="point"/> is over the bin.</summary>
    public bool Contains(Vector2 point) => Visible && GetGlobalRect().HasPoint(point);

    private void ApplyBorder()
    {
        var style = Style;
        style.BorderColor = Highlighted ? Outlines.HighlightColour : _idleColour;
        var width = Highlighted ? HighlightBorder : _idleBorder;
        style.BorderWidthLeft = width;
        style.BorderWidthTop = width;
        style.BorderWidthRight = width;
        style.BorderWidthBottom = width;
    }
}
