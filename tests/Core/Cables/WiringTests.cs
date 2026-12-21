using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Config;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC1 (cables half) and the way a machine is wired (<see cref="MachineWiring"/>, change 0038, R1).</summary>
public class WiringTests
{
    private const int TwoPlugs = 2;
    private const int ThreePlugs = 3;
    private const double LeadWidth = 0.003;
    private const int Outlets = 2; // the supply's two outlets for a drive lead

    private sealed class Owner(params Connector[] connectors) : IConnectorOwner
    {
        public IReadOnlyList<Connector> Connectors { get; } = connectors;
    }

    private static CableType Lead { get; } = new("lead", "Lead", "power", ThreePlugs, LeadWidth, LeadWidth);

    private static Connector Outlet(string id = "out") => new(id, "power", isSource: true);

    private static Connector Drive(string id) => new(id, "power", isSource: false);

    private static IReadOnlyList<Cable> Wire(IReadOnlyList<IConnectorOwner> owners, params string[] loose) => MachineWiring.Build(owners, [Lead], loose);

    [Fact]
    public void The_first_jobs_machine_has_the_five_cables_with_their_plugs()
    {
        var cables = CableTestData.Wired().Machine.Chassis.Cables;

        Assert.Equal(["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"], cables.Select(cable => cable.Id));
        Assert.Equal(["P8 board power lead", "P9 board power lead", "Drive power lead", "Floppy ribbon", "Hard disk ribbon"], cables.Select(cable => cable.Name));
        Assert.Equal([TwoPlugs, TwoPlugs, ThreePlugs, TwoPlugs, TwoPlugs], cables.Select(cable => cable.Plugs.Count));
    }

    [Fact]
    public void The_drive_lead_has_a_plug_partway_for_the_disk_and_one_at_the_end_for_the_floppy()
    {
        var machine = CableTestData.Wired().Machine;
        var lead = machine.CableOf("drive-power");

        Assert.Same(machine.Chassis.PowerSupply!.Connectors.First(connector => connector.Kind == ConnectorKinds.DrivePower), lead.Plugs[0].In);
        Assert.Same(machine.Disk().Connectors.Single(connector => connector.Kind == ConnectorKinds.DrivePowerMolex), lead.Plugs[1].In);
        Assert.Same(machine.Floppy().Connectors.Single(connector => connector.Kind == ConnectorKinds.DrivePowerBerg), lead.Plugs[^1].In);
    }

    [Fact]
    public void The_first_jobs_machine_arrives_with_every_cable_plugged_in_at_every_end()
    {
        var machine = CableTestData.Wired().Machine;

        Assert.All(machine.Chassis.Cables, cable => Assert.True(cable.IsPluggedAtEveryEnd));
        Assert.All(machine.Chassis.ConnectorOwners.OfType<IConnectorOwner>(), owner => Assert.True(owner.IsPluggedIn));
    }

    [Fact]
    public void The_machine_has_no_cables_at_the_default_level()
    {
        var machine = CableTestData.Open(CableSettings.HighestLevel).Machine;

        Assert.Empty(machine.Chassis.Cables);
        Assert.True(machine.Disk().IsFound);
        Assert.All(machine.Chassis.ConnectorOwners, owner => Assert.True(owner.IsPluggedIn));
    }

    [Fact]
    public void A_cable_the_job_names_arrives_with_every_plug_out_and_the_others_in()
    {
        var machine = CableTestData.Wired("disk-ribbon").Machine;

        Assert.All(machine.CableOf("disk-ribbon").Plugs, plug => Assert.False(plug.IsPluggedIn));
        Assert.All(machine.Chassis.Cables.Where(cable => cable.Id != "disk-ribbon"), cable => Assert.True(cable.IsPluggedAtEveryEnd));
        Assert.False(machine.Disk().IsFound);
    }

    [Fact]
    public void A_second_drive_gets_a_second_lead_when_the_first_serves_two_drives_already()
    {
        var supply = new Owner(Outlet("a"), Outlet("b"));
        var cables = Wire([supply, new Owner(Drive("1")), new Owner(Drive("2")), new Owner(Drive("3"))]);

        Assert.Equal(["lead", "lead.2"], cables.Select(cable => cable.Id));
        Assert.Equal([ThreePlugs, TwoPlugs], cables.Select(cable => cable.Plugs.Count));
    }

    [Fact]
    public void An_outlet_no_cable_starts_from_needs_no_plug_and_a_connector_with_no_cable_needs_one()
    {
        var spare = Outlet("spare");
        var machine = new Owner(Outlet(), spare, Drive("1"));

        _ = Wire([machine]);

        Assert.False(spare.IsNeeded);
        Assert.True(spare.IsLive);
        Assert.All(machine.Connectors.Where(connector => connector != spare), connector => Assert.True(connector.IsNeeded));
    }

    [Fact]
    public void A_machine_with_no_cable_types_has_no_cables_and_needs_none()
    {
        var drive = Drive("1");

        var cables = MachineWiring.Build([new Owner(Outlet(), drive)], [], []);

        Assert.Empty(cables);
        Assert.False(drive.IsNeeded);
    }

    [Fact]
    public void A_kind_with_no_cable_type_is_a_fault_of_the_data_that_names_the_connector()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Wire([new Owner(new Connector("odd", "other", false))]));

        Assert.Contains("'odd'", error.Message);
    }

    [Fact]
    public void More_connectors_than_outlets_to_feed_them_is_a_fault_of_the_data()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Wire([new Owner(Outlet(), Drive("1"), Drive("2"), Drive("3"))]));

        Assert.Contains("need 2 cables", error.Message);
    }

    [Fact]
    public void Naming_a_cable_the_machine_does_not_have_as_loose_is_a_fault_of_the_data_naming_the_key()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Wire([new Owner(Outlet(), Drive("1"))], "ghost"));

        Assert.Contains("machine.unplugged", error.Message);
        Assert.Contains("ghost", error.Message);
    }

    [Fact]
    public void Wiring_needs_its_parts_and_types()
    {
        Assert.Throws<ArgumentNullException>(() => MachineWiring.Build(null!, [], []));
        Assert.Throws<ArgumentNullException>(() => MachineWiring.Build([], null!, []));
        Assert.Throws<ArgumentNullException>(() => MachineWiring.Build([], [], null!));
    }

    [Fact]
    public void A_chassis_is_wired_once()
    {
        var chassis = CableTestData.Wired().Machine.Chassis;

        Assert.Throws<InvalidOperationException>(() => chassis.Wire(CableTestData.Types, []));
    }

    [Fact]
    public void A_cable_has_two_or_three_plugs_and_a_name()
    {
        Assert.Throws<ArgumentException>(() => new Cable("c", "C", ["k"]));
        Assert.Throws<ArgumentException>(() => new Cable("c", "C", ["k", "k", "k", "k"]));
        Assert.Throws<ArgumentException>(() => new Cable("", "C", ["k", "k"]));
        Assert.Throws<ArgumentException>(() => new Cable("c", "", ["k", "k"]));
        Assert.Throws<ArgumentNullException>(() => new Cable("c", "C", null!));
        Assert.Equal("c", new Cable("c", "C", ["k", "k"]).SourcePlug.Cable.Id);
    }

    [Fact]
    public void A_connector_has_an_id_and_a_kind()
    {
        Assert.Throws<ArgumentException>(() => new Connector("", "k", false));
        Assert.Throws<ArgumentException>(() => new Connector("c", "", false));
        Assert.Throws<ArgumentNullException>(() => Connector.LiveRails(null!));
    }
}
