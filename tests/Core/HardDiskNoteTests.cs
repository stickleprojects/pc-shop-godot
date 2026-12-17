using System.IO;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC10 (R10): the shipped hard disk with its cage in the upper bay is larger than standard and that is a note, not an error; a second drive in the lower bay is an error from the room check.</summary>
public class HardDiskNoteTests
{
    private const string UpperBay = "slot.bay_525_upper";
    private const string LowerBay = "slot.bay_525_lower";
    private const string DiskName = $"base/hard-disk/hd40 (in {UpperBay} of base/case/at-desktop)";

    private static MachineConditions Shipped() =>
        MachineConditions.Standard(
            MachineRules.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "data", "machine_rules.json"))).Value,
            id => GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "model.glb")), id).Value);

    private static FittedPart WithSecondDrive()
    {
        var machine = ShopTests.Shipped().Parts.Build;
        var disk = machine.Parts.Single(part => part.Part.Kind == "hard-disk");
        return machine with { Parts = [.. machine.Parts, disk with { Slot = LowerBay }] };
    }

    [Fact]
    public void The_hard_disk_in_the_upper_bay_gets_a_note_and_no_size_or_opening_error()
    {
        var problems = ShopTests.Shipped().Parts.Build.Problems(Shipped()).Where(problem => problem.Part == DiskName).ToList();
        var note = Assert.Single(problems, problem => problem.Kind == SizeNoteRule.Kind);
        Assert.Equal(Severity.Note, note.Severity);
        Assert.DoesNotContain(problems, problem => problem.Kind == OpeningRule.Kind);
        Assert.DoesNotContain(problems, problem => problem.Kind == CollisionRule.Kind && problem.Severity == Severity.Error && problem.Message.Contains("slot.bay_525_lower"));
    }

    [Fact]
    public void A_second_drive_in_the_lower_bay_is_an_error_from_the_room_check_naming_both()
    {
        var problems = WithSecondDrive().Problems(Shipped()).Where(problem => problem.Kind == CollisionRule.Kind && problem.Part == DiskName).ToList();
        var error = Assert.Single(problems);
        Assert.Equal(Severity.Error, error.Severity);
        Assert.Contains($"runs into base/hard-disk/hd40 (in {LowerBay} of base/case/at-desktop)", error.Message);
    }

    [Fact]
    public void The_report_prints_the_hard_disks_note()
    {
        var notes = ShopTests.Shipped().Parts.Build.Problems(Shipped()).Where(problem => problem.Severity == Severity.Note).ToList();
        var report = MachineReport.Of("data/first_job.json", notes);
        Assert.Equal(MachineReport.Valid, report.ExitCode);
        Assert.Contains($"note: {DiskName} is larger than the standard size for a 'drive-5.25' slot", report.Text);
    }
}
