using System.Linq;
using PcShop.Core.Bios;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>R6, AC6 (Kieron's playthrough, 21 Dec 2026: "it should still post and report those as failing"): a machine with both drives' cables off still starts, and its POST screen reports each drive as not found.</summary>
public class MissingDrivesStartTests
{
    // the first job has a hard disk and a floppy drive
    private const int DrivesOfTheFirstJob = 2;

    private static void PullDrivesOut(Chassis.Machine machine, params string[] cables)
    {
        machine.OpenChassis();
        foreach (var plug in cables.SelectMany(id => machine.CableOf(id).Plugs.Skip(1)))
        {
            Assert.Null(machine.TryUnplug(plug));
        }
    }

    [Theory]
    [InlineData("floppy-ribbon", "disk-ribbon")]
    [InlineData("drive-power")]
    public void With_both_drives_cables_off_the_machine_starts_with_a_picture_and_starts_from_no_disk(params string[] cables)
    {
        var shop = CableTestData.Wired();
        PullDrivesOut(shop.Machine, cables);

        var result = shop.Machine.Board().Post();

        Assert.True(result.Boots);
        Assert.True(result.ShowsPicture);
        Assert.Null(result.StartsFrom);
        Assert.False(shop.Machine.Disk().IsFound);
        Assert.False(shop.Machine.Floppy().IsFound);
    }

    [Theory]
    [InlineData("floppy-ribbon", "disk-ribbon")]
    [InlineData("drive-power")]
    public void With_both_drives_cables_off_the_post_screen_shows_each_drive_as_not_found_and_the_other_lines_as_before(params string[] cables)
    {
        var shop = CableTestData.Wired();
        var machine = shop.Machine;
        var before = shop.Data.Post.For(machine.Chassis.HardDisks, machine.Chassis.FloppyDrives);
        PullDrivesOut(machine, cables);

        var after = shop.Data.Post.For(machine.Chassis.HardDisks, machine.Chassis.FloppyDrives);

        var changed = Enumerable.Range(0, after.Lines.Count).Where(index => after.Lines[index] != before.Lines[index]).ToList();
        Assert.Equal(DrivesOfTheFirstJob, changed.Count);
        Assert.All(changed, index => Assert.Contains("not found", after.Lines[index], System.StringComparison.Ordinal));
        Assert.Equal(before.Prompt, after.Prompt);
        Assert.Equal(before.MemoryLine, after.MemoryLine);
    }
}
