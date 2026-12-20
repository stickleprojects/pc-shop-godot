using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PcShop.Core.Checks;

/// <summary>
/// What the machine-check command prints for one machine and the exit code it gives (R12): the errors, then the notes, each on its own line with the part named.
/// Any error makes the exit code non-zero; notes are printed and never fail it.
/// </summary>
public sealed class MachineReport
{
    /// <summary>The exit code for a machine with no errors, however many notes it has.</summary>
    public const int Valid = 0;

    /// <summary>The exit code for a machine with at least one error.</summary>
    public const int Invalid = 1;

    private MachineReport(string text, int exitCode, int errors, int notes)
    {
        Text = text;
        ExitCode = exitCode;
        Errors = errors;
        Notes = notes;
    }

    /// <summary>The report as printed: a heading with the counts, then each error and each note on a line.</summary>
    public string Text { get; }

    /// <summary>0 when the machine has no errors, 1 otherwise.</summary>
    public int ExitCode { get; }

    /// <summary>How many errors the machine has.</summary>
    public int Errors { get; }

    /// <summary>How many notes the machine has.</summary>
    public int Notes { get; }

    /// <summary>The report of the machine called <paramref name="subject"/> (the job file) with the findings <paramref name="problems"/>.</summary>
    public static MachineReport Of(string subject, IReadOnlyList<MachineProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(problems);
        var errors = problems.Where(problem => problem.Severity == Severity.Error).ToList();
        var notes = problems.Where(problem => problem.Severity == Severity.Note).ToList();
        var lines = new List<string> { $"{subject}: {Count(errors.Count, "error")}, {Count(notes.Count, "note")}" };
        lines.AddRange(errors.Select(problem => Line("error", problem)));
        lines.AddRange(notes.Select(problem => Line("note", problem)));
        return new MachineReport(string.Join(Environment.NewLine, lines), errors.Count == 0 ? Valid : Invalid, errors.Count, notes.Count);
    }

    private static string Line(string label, MachineProblem problem) => $"{label}: {problem.Part} {problem.Message}";

    private static string Count(int count, string what) => $"{count.ToString(CultureInfo.InvariantCulture)} {what}{(count == 1 ? string.Empty : "s")}";
}
