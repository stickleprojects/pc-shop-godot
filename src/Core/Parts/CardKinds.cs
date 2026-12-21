using System;
using System.Collections.Generic;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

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

    /// <summary>The card in <paramref name="fitted"/>, with its faults, or null when it is not a card the game knows. The one place a card is made from a part (ADR 0004): the kind of part decides which class.</summary>
    public static IIsaCard? IsaCardFrom(FittedPart fitted)
    {
        ArgumentNullException.ThrowIfNull(fitted);
        return fitted.Part.Kind switch
        {
            GraphicsCardKindId => CardFrom(fitted.Part, fitted.Faults),
            DriveControllerCard.KindId => new DriveControllerCard(fitted.Part.Connectors, fitted.Part.DrawnRails),
            _ => null,
        };
    }

    /// <summary>The card <paramref name="part"/> is, with <paramref name="faults"/>, or null when it is not a card the game knows. The one place a card is made from a part (ADR 0004).</summary>
    public static Card? CardFrom(Part part, IReadOnlyList<CardFault> faults)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part.TextFacts.TryGetValue(PartKinds.CardKindFact, out var id) && FromId(id) is { } kind ? new Card(kind, faults, part.DrawnRails) : null;
    }
}
