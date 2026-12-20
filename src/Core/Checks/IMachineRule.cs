using System.Collections.Generic;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// One kind of problem the machine check can find. A rule is one small class: a new kind of problem is a new rule in the list the conditions carry
/// (<see cref="MachineConditions.With"/>), and no existing rule or part type changes. A rule that belongs to one kind of part says so in
/// <see cref="Applies"/>, from the part's own data (<c>Part.Kind</c>), not from a <c>switch</c> on the kind.
/// </summary>
public interface IMachineRule
{
    /// <summary>True when the rule has anything to say about <paramref name="part"/>.</summary>
    bool Applies(FittedPart part);

    /// <summary>The problems <paramref name="part"/> has under this rule, worked out now from <paramref name="part"/> and <paramref name="conditions"/>; nothing is stored.</summary>
    /// <param name="part">The fitted part being asked.</param>
    /// <param name="conditions">What the part is told about its surroundings: the rules, the models, and the part it is fitted in.</param>
    IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions);
}
