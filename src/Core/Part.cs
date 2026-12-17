using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>A part's facts, as its <c>part.json</c> gives them (docs/model-data.md): what the player sees, what it fits, what its kind needs and what slots it has.</summary>
/// <param name="Id">The part's id, <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;</c> (<see cref="PartId"/>).</param>
/// <param name="Name">What the player sees: the hover name.</param>
/// <param name="Fits">The kind of slot the part goes in (<c>drive-5.25</c>); null for a case, which is not fitted in anything.</param>
/// <param name="Facts">The numbers its kind requires, by name (<see cref="PartKinds"/>): a hard disk's <c>megabytes</c>, a fan's <c>volumeDb</c>, a case's <c>noiseReductionDb</c>.</param>
/// <param name="Slots">The slots the part itself has, where other parts go in it; none for most parts.</param>
/// <param name="Price">What the part costs in pounds, when it can be bought; null otherwise.</param>
/// <param name="Words">The texts its kind requires, by name: a graphics card's <c>cardKind</c>.</param>
/// <param name="Power">What the part draws or supplies on each rail, with the source of each figure; null when it gives none. Nothing in play reads it yet.</param>
public sealed record Part(string Id, string Name, string? Fits, IReadOnlyDictionary<string, double> Facts, IReadOnlyList<PartSlot> Slots, int? Price = null, IReadOnlyDictionary<string, string>? Words = null, PartPower? Power = null)
{
    /// <summary>The texts its kind requires, by name; empty for a kind with none.</summary>
    public IReadOnlyDictionary<string, string> TextFacts => Words ?? new Dictionary<string, string>();

    /// <summary>The kind of part, from its id (<c>hard-disk</c>).</summary>
    public string Kind => PartId.KindOf(Id);
}
