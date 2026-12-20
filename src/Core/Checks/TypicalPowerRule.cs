using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// The part's own power figures against the typical ranges (<see cref="TypicalPower"/>). A figure outside its range, or with none recorded, is a note and never
/// an error: a part author is told, and the machine is still allowed.
/// </summary>
public sealed class TypicalPowerRule : IMachineRule
{
    /// <summary>The kind of a finding of this rule.</summary>
    public const string Kind = "typical-power";

    private readonly TypicalPower _ranges;

    /// <summary>The rule that judges by <paramref name="ranges"/>.</summary>
    public TypicalPowerRule(TypicalPower ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        _ranges = ranges;
    }

    /// <inheritdoc />
    public bool Applies(FittedPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part.Part.Power is not null;
    }

    /// <inheritdoc />
    public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(conditions);
        var name = conditions.NameOf(part);
        return _ranges.Outside(part.Part).Select(found => new MachineProblem(name, Kind, Message(part.Part.Kind, found), Severity.Note)).ToList();
    }

    private static string Message(string partKind, PowerOutlier found)
    {
        var verb = found.Direction == PowerDirection.Draws ? "draws" : "supplies";
        var figure = $"{verb} {MachineText.Amps(found.Amps)} on {found.Rail}";
        return found.Missing switch
        {
            MissingRange.Kind => $"{figure}, and no typical range is recorded for the kind '{partKind}'",
            MissingRange.Direction => $"{figure}, and no typical range is recorded for the direction: a {partKind} that {verb}",
            MissingRange.Rail => $"{figure}, and no typical range is recorded for the rail {found.Rail} of a {partKind} that {verb}",
            _ => $"{figure}, outside the typical {MachineText.Amps(found.Range!.Min)} to {MachineText.Amps(found.Range.Max)} for a {partKind}",
        };
    }
}
