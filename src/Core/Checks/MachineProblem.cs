using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>How serious a finding of the machine check is.</summary>
public enum Severity
{
    /// <summary>The machine is not put together properly: the command fails.</summary>
    Error,

    /// <summary>Worth telling whoever made the part or the case, and not wrong: printed, and never fails the command.</summary>
    Note,
}

/// <summary>One finding of the machine check: which part, what kind of finding, and what is wrong in words that tell whoever made the part or the job what to fix.</summary>
/// <param name="Part">The part, by its id and where it is fitted (<c>base/hard-disk/hd40 (in slot.bay_525_upper of base/case/at-desktop)</c>).</param>
/// <param name="Kind">The kind of finding, named by the rule that found it (<c>opening</c>).</param>
/// <param name="Message">What is wrong, with the size or amount found against the one allowed.</param>
/// <param name="Severity">Whether it makes the machine invalid.</param>
public sealed record MachineProblem(string Part, string Kind, string Message, Severity Severity);
