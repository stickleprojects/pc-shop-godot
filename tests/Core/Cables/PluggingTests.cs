using System;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC2 and AC4 (core half): the plugged-in fact and what a cable never reaches (change 0038, R2, R3, R4).</summary>
public class PluggingTests
{
    private static Machine Open(params string[] loose)
    {
        var machine = CableTestData.Wired(loose).Machine;
        machine.OpenChassis();
        return machine;
    }

    private static Connector ConnectorOf(Machine machine, string cable, int plug) => machine.CableOf(cable).Plugs[plug].In!;

    private static void Remove(Machine machine, string cable) => Assert.Null(machine.TryRemoveCable(machine.CableOf(cable)));

    [Theory]
    [InlineData("drive-power")]
    [InlineData("disk-ribbon")]
    public void A_hard_disk_with_its_cable_connected_is_found_and_without_it_is_not(string cable)
    {
        var machine = Open();
        Assert.True(machine.Disk().IsFound);

        Remove(machine, cable);
        Assert.False(machine.Disk().IsFound);
    }

    [Theory]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    public void A_floppy_drive_with_its_cable_connected_is_found_and_without_it_is_not(string cable)
    {
        var machine = Open();
        Assert.True(machine.Floppy().IsFound);

        Remove(machine, cable);
        Assert.False(machine.Floppy().IsFound);
    }

    // AC2: a cable plugged at one end only gives its part nothing, whichever end is loose: the supply's or the card's (plug 0), or the drive's.
    [Theory]
    [InlineData("drive-power", true, 0)]
    [InlineData("drive-power", true, 1)]
    [InlineData("drive-power", false, 0)]
    [InlineData("drive-power", false, 2)]
    [InlineData("disk-ribbon", true, 0)]
    [InlineData("disk-ribbon", true, 1)]
    [InlineData("floppy-ribbon", false, 0)]
    [InlineData("floppy-ribbon", false, 1)]
    public void A_drive_with_its_cable_plugged_at_one_end_only_is_not_connected(string cable, bool hardDisk, int looseEnd)
    {
        var machine = Open();
        IConnectorOwner drive = hardDisk ? machine.Disk() : machine.Floppy();
        var plugs = machine.CableOf(cable).Plugs;
        Assert.True(drive.IsPluggedIn);
        Assert.True(looseEnd == 0 || drive.Connectors.Contains(plugs[looseEnd].In!), "the loose drive end is not this drive's");

        plugs[looseEnd].Unplug();

        Assert.False(plugs[looseEnd].IsPluggedIn);
        Assert.Equal(plugs.Count - 1, plugs.Count(plug => plug.IsPluggedIn));
        Assert.False(drive.IsPluggedIn);
    }

    [Fact]
    public void The_plugged_in_fact_is_the_part_s_that_owns_the_connector_and_the_cable_keeps_none()
    {
        var machine = Open();
        var connector = ConnectorOf(machine, "disk-ribbon", 1);
        var plug = machine.CableOf("disk-ribbon").Plugs[1];

        Assert.True(connector.IsPluggedIn);
        Assert.Same(plug, connector.Held);
        Assert.Contains(connector, machine.Disk().Connectors);
        Assert.Null(typeof(Cable).GetProperty("IsPluggedIn"));
        Assert.DoesNotContain(typeof(Cable).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public), field => field.FieldType == typeof(bool));
        Assert.Null(machine.TryRemoveCable(plug.Cable));
        Assert.False(connector.IsPluggedIn);
        Assert.False(((IConnectorOwner)machine.Disk()).IsPluggedIn);
    }

    // Kieron's playtest, 21 Dec 2026 (step C, finding 10): "can connect drive power to itself at the psu end". The supply's spare outlet is free; no loose far end of a lead goes in an outlet.
    // A ribbon's far end dropped on the card's own free header, which is of its kind, is refused for being the wrong end.
    // Kieron, 21 Dec 2026 (finding 8): "split them into separate kinds": a hard disk takes the Molex plug of the drive lead and a floppy the Berg one, and neither fits the other's connector.
    // Kieron, finding 9: the two plugs of the drive lead pulled out go back in either order, each in its own connector.
    // A connector takes only a plug of its own kind and only while free: the guard the wiring and the tool rely on (Kieron, 21 Dec 2026: the floppy's Berg and the hard disk's Molex kinds differ).
    [Fact]
    public void A_plug_does_not_fit_a_connector_of_another_kind_nor_one_that_holds_a_plug()
    {
        var machine = Open();
        var lead = machine.CableOf("drive-power");
        var (diskConnector, floppyConnector) = (lead.Plugs[1].In!, lead.Plugs[^1].In!);
        Remove(machine, "drive-power");

        Assert.Equal(Refusal.PlugWrongKind, lead.Plugs[^1].TryPlugIn(diskConnector));
        Assert.Equal(Refusal.PlugWrongKind, lead.Plugs[1].TryPlugIn(floppyConnector));
        Assert.Null(lead.Plugs[1].TryPlugIn(diskConnector));
        Assert.Equal("that plug does not fit this connector", Refusal.PlugWrongKind.Reason());
        Assert.False(lead.Plugs[^1].IsPluggedIn);
    }

    [Fact]
    public void Removing_and_connecting_raise_the_chassis_s_event_once_each_and_undo_what_the_machine_has_booted_with()
    {
        var machine = Open();
        var raised = 0;
        machine.Chassis.WiringChanged += () => raised++;
        var cable = machine.CableOf("disk-ribbon");
        var connector = cable.Plugs[1].In!;

        machine.TryRemoveCable(cable);
        machine.TryConnect(connector);

        Assert.Equal(1 + 1, raised);
        Assert.False(machine.BootedSinceChange);
    }

    [Fact]
    public void A_card_with_a_cable_plugged_in_is_not_pulled_until_the_cable_is_out()
    {
        var machine = TestMachines.Of(new PcShop.Core.Parts.DriveControllerCard([new ConnectorSpec("header", "k", "connector.header", true, [], "Header")]) { Unit = TestMachines.NewUnit() });
        machine.Unscrew();
        var card = (PcShop.Core.Parts.DriveControllerCard)machine.SlotCard()!; // the board holds its own copy of the card, with connectors of its own
        var plug = new Cable("c", "C", ["k", "k"]).SourcePlug;
        Assert.Null(plug.TryPlugIn(card.Connectors[0]));

        Assert.Equal(Refusal.CablesPlugged, machine.TryPull(TestMachines.CardConnector, out _));
        plug.Unplug();

        Assert.Null(machine.TryPull(TestMachines.CardConnector, out var pulled));
        Assert.Same(card, pulled);
    }

    // The playtest plan's G1 (change 0038, a product choice kept by Kieron's PO): a part that has a cable plugged in does not come out until the cable is removed with the Cable tool.
    [Fact]
    public void A_drive_with_its_cables_plugged_in_is_refused_with_its_reason_and_is_not_refused_for_them_once_they_are_removed()
    {
        var machine = Open();
        var chassis = machine.Chassis;
        var place = chassis.FittedPlaces().Single(fitted => chassis.PartAt(fitted) is PcShop.Core.Parts.HardDisk);

        var refusal = chassis.TakeOut(place, out var part);

        Assert.Equal(Refusal.CablesPlugged, refusal);
        Assert.Equal("unplug its cables first", Refusal.CablesPlugged.Reason());
        Assert.Null(part);
        Remove(machine, "drive-power");
        Assert.Equal(Refusal.CablesPlugged, chassis.TakeOut(place, out _));
        Remove(machine, "disk-ribbon");
        Assert.NotEqual(Refusal.CablesPlugged, chassis.TakeOut(place, out _));
    }

    // Playtest, 22 Dec 2026: the cage came out with the cabled disk in it, for only the part at the place was asked.
    [Fact]
    public void A_cage_holding_a_drive_with_a_cable_plugged_in_is_refused_until_that_drive_s_cables_are_removed()
    {
        var machine = Open();
        var chassis = machine.Chassis;
        var place = chassis.FittedPlaces().Single(fitted => chassis.PartAt(fitted) is PcShop.Core.Parts.DriveCage);
        Assert.Contains(((PcShop.Core.Parts.DriveCage)chassis.PartAt(place)!).Held, part => part is PcShop.Core.Parts.HardDisk);

        Assert.Equal(Refusal.CablesPlugged, chassis.TakeOut(place, out var part));
        Assert.Null(part);
        Remove(machine, "drive-power");
        Assert.Equal(Refusal.CablesPlugged, chassis.TakeOut(place, out _));
        Remove(machine, "disk-ribbon");
        Assert.NotEqual(Refusal.CablesPlugged, chassis.TakeOut(place, out _));
    }

    [Fact]
    public void No_call_path_takes_a_cable_into_the_hand_or_the_parts_box()
    {
        var cableTypes = new[] { typeof(Cable), typeof(Plug), typeof(Connector) };
        var handlers = new[] { typeof(PcShop.Controller.HandHold), typeof(PcShop.Core.Parts.PartsBox), typeof(PcShop.Controller.PickUp), typeof(PcShop.Controller.CardLift) };

        Assert.All(cableTypes, type => Assert.False(typeof(PcShop.Domain.Parts.IPart).IsAssignableFrom(type)));
        var parameters = handlers.SelectMany(handler => handler.GetMethods().Cast<System.Reflection.MethodBase>().Concat(handler.GetConstructors()))
            .SelectMany(method => method.GetParameters()).Select(parameter => parameter.ParameterType);
        Assert.DoesNotContain(parameters, parameter => cableTypes.Any(type => parameter.IsAssignableFrom(type) && parameter != typeof(object)));
    }
}
