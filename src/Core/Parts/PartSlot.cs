namespace PcShop.Core.Parts;

/// <summary>A slot a part has: a named point in its model, and the kind of part that goes in it.</summary>
/// <param name="Point">The slot's name, which is also the name of a point in the part's model (<c>slot.fan</c>).</param>
/// <param name="Takes">The kind of slot it is: a part fits it when the part's <c>fits</c> says the same (<c>fan</c>).</param>
public sealed record PartSlot(string Point, string Takes);
