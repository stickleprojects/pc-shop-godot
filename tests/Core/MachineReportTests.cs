using System;
using System.Collections.Generic;
using PcShop.Core.Checks;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC12 (R12), the text and exit code of the command's report: errors fail it, notes are printed and never do.</summary>
public class MachineReportTests
{
    private const string Subject = "data/job.json";
    private static readonly MachineProblem Error = new("a/b/c", "opening", "is too big", Severity.Error);
    private static readonly MachineProblem Note = new("d/e/f (in slot.x of g/h/i)", "larger-than-standard", "is larger than standard", Severity.Note);

    [Fact]
    public void A_machine_with_no_findings_passes_and_says_so()
    {
        var report = MachineReport.Of(Subject, []);
        Assert.Equal(MachineReport.Valid, report.ExitCode);
        Assert.Equal("data/job.json: 0 errors, 0 notes", report.Text);
    }

    [Fact]
    public void An_error_fails_the_command_and_is_printed_before_the_notes()
    {
        var report = MachineReport.Of(Subject, [Note, Error]);
        Assert.Equal(MachineReport.Invalid, report.ExitCode);
        Assert.Equal(
            string.Join(Environment.NewLine, "data/job.json: 1 error, 1 note", "error: a/b/c is too big", "note: d/e/f (in slot.x of g/h/i) is larger than standard"),
            report.Text);
        Assert.Equal(1, report.Errors);
        Assert.Equal(1, report.Notes);
    }

    [Fact]
    public void Notes_alone_are_printed_and_do_not_fail()
    {
        var report = MachineReport.Of(Subject, new List<MachineProblem> { Note, Note });
        Assert.Equal(MachineReport.Valid, report.ExitCode);
        Assert.StartsWith("data/job.json: 0 errors, 2 notes", report.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_report_needs_a_subject_and_findings()
    {
        Assert.Throws<ArgumentNullException>(() => MachineReport.Of(null!, []));
        Assert.Throws<ArgumentNullException>(() => MachineReport.Of(Subject, null!));
    }
}
