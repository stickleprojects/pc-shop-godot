using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// The power fitted parts draw against what the power supply gives, rail by rail (R7). It applies to a part that holds a power supply (the case): each part's
/// draw is its own plus that of the parts fitted in it, the drives are summed against the supply and not against the motherboard, and a rail drawn over what the
/// supply supplies is an error. A part with no power figure draws nothing, and says nothing. Worked out at each ask from the figures (R8); nothing is stored.
/// </summary>
public sealed class PowerRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "power";

    /// <inheritdoc />
    public bool Applies(FittedPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part.Parts.Any(IsSupply);
    }

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);

        var supplies = part.Parts.Where(IsSupply).ToList();
        var inside = conditions.Within(part);
        var name = inside.NameOf(supplies[0]);
        return PartPower.Rails
            .Select(rail => (Rail: rail, Drawn: part.Parts.Sum(fitted => Drawn(fitted, rail)), Supplied: supplies.Sum(supply => supply.Part.Power!.Supplies.GetValueOrDefault(rail)?.Amps ?? 0)))
            .Where(rail => rail.Drawn > rail.Supplied)
            .Select(rail => new MachineProblem(name, Kind, $"cannot carry what is fitted on {rail.Rail}: {MachineText.Amps(rail.Drawn)} drawn against {MachineText.Amps(rail.Supplied)} supplied", Severity.Error));
    }

    private static bool IsSupply(FittedPart part) => part.Part.Power is { Supplies.Count: > 0 };

    // A part's draw on a rail: its own and that of every part fitted in it. A part with no figure draws nothing.
    private static double Drawn(FittedPart part, string rail) =>
        (part.Part.Power?.Draws.GetValueOrDefault(rail)?.Amps ?? 0) + part.Parts.Sum(inner => Drawn(inner, rail));
}
