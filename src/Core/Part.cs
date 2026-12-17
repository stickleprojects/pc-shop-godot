using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>A part's facts, as its <c>part.json</c> gives them (docs/model-data.md): what the player sees, what it fits, what its kind needs and what slots it has.</summary>
/// <param name="Id">The part's id, <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> (<see cref="PartId"/>).</param>
/// <param name="Name">What the player sees: the hover name.</param>
/// <param name="Fits">The kind of slot the part goes in (<c>drive-5.25</c>).</param>
/// <param name="Facts">The facts its kind requires, by name (<see cref="PartKinds"/>): a hard disk's <c>megabytes</c>, a fan's <c>volumeDb</c>.</param>
/// <param name="Slots">The slots the part itself has, where other parts go in it; none for most parts.</param>
public sealed record Part(string Id, string Name, string Fits, IReadOnlyDictionary<string, double> Facts, IReadOnlyList<PartSlot> Slots)
{
    /// <summary>The kind of part, from its id (<c>hard-disk</c>).</summary>
    public string Kind => PartId.KindOf(Id);
}
