using System;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC2, AC3 (core half) and AC4 (core half): the plugged-in fact, the refusals of a drop and what a cable never reaches (change 0038, R2, R3, R4).</summary>
public class PluggingTests
{
    private static Machine Open(params string[] loose)
    {
        var machine = CableTestData.Wired(loose).Machine;
        machine.OpenChassis();
        return machine;
    }

    private static Connector ConnectorOf(Machine machine, string cable, int plug) => machine.CableOf(cable).Plugs[plug].In!;

    private static Plug PullOut(Machine machine, string cable, int plug)
    {
        var pulled = machine.CableOf(cable).Plugs[plug];
        Assert.Null(machine.TryUnplug(pulled));
        return pulled;
    }

    [Theory]
    [InlineData("drive-power", 1)]
    [InlineData("disk-ribbon", 0)]
    [InlineData("disk-ribbon", 1)]
    public void A_hard_disk_with_its_cable_plugged_at_every_end_is_connected_and_without_it_is_not(string cable, int plug)
    {
        var machine = Open();
        Assert.True(machine.Disk().IsFound);

        PullOut(machine, cable, plug);
        Assert.False(machine.Disk().IsFound);
    }

    [Theory]
    [InlineData("drive-power", 2)]
    [InlineData("floppy-ribbon", 0)]
    [InlineData("floppy-ribbon", 1)]
    public void A_floppy_drive_with_its_cable_plugged_at_every_end_is_connected_and_without_it_is_not(string cable, int plug)
    {
        var machine = Open();
        Assert.True(machine.Floppy().IsFound);

        PullOut(machine, cable, plug);
        Assert.False(machine.Floppy().IsFound);
    }

    [Theory]
    [InlineData("disk-ribbon", 0)]
    [InlineData("disk-ribbon", 1)]
    public void A_cable_plugged_at_one_end_only_does_not_connect_the_disk(string cable, int plugged)
    {
        var machine = Open(cable);

        var plug = machine.CableOf(cable).Plugs[plugged];
        var connector = machine.Chassis.ConnectorOwners.SelectMany(owner => owner.Connectors).First(c => c.Kind == plug.Kind && !c.IsPluggedIn && c.IsSource == (plugged == 0));
        Assert.Null(machine.TryPlug(plug, DropTarget.Connector, connector));

        Assert.False(machine.CableOf(cable).IsPluggedAtEveryEnd);
        Assert.False(machine.Disk().IsFound);
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    public void The_supply_end_of_a_power_lead_is_fixed_and_refuses_to_come_out_with_its_reason(string cable)
    {
        var machine = Open();
        var plug = machine.CableOf(cable).Plugs[0];

        Assert.Equal(Refusal.PlugFixed, machine.TryUnplug(plug));

        Assert.True(plug.IsFixed);
        Assert.True(plug.IsPluggedIn);
        Assert.False(string.IsNullOrEmpty(Refusal.PlugFixed.Reason()));
    }

    [Theory]
    [InlineData("p8")]
    [InlineData("drive-power")]
    public void A_power_lead_that_arrives_loose_has_its_supply_end_in_and_the_rest_out(string cable)
    {
        var plugs = Open(cable).CableOf(cable).Plugs;

        Assert.True(plugs[0].IsPluggedIn);
        Assert.All(plugs.Skip(1), plug => Assert.False(plug.IsPluggedIn));
    }

    [Theory]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void A_ribbon_comes_out_at_both_ends(string cable)
    {
        var machine = Open();

        Assert.All(machine.CableOf(cable).Plugs, plug => Assert.Null(machine.TryUnplug(plug)));
    }

    [Fact]
    public void A_cable_plugged_back_at_every_end_connects_the_disk_again()
    {
        var machine = Open("disk-ribbon");
        var cable = machine.CableOf("disk-ribbon");
        var ends = machine.Chassis.ConnectorOwners.SelectMany(owner => owner.Connectors).Where(c => c.Kind == ConnectorKinds.DiskRibbon).OrderByDescending(c => c.IsSource).ToList();

        foreach (var (plug, connector) in cable.Plugs.Zip(ends))
        {
            Assert.Null(machine.TryPlug(plug, DropTarget.Connector, connector));
        }

        Assert.True(machine.Disk().IsFound);
    }

    [Fact]
    public void A_drive_on_the_lead_keeps_its_power_when_the_other_drive_s_plug_comes_out()
    {
        var machine = Open();

        PullOut(machine, "drive-power", machine.CableOf("drive-power").Plugs.Count - 1);

        Assert.True(machine.Disk().IsPowered);
        Assert.False(machine.Floppy().IsFound);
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
        plug.Unplug();
        Assert.False(connector.IsPluggedIn);
        Assert.False(((IConnectorOwner)machine.Disk()).IsPluggedIn);
    }

    [Fact]
    public void A_p8_plug_dropped_on_the_p9_connector_is_refused_with_its_reason_and_nothing_changes()
    {
        var machine = Open();
        var p8 = PullOut(machine, "p8", 1);
        var p9Connector = ConnectorOf(machine, "p9", 1);
        PullOut(machine, "p9", 1);

        var refusal = machine.TryPlug(p8, DropTarget.Connector, p9Connector);

        Assert.Equal(Refusal.WrongKind, refusal);
        Assert.False(p8.IsPluggedIn);
        Assert.False(p9Connector.IsPluggedIn);
        Assert.False(string.IsNullOrWhiteSpace(refusal!.Value.Reason()));
    }

    [Fact]
    public void A_plug_dropped_on_a_connector_of_another_kind_is_refused()
    {
        var machine = Open();
        var ribbon = PullOut(machine, "disk-ribbon", 1);
        var power = ConnectorOf(machine, "drive-power", 1);

        Assert.Equal(Refusal.WrongKind, machine.TryPlug(ribbon, DropTarget.Connector, power));
    }

    // Kieron's playtest, 21 Dec 2026 (step C, finding 10): "can connect drive power to itself at the psu end". The supply's spare outlet is free; no loose far end of a lead goes in an outlet.
    [Fact]
    public void A_drive_lead_s_loose_plug_dropped_on_a_free_outlet_of_the_supply_is_refused_with_a_reason()
    {
        var machine = Open();
        var loose = PullOut(machine, "drive-power", 1);
        var outlets = machine.Chassis.ConnectorOwners.SelectMany(owner => owner.Connectors).Where(connector => connector.IsSource && !connector.IsPluggedIn).ToList();
        Assert.NotEmpty(outlets);

        foreach (var outlet in outlets)
        {
            var refusal = machine.TryPlug(loose, DropTarget.Connector, outlet);

            Assert.NotNull(refusal);
            Assert.False(loose.IsPluggedIn);
            Assert.False(outlet.IsPluggedIn);
            Assert.False(string.IsNullOrWhiteSpace(refusal!.Value.Reason()));
        }
    }

    // A ribbon's far end dropped on the card's own free header, which is of its kind, is refused for being the wrong end.
    [Fact]
    public void A_ribbon_s_far_end_dropped_on_the_card_s_free_header_of_its_own_kind_is_refused_as_the_wrong_end()
    {
        var machine = Open();
        var header = ConnectorOf(machine, "disk-ribbon", 0);
        PullOut(machine, "disk-ribbon", 0);
        var far = PullOut(machine, "disk-ribbon", 1);

        Assert.Equal(Refusal.WrongEnd, machine.TryPlug(far, DropTarget.Connector, header));
        Assert.False(far.IsPluggedIn);
    }

    // Kieron, 21 Dec 2026 (finding 8): "split them into separate kinds": a hard disk takes the Molex plug of the drive lead and a floppy the Berg one, and neither fits the other's connector.
    [Fact]
    public void The_floppy_s_plug_of_the_drive_lead_is_refused_at_the_hard_disk_and_the_disk_s_at_the_floppy_with_the_does_not_fit_reason()
    {
        var machine = Open();
        var lead = machine.CableOf("drive-power");
        var (diskConnector, floppyConnector) = (ConnectorOf(machine, "drive-power", 1), ConnectorOf(machine, "drive-power", lead.Plugs.Count - 1));
        var (diskPlug, floppyPlug) = (PullOut(machine, "drive-power", 1), PullOut(machine, "drive-power", lead.Plugs.Count - 1));

        var onTheDisk = machine.TryPlug(floppyPlug, DropTarget.Connector, diskConnector);
        var onTheFloppy = machine.TryPlug(diskPlug, DropTarget.Connector, floppyConnector);

        Assert.Equal(Refusal.WrongKind, onTheDisk);
        Assert.Equal(Refusal.WrongKind, onTheFloppy);
        Assert.Equal("that plug does not fit this connector", onTheDisk!.Value.Reason());
        Assert.False(floppyPlug.IsPluggedIn || diskPlug.IsPluggedIn);
    }

    // Kieron, finding 9: the two plugs of the drive lead pulled out go back in either order, each in its own connector.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_drive_plugs_pulled_out_go_back_in_either_order(bool diskFirst)
    {
        var machine = Open();
        var lead = machine.CableOf("drive-power");
        var drive = new[] { 1, lead.Plugs.Count - 1 };
        var homes = drive.Select(index => ConnectorOf(machine, "drive-power", index)).ToList();
        var plugs = drive.Select(index => PullOut(machine, "drive-power", index)).ToList();

        foreach (var index in diskFirst ? new[] { 0, 1 } : new[] { 1, 0 })
        {
            Assert.Null(machine.TryPlug(plugs[index], DropTarget.Connector, homes[index]));
        }

        Assert.True(lead.IsPluggedAtEveryEnd);
    }

    [Fact]
    public void A_plug_dropped_on_a_part_that_is_not_a_connector_or_on_empty_space_is_refused_with_its_own_reason()
    {
        var machine = Open();
        var plug = PullOut(machine, "disk-ribbon", 1);

        var onPart = machine.TryPlug(plug, DropTarget.Part);
        var onSpace = machine.TryPlug(plug, DropTarget.Space);

        Assert.Equal(Refusal.NotAConnector, onPart);
        Assert.Equal(Refusal.EmptySpace, onSpace);
        Assert.NotEqual(onPart!.Value.Reason(), onSpace!.Value.Reason());
        Assert.False(plug.IsPluggedIn);
    }

    [Fact]
    public void A_drop_on_a_connector_names_it_and_the_plug_has_to_be_loose_and_in_this_chassis()
    {
        var machine = Open();
        var loose = PullOut(machine, "disk-ribbon", 1);
        var stranger = CableTestData.Wired().Machine.CableOf("disk-ribbon").Plugs[0];

        Assert.Throws<ArgumentNullException>(() => machine.TryPlug(loose, DropTarget.Connector));
        Assert.Throws<ArgumentException>(() => machine.TryPlug(stranger, DropTarget.Space));
        Assert.Throws<ArgumentException>(() => machine.TryUnplug(stranger));
        Assert.Throws<InvalidOperationException>(() => machine.TryPlug(machine.CableOf("p8").Plugs[0], DropTarget.Connector, ConnectorOf(machine, "disk-ribbon", 0)));
        Assert.Throws<ArgumentNullException>(() => machine.TryPlug(null!, DropTarget.Space));
        Assert.Throws<ArgumentNullException>(() => machine.TryUnplug(null!));
        Assert.Throws<ArgumentNullException>(() => loose.TryPlugIn(null!));
    }

    [Fact]
    public void Unplugging_a_plug_that_is_loose_changes_nothing()
    {
        var machine = Open("disk-ribbon");
        var raised = 0;
        machine.Chassis.WiringChanged += () => raised++;

        Assert.Null(machine.TryUnplug(machine.CableOf("disk-ribbon").Plugs[0]));

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Plugging_and_unplugging_raise_the_chassis_s_event_and_undo_what_the_machine_has_booted_with()
    {
        var machine = Open();
        var raised = 0;
        machine.Chassis.WiringChanged += () => raised++;
        var plug = machine.CableOf("disk-ribbon").Plugs[1];
        var connector = plug.In!;

        machine.TryUnplug(plug);
        machine.TryPlug(plug, DropTarget.Connector, connector);

        Assert.Equal(1 + 1, raised);
        Assert.False(machine.BootedSinceChange);
    }

    [Fact]
    public void A_plug_goes_in_and_out_only_with_the_cover_off_and_the_power_off()
    {
        var machine = CableTestData.Wired().Machine;
        var plug = machine.CableOf("disk-ribbon").Plugs[1];

        Assert.Equal(Refusal.CoverMustBeOff, machine.TryUnplug(plug));
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryPlug(plug, DropTarget.Space));
        Assert.True(plug.IsPluggedIn);

        machine.OpenChassis();
        machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryUnplug(plug));
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryPlug(plug, DropTarget.Space));
        Assert.True(plug.IsPluggedIn);
    }

    [Fact]
    public void A_card_with_a_cable_plugged_in_is_not_pulled_until_the_cable_is_out()
    {
        var machine = TestMachines.Of(new PcShop.Core.Parts.DriveControllerCard([new ConnectorSpec("header", "k", "connector.header", true, [])]));
        machine.Unscrew();
        var card = (PcShop.Core.Parts.DriveControllerCard)machine.SlotCard()!; // the board holds its own copy of the card, with connectors of its own
        var plug = new Cable("c", "C", ["k", "k"]).SourcePlug;
        Assert.Null(plug.TryPlugIn(card.Connectors[0]));

        Assert.Equal(Refusal.CablesPlugged, machine.TryPull(TestMachines.CardConnector, out _));
        plug.Unplug();

        Assert.Null(machine.TryPull(TestMachines.CardConnector, out var pulled));
        Assert.Same(card, pulled);
    }

    [Fact]
    public void No_call_path_takes_a_cable_into_the_hand_or_the_parts_box()
    {
        var cableTypes = new[] { typeof(Cable), typeof(Plug), typeof(Connector) };
        var handlers = new[] { typeof(PcShop.Controller.HandHold), typeof(PcShop.Core.Parts.PartsBox), typeof(PcShop.Core.Parts.CardCarry), typeof(PcShop.Controller.PickUp), typeof(PcShop.Controller.CardLift) };

        Assert.All(cableTypes, type => Assert.False(typeof(PcShop.Domain.Parts.IPart).IsAssignableFrom(type)));
        var parameters = handlers.SelectMany(handler => handler.GetMethods().Cast<System.Reflection.MethodBase>().Concat(handler.GetConstructors()))
            .SelectMany(method => method.GetParameters()).Select(parameter => parameter.ParameterType);
        Assert.DoesNotContain(parameters, parameter => cableTypes.Any(type => parameter.IsAssignableFrom(type) && parameter != typeof(object)));
    }
}
