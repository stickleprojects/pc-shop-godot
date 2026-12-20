using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Checks;

namespace PcShop.Core.Parts;

/// <summary>A part the job puts in a slot of another part (the machine's case, or a part fitted in it; the case itself is the root and has no slot), with the parts it holds in its own slots.</summary>
/// <param name="Part">The part, read from its own data.</param>
/// <param name="Slot">The slot's name, a point in the model of the part it goes in (<c>slot.bay_525_upper</c>).</param>
/// <param name="Parts">The parts in this part's own slots (the motherboard's card, the power supply's fan), each with its slot, in the order of the job; none for most parts.</param>
/// <param name="Faults">What is wrong with this part, as the job says (a card's dead chip); the job holds it because it describes this customer's part and not the model. Empty for most parts.</param>
public sealed record FittedPart(Part Part, string Slot, IReadOnlyList<FittedPart> Parts, IReadOnlyList<CardFault> Faults)
{
    /// <summary>
    /// The problems and notes this part has, then those of each part fitted in it, down the tree (R2): every rule the conditions carry that applies to the part is
    /// asked, and the conditions go down with this part as the holder. Nothing is stored; each call works the answer out again (R8).
    /// </summary>
    /// <param name="conditions">What the part is told: the rules' data, the models and the rules to check by.</param>
    public IReadOnlyList<MachineProblem> Problems(MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        var found = conditions.Checks.Where(rule => rule.Applies(this)).SelectMany(rule => rule.Problems(this, conditions)).ToList();
        var inside = conditions.Within(this);
        foreach (var part in Parts)
        {
            found.AddRange(part.Problems(inside));
        }

        return found;
    }
}
