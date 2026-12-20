using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;

namespace PcShop.Core.Checks;

/// <summary>
/// Every part of a library asked for its own problems (change 0034), each as a part with nothing fitted, whether or not a job uses it. Only the parts with findings are
/// reported, so a clean library adds nothing.
/// </summary>
public sealed class PartSweep
{
    private PartSweep(string text, int exitCode)
    {
        Text = text;
        ExitCode = exitCode;
    }

    /// <summary>The report of each part that has a finding (<see cref="MachineReport"/>, the part's id as its subject); empty when none has.</summary>
    public string Text { get; }

    /// <summary>1 when a part has an error, or a shipped part has a figure that is not typical; 0 otherwise.</summary>
    public int ExitCode { get; }

    /// <summary>Asks the parts <paramref name="ids"/> of <paramref name="catalogue"/>, or gives the error of the first that cannot be read.</summary>
    /// <param name="ids">The parts to ask.</param>
    /// <param name="catalogue">Reads each part.</param>
    /// <param name="conditions">The models and the rules that can be asked of a part on its own (<see cref="MachineConditions.PerPart"/>).</param>
    /// <param name="shipped">The ids of the shipped library's parts, whose typical-power notes fail.</param>
    public static ModelDataResult<PartSweep> Of(IEnumerable<string> ids, PartCatalogue catalogue, MachineConditions conditions, IReadOnlySet<string> shipped)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(shipped);
        var reports = new List<string>();
        var exitCode = MachineReport.Valid;
        foreach (var id in ids)
        {
            var part = catalogue.Find(id);
            if (!part.IsValid)
            {
                return ModelDataResult<PartSweep>.Fail(part.Error!);
            }

            var problems = new FittedPart(part.Value, string.Empty, [], []).Problems(conditions);
            if (problems.Count == 0)
            {
                continue;
            }

            var report = MachineReport.Of(id, problems);
            reports.Add(report.Text);
            var untypical = shipped.Contains(id) && problems.Any(problem => problem.Kind == TypicalPowerRule.Kind);
            exitCode = Math.Max(exitCode, untypical ? MachineReport.Invalid : report.ExitCode);
        }

        return ModelDataResult<PartSweep>.Ok(new PartSweep(string.Join(Environment.NewLine, reports), exitCode));
    }
}
