using System.Collections.Generic;
using PcShop.Core.Boot;
using PcShop.Core.Cables;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;
using PcShop.Domain.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The parts that own connectors (change 0038): what makes two of them equal, and the copy each machine has of its own.</summary>
public class OwnersTests
{
    private const int Megabytes = 40;
    private const int Kilobytes = 1440;
    private static readonly ConnectorSpec[] Specs = [new("header", "k", "connector.header", true, [], "Header")];

    private static HardDisk Disk(IReadOnlyList<ConnectorSpec>? specs = null, int megabytes = Megabytes, UnitId? unit = null) => new(megabytes, specs) { Unit = unit ?? Own };

    private static FloppyDrive Floppy(IReadOnlyList<ConnectorSpec>? specs = null, int kilobytes = Kilobytes, UnitId? unit = null) => new(kilobytes, specs) { Unit = unit ?? Own };

    private static DriveControllerCard Controller(IReadOnlyList<ConnectorSpec>? specs = null, IReadOnlyList<string>? draws = null) => new(specs, draws) { Unit = Own };

    private static readonly UnitId Own = TestMachines.NewUnit();

    [Fact]
    public void A_disk_is_its_part_and_its_size_and_a_floppy_what_its_disk_holds_whatever_is_plugged_in()
    {
        Assert.Equal(Disk(Specs), Disk());
        Assert.NotEqual(Disk(), Disk(unit: TestMachines.NewUnit()));
        Assert.NotEqual(Floppy(), Floppy(unit: TestMachines.NewUnit()));
        Assert.Equal(Disk(Specs).GetHashCode(), Disk().GetHashCode());
        Assert.NotEqual(Disk(), Disk(megabytes: Megabytes + 1));
        Assert.False(Disk().Equals(null));
        Assert.Equal(Floppy(Specs), Floppy());
        Assert.Equal(Floppy(Specs).GetHashCode(), Floppy().GetHashCode());
        Assert.NotEqual(Floppy(), Floppy(kilobytes: Kilobytes + 1));
        Assert.False(Floppy().Equals(null));
    }

    [Fact]
    public void A_fresh_copy_has_connectors_of_its_own_that_are_empty()
    {
        var disk = Disk(Specs);
        var floppy = Floppy(Specs);
        var card = Controller(Specs, ["+5V"]);

        Assert.NotSame(disk.Connectors[0], disk.Fresh().Connectors[0]);
        Assert.NotSame(floppy.Connectors[0], floppy.Fresh().Connectors[0]);
        var copy = Assert.IsType<DriveControllerCard>(card.Fresh());
        Assert.NotSame(card.Connectors[0], copy.Connectors[0]);
        Assert.Equal(["+5V"], copy.Rails);
        Assert.Same(Card.WorkingVga, Card.WorkingVga.Fresh());
        Assert.Equal(disk, disk.Fresh());
    }

    [Fact]
    public void The_same_controller_card_is_equal_to_itself_and_a_part_with_no_connectors_is_always_plugged_in()
    {
        Assert.Equal(Controller(), Controller(Specs));
        Assert.Equal(Controller().GetHashCode(), Controller(Specs).GetHashCode());
        Assert.False(Controller().Equals(null));
        Assert.True(((IConnectorOwner)Disk()).IsPluggedIn);
        Assert.True(new PowerSupply(null) { Unit = Own }.Connectors.Count == 0);
        Assert.Single(new PowerSupply(null, connectors: Specs) { Unit = Own }.Connectors);
    }
}
