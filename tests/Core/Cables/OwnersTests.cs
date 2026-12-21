using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The parts that own connectors (change 0038): what makes two of them equal, and the copy each machine has of its own.</summary>
public class OwnersTests
{
    private const int Megabytes = 40;
    private const int Kilobytes = 1440;
    private static readonly ConnectorSpec[] Specs = [new("header", "k", "connector.header", true, [])];

    [Fact]
    public void A_disk_is_its_size_and_a_floppy_what_its_disk_holds_whatever_is_plugged_in()
    {
        var disk = new HardDisk(Megabytes, Specs);
        var floppy = new FloppyDrive(Kilobytes, Specs);

        Assert.Equal(disk, new HardDisk(Megabytes));
        Assert.Equal(disk.GetHashCode(), new HardDisk(Megabytes).GetHashCode());
        Assert.NotEqual(disk, new HardDisk(Megabytes + 1));
        Assert.False(disk.Equals(null));
        Assert.Equal(floppy, new FloppyDrive(Kilobytes));
        Assert.Equal(floppy.GetHashCode(), new FloppyDrive(Kilobytes).GetHashCode());
        Assert.NotEqual(floppy, new FloppyDrive(Kilobytes + 1));
        Assert.False(floppy.Equals(null));
    }

    [Fact]
    public void A_fresh_copy_has_connectors_of_its_own_that_are_empty()
    {
        var disk = new HardDisk(Megabytes, Specs);
        var floppy = new FloppyDrive(Kilobytes, Specs);
        var card = new DriveControllerCard(Specs, ["+5V"]);

        Assert.NotSame(disk.Connectors[0], disk.Fresh().Connectors[0]);
        Assert.NotSame(floppy.Connectors[0], floppy.Fresh().Connectors[0]);
        var copy = Assert.IsType<DriveControllerCard>(card.Fresh());
        Assert.NotSame(card.Connectors[0], copy.Connectors[0]);
        Assert.Equal(["+5V"], copy.Rails);
        Assert.Same(Card.WorkingVga, Card.WorkingVga.Fresh());
    }

    [Fact]
    public void Every_controller_card_is_equal_to_another_and_a_part_with_no_connectors_is_always_plugged_in()
    {
        Assert.Equal(new DriveControllerCard(), new DriveControllerCard(Specs));
        Assert.Equal(new DriveControllerCard().GetHashCode(), new DriveControllerCard(Specs).GetHashCode());
        Assert.False(new DriveControllerCard().Equals(null));
        Assert.True(((IConnectorOwner)new HardDisk(Megabytes)).IsPluggedIn);
        Assert.True(new PowerSupply(null).Connectors.Count == 0);
        Assert.Single(new PowerSupply(null, connectors: Specs).Connectors);
    }
}
