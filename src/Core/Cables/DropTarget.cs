namespace PcShop.Core.Cables;

/// <summary>What a plug was dropped on: the three cases a drop has that the click's hit decides.</summary>
public enum DropTarget
{
    /// <summary>A connector of a part.</summary>
    Connector,

    /// <summary>A part that is not a connector.</summary>
    Part,

    /// <summary>Nothing: empty space.</summary>
    Space,
}
