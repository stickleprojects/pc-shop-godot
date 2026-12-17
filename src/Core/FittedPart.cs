using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>A part the job puts in a slot of another part (the machine's case, or a part fitted in it; the case itself is the root and has no slot), with the parts it holds in its own slots.</summary>
/// <param name="Part">The part, read from its own data.</param>
/// <param name="Slot">The slot's name, a point in the model of the part it goes in (<c>slot.bay_525_upper</c>).</param>
/// <param name="Parts">The parts in this part's own slots (the motherboard's card, the power supply's fan), each with its slot, in the order of the job; none for most parts.</param>
/// <param name="Faults">What is wrong with this part, as the job says (a card's dead chip); the job holds it because it describes this customer's part and not the model. Empty for most parts.</param>
public sealed record FittedPart(Part Part, string Slot, IReadOnlyList<FittedPart> Parts, IReadOnlyList<CardFault> Faults);
