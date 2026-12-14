using Godot;

namespace PcShop.Game;

/// <summary>The bin (R6): a panel a dead card is dropped on to be gone from the bench. The drop itself is the card's (a later milestone); the panel is where it lands.</summary>
public partial class BinPanel : PanelContainer
{
    /// <summary>True when the screen position <paramref name="point"/> is over the bin.</summary>
    public bool Contains(Vector2 point) => Visible && GetGlobalRect().HasPoint(point);
}
