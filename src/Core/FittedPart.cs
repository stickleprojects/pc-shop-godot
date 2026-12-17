namespace PcShop.Core;

/// <summary>A part the job puts in a slot of the machine's case.</summary>
/// <param name="Part">The part, read from its own data.</param>
/// <param name="Slot">The slot's name, a point in the case's model (<c>slot.bay_525_upper</c>).</param>
public sealed record FittedPart(Part Part, string Slot);
