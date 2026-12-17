using System;

namespace PcShop.Core;

/// <summary>The card kinds the game knows, by the id the data uses (docs/shop-data.md).</summary>
public static class CardKinds
{
    /// <summary>The kind of part that is a graphics card, as the part ids name it (<c>base/graphics-card/vga16</c>).</summary>
    public const string GraphicsCardKindId = "graphics-card";

    /// <summary>The id of <see cref="CardKind.Vga"/> in the data.</summary>
    public const string VgaId = "vga";

    /// <summary>The kind with the id <paramref name="id"/>, or null when the game knows none.</summary>
    public static CardKind? FromId(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id == VgaId ? CardKind.Vga : null;
    }
}
