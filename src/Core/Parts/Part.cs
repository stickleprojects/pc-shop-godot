using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;

namespace PcShop.Core.Parts;

/// <summary>A part's facts, as its <c>part.json</c> gives them (docs/model-data.md): what the player sees, what it fits, what its kind needs and what slots it has.</summary>
/// <param name="Id">The part's id, <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> (<see cref="PartId"/>).</param>
/// <param name="Name">What the player sees: the hover name.</param>
/// <param name="Fits">The kind of slot the part goes in (<c>drive-5.25</c>); null for a case, which is not fitted in anything (it goes on the desk, whose kind the chassis names).</param>
/// <param name="Facts">The numbers its kind requires, by name (<see cref="PartKinds"/>): a hard disk's <c>megabytes</c>, a fan's <c>volumeDb</c>, a case's <c>noiseReductionDb</c>.</param>
/// <param name="Slots">The slots the part itself has, where other parts go in it; none for most parts.</param>
/// <param name="Price">What the part costs in pounds, when it can be bought; null otherwise.</param>
/// <param name="Words">The texts its kind requires, by name: a graphics card's <c>cardKind</c>.</param>
/// <param name="Power">What the part draws or supplies on each rail, with the source of each figure; null when it gives none. In play only the names of the rails it draws are read (<see cref="DrawnRails"/>), never the amperes.</param>
/// <param name="Screws">How many screws hold the part in the machine (0 or more; none for a part that is not held by screws); change 0036.</param>
/// <param name="InTheWay">The kinds of slot whose parts must be out before this part can be taken out (<c>isa</c>, <c>power-supply</c>): what holds it down by being in its way; null for most parts (change 0036).</param>
/// <param name="PieceList">The pieces the part holds in its own folder (<see cref="PartPiece"/>); null when it has none. The slots of its pieces are in <paramref name="Slots"/> too, so that whatever asks what a point takes has one list.</param>
/// <param name="ConnectorList">The connectors the part has, where cables plug in; null when it has none.</param>
public sealed record Part(string Id, string Name, string? Fits, IReadOnlyDictionary<string, double> Facts, IReadOnlyList<PartSlot> Slots, int? Price = null, IReadOnlyDictionary<string, string>? Words = null, PartPower? Power = null, IReadOnlyList<PartPiece>? PieceList = null, int Screws = 0, IReadOnlyList<string>? InTheWay = null, IReadOnlyList<ConnectorSpec>? ConnectorList = null)
{
    /// <summary>The kinds of slot whose parts are in this part's way (see <c>InTheWay</c>); empty for most parts.</summary>
    public IReadOnlyList<string> WayKinds => InTheWay ?? [];

    /// <summary>The connectors the part has, where cables plug in (<c>connectors</c> in its <c>part.json</c>); empty for most parts.</summary>
    public IReadOnlyList<ConnectorSpec> Connectors => ConnectorList ?? [];

    /// <summary>The power rails the part draws from (<c>+5V</c>), as its figures name them; none when it gives none. Which rails, not how many amperes: the board feeds a card with the rails it draws (change 0038).</summary>
    public IReadOnlyList<string> DrawnRails => [.. Power?.Draws.Keys ?? []];

    /// <summary>The pieces the part holds in its own folder, each a part of the tree with no id of its own; empty for most parts.</summary>
    public IReadOnlyList<PartPiece> Pieces => PieceList ?? [];

    /// <summary>The names of the nodes of the part's model that are its pieces: its own box is its model without them.</summary>
    public IEnumerable<string> PieceNodes => Pieces.Select(piece => piece.Node);

    /// <summary>The slots the part has itself, not those of its pieces.</summary>
    public IEnumerable<PartSlot> OwnSlots => Slots.Where(slot => PieceHolding(slot.Point) is null);

    /// <summary>The piece that has the slot at <paramref name="point"/>; null when the part has the slot itself, or has none.</summary>
    public PartPiece? PieceHolding(string point) => Pieces.FirstOrDefault(piece => piece.Slots.Any(slot => slot.Point == point));

    /// <summary>True for a piece taken as a part of its own (<see cref="OfPiece"/>): its id has the parent's id, then <see cref="PartPiece.Separator"/>, then the node.</summary>
    public bool IsPiece => Id.Contains(PartPiece.Separator, System.StringComparison.Ordinal);

    /// <summary>The <paramref name="piece"/> of this part as a part of the tree: its id, its name, its own slots, and no folder, price or <c>fits</c> of its own.</summary>
    public Part OfPiece(PartPiece piece)
    {
        System.ArgumentNullException.ThrowIfNull(piece);
        return new Part(PartPiece.IdOf(Id, piece.Node), piece.Name, null, new Dictionary<string, double>(), piece.Slots);
    }

    /// <summary>The texts its kind requires, by name; empty for a kind with none.</summary>
    public IReadOnlyDictionary<string, string> TextFacts => Words ?? new Dictionary<string, string>();

    /// <summary>The kind of part, from its id (<c>hard-disk</c>).</summary>
    public string Kind => PartId.KindOf(PartPiece.ParentOf(Id));
}
