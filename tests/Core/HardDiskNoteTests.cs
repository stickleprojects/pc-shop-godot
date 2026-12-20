using System.IO;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC10 (R10), as 0026 leaves it (AC26): the shipped hard disk stands in its own drive cage in the upper bay and gets no note; the cage is larger than standard and that is a note, not an error; a second cage in the lower bay is an error from the room check.</summary>
public class HardDiskNoteTests
{
    private const string UpperBay = "slot.bay_525_upper";
    private const string LowerBay = "slot.bay_525_lower";
    private const string DiskName = "base/hard-disk/hd40 (in slot.drive_35 of base/drive-cage/cage525)";
    private const string CageName = $"base/drive-cage/cage525 (in {UpperBay} of base/case/at-desktop)";

    internal static MachineConditions Shipped() =>
        MachineConditions.Standard(
            MachineRules.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "machine_rules.json"))).Value,
            id => GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "model.glb")), id).Value, TestParts.Ranges);

    private static FittedPart WithSecondCage()
    {
        var machine = ShopTests.Shipped().Parts.Build;
        var cage = machine.Parts.Single(part => part.Part.Kind == "drive-cage");
        return machine with { Parts = [.. machine.Parts, cage with { Slot = LowerBay, Parts = [] }] };
    }

    [Fact]
    public void The_hard_disk_in_its_cage_gets_no_note_and_no_error_and_the_cage_gets_the_size_note()
    {
        var problems = ShopTests.Shipped().Parts.Build.Problems(Shipped()).ToList();
        Assert.DoesNotContain(problems, problem => problem.Part.Contains("hard-disk", System.StringComparison.Ordinal));
        var note = Assert.Single(problems, problem => problem.Part == CageName && problem.Kind == SizeNoteRule.Kind);
        Assert.Equal(Severity.Note, note.Severity);
        Assert.DoesNotContain(problems, problem => problem.Severity == Severity.Error);
    }

    [Fact]
    public void A_second_cage_in_the_lower_bay_is_an_error_from_the_room_check_naming_both()
    {
        var problems = WithSecondCage().Problems(Shipped()).Where(problem => problem.Kind == CollisionRule.Kind && problem.Part == CageName).ToList();
        var error = Assert.Single(problems);
        Assert.Equal(Severity.Error, error.Severity);
        Assert.Contains($"runs into base/drive-cage/cage525 (in {LowerBay} of base/case/at-desktop)", error.Message);
    }

    [Fact]
    public void The_report_prints_the_cages_note_and_none_for_the_hard_disk()
    {
        var notes = ShopTests.Shipped().Parts.Build.Problems(Shipped()).Where(problem => problem.Severity == Severity.Note).ToList();
        var report = MachineReport.Of("data/first_job.json", notes);
        Assert.Equal(MachineReport.Valid, report.ExitCode);
        Assert.Contains($"note: {CageName} is larger than the standard size for a 'drive-5.25' slot", report.Text);
        Assert.DoesNotContain($"note: {DiskName}", report.Text, System.StringComparison.Ordinal);
    }
}
