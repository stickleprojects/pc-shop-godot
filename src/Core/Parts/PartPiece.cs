using System.Collections.Generic;

namespace PcShop.Core.Parts;

/// <summary>
/// A part held in its parent's folder: a labelled node of the parent's own model that is a part of its own, with its own box and its own slots (the ISA slot on a motherboard).
/// It has no folder, price, <c>fits</c> or id of its own: its id is the parent's, then <see cref="Separator"/>, then the node (<c>base/motherboard/mb386#isa_slot</c>), used in messages.
/// Its box and its place are not in the data: they are the node's own, read from the parent's model (R11). The parent's own box is its model without its pieces.
/// </summary>
/// <param name="Node">The name of the labelled node in the parent's model that is the piece.</param>
/// <param name="Name">What the player sees when the piece is under the pointer.</param>
/// <param name="Slots">The slots the piece has, where other parts go in it; they are the piece's and not the parent's own.</param>
public sealed record PartPiece(string Node, string Name, IReadOnlyList<PartSlot> Slots)
{
    /// <summary>What stands between the parent's id and the node in a piece's id.</summary>
    public const char Separator = '#';

    /// <summary>The id of the piece at <paramref name="node"/> of the part <paramref name="parentId"/>.</summary>
    public static string IdOf(string parentId, string node) => $"{parentId}{Separator}{node}";

    /// <summary>The id of the part a piece id belongs to; an id that is not a piece's comes back as it is.</summary>
    public static string ParentOf(string id) => id.Split(Separator)[0];
}
