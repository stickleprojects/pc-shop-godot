using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>A part the job puts in a slot of another part (the machine's case, or a part fitted in it), with the parts it holds in its own slots.</summary>
/// <param name="Part">The part, read from its own data.</param>
/// <param name="Slot">The slot's name, a point in the model of the part it goes in (<c>slot.bay_525_upper</c>).</param>
/// <param name="Parts">The parts in this part's own slots (the power supply's fan), each with its slot, in the order of the job; none for most parts.</param>
public sealed record FittedPart(Part Part, string Slot, IReadOnlyList<FittedPart> Parts);
