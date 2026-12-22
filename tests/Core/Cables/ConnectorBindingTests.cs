using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Which owner of connectors each part of the scene is (change 0038), on the shipped first job and on a machine with two disks of one model.</summary>
public class ConnectorBindingTests
{
    private sealed class Owner(params Connector[] connectors) : IConnectorOwner
    {
        public IReadOnlyList<Connector> Connectors { get; } = connectors;
    }

    private static ConnectorSpec Spec(string id, string kind) => new(id, kind, "connector." + id, IsSource: false, [], id);

    private static Owner OwnerOf(params ConnectorSpec[] specs) => new([.. specs.Select(spec => spec.Make())]);

    [Fact]
    public void Each_part_with_connectors_takes_the_owner_that_has_them_and_a_part_without_gets_minus_one()
    {
        var disk = new[] { Spec("ribbon", ConnectorKinds.DiskRibbon), Spec("power", ConnectorKinds.DrivePowerMolex) };
        var floppy = new[] { Spec("ribbon", ConnectorKinds.FloppyRibbon), Spec("power", ConnectorKinds.DrivePowerBerg) };
        var owners = new IConnectorOwner[] { OwnerOf(floppy), OwnerOf(disk) };

        var claimed = ConnectorBinding.Claim(owners, [[], disk, floppy]);

        Assert.Equal([-1, 1, 0], claimed);
    }

    [Fact]
    public void Two_parts_of_one_model_take_their_owners_in_the_order_they_stand()
    {
        var disk = new[] { Spec("ribbon", ConnectorKinds.DiskRibbon) };
        var owners = new IConnectorOwner[] { OwnerOf(disk), OwnerOf(disk) };

        Assert.Equal([0, 1], ConnectorBinding.Claim(owners, [disk, disk]));
    }

    [Fact]
    public void A_part_with_no_owner_left_is_an_error_that_names_its_connectors()
    {
        var disk = new[] { Spec("ribbon", ConnectorKinds.DiskRibbon) };

        var error = Assert.Throws<InvalidOperationException>(() => ConnectorBinding.Claim([OwnerOf(disk)], [disk, disk]));

        Assert.Contains("ribbon", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_parts_of_the_shipped_first_job_each_find_their_owner()
    {
        var machine = CableTestData.Wired().Machine;
        var owners = machine.Chassis.ConnectorOwners;
        var fitted = new List<IReadOnlyList<ConnectorSpec>>();
        void Walk(PcShop.Core.Parts.FittedPart part)
        {
            foreach (var child in part.Parts)
            {
                fitted.Add(child.Part.Connectors);
                Walk(child);
            }
        }

        Walk(CableTestData.Open(CableTestData.CableLevel).Data.Parts.Build);
        var claimed = ConnectorBinding.Claim(owners, fitted);

        Assert.Equal(owners.Count, claimed.Count(index => index >= 0));
        Assert.Equal(claimed.Where(index => index >= 0).Distinct().Count(), claimed.Count(index => index >= 0));
        Assert.Throws<ArgumentNullException>(() => ConnectorBinding.Claim(null!, []));
        Assert.Throws<ArgumentNullException>(() => ConnectorBinding.Claim([], null!));
    }
}
