using System.Linq;
using PcShop.Controller;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>AC3 (core half) and AC4: the click-one-end-then-a-connector state, its refusals, and that no cable reaches the hand or the bin (change 0038, R3, R4).</summary>
public class CablePlugTests
{
    // Pulling a plug out and dropping it again change what is held twice.
    private const int PulledAndDropped = 2;

    private static Machine Open(params string[] loose)
    {
        var machine = CableTestData.Wired(loose).Machine;
        machine.OpenChassis();
        return machine;
    }

    private static Connector FreeConnectorFor(Machine machine, Plug plug) =>
        machine.Chassis.ConnectorOwners.SelectMany(owner => owner.Connectors).First(connector => connector.Kind == plug.Kind && !connector.IsPluggedIn && connector.IsSource == (plug.Index == 0));

    [Fact]
    public void A_click_on_a_plugged_plug_pulls_it_out_and_holds_it_and_the_next_click_on_a_connector_plugs_it_in()
    {
        var machine = Open();
        var clicks = new CablePlug(machine);
        var plug = machine.CableOf("disk-ribbon").Plugs[1];
        var connector = plug.In!;
        var held = 0;
        clicks.HeldChanged += () => held++;

        Assert.Null(clicks.ClickPlug(plug));
        Assert.False(plug.IsPluggedIn);
        Assert.Same(plug, clicks.Held);

        Assert.Null(clicks.ClickElsewhere(DropTarget.Connector, connector));
        Assert.Same(connector, plug.In);
        Assert.Null(clicks.Held);
        Assert.Equal(PulledAndDropped, held);
    }

    [Fact]
    public void A_click_on_a_loose_plug_holds_it_without_pulling_anything()
    {
        var machine = Open("disk-ribbon");
        var clicks = new CablePlug(machine);
        var plug = machine.CableOf("disk-ribbon").Plugs[0];

        Assert.Null(clicks.ClickPlug(plug));

        Assert.Same(plug, clicks.Held);
        Assert.Null(clicks.ClickElsewhere(DropTarget.Connector, FreeConnectorFor(machine, plug)));
        Assert.True(plug.IsPluggedIn);
    }

    [Theory]
    [InlineData(DropTarget.Part, Refusal.NotAConnector)]
    [InlineData(DropTarget.Space, Refusal.EmptySpace)]
    public void A_drop_on_a_part_or_on_empty_space_is_refused_and_the_plug_stays_loose_and_is_let_go(DropTarget target, Refusal reason)
    {
        var machine = Open();
        var clicks = new CablePlug(machine);
        var plug = machine.CableOf("disk-ribbon").Plugs[1];
        clicks.ClickPlug(plug);

        Assert.Equal(reason, clicks.ClickElsewhere(target));

        Assert.False(plug.IsPluggedIn);
        Assert.Null(clicks.Held);
    }

    [Fact]
    public void A_p8_plug_dropped_on_the_p9_connector_is_refused_with_a_reason_for_the_screen()
    {
        var machine = Open("p8", "p9");
        var clicks = new CablePlug(machine);
        var p8 = machine.CableOf("p8").Plugs[1];
        var p9Connector = FreeConnectorFor(machine, machine.CableOf("p9").Plugs[1]);
        clicks.ClickPlug(p8);

        var refusal = clicks.ClickElsewhere(DropTarget.Connector, p9Connector);

        Assert.Equal(Refusal.WrongKind, refusal);
        Assert.False(string.IsNullOrWhiteSpace(refusal!.Value.Reason()));
        Assert.False(p8.IsPluggedIn);
    }

    [Fact]
    public void A_drop_on_a_connector_that_holds_a_plug_is_refused()
    {
        var machine = Open();
        var clicks = new CablePlug(machine);
        var plug = machine.CableOf("disk-ribbon").Plugs[1];
        var taken = machine.CableOf("floppy-ribbon").Plugs[1].In!;
        clicks.ClickPlug(plug);

        Assert.Equal(Refusal.WrongKind, clicks.ClickElsewhere(DropTarget.Connector, taken));
        clicks.ClickPlug(plug);
        // the card's header holds the ribbon's own source end: the far end is refused for being the wrong end, before the header is judged taken
        Assert.Equal(Refusal.WrongEnd, clicks.ClickElsewhere(DropTarget.Connector, machine.CableOf("disk-ribbon").Plugs[0].In));
    }

    [Fact]
    public void A_click_on_another_plug_while_one_is_held_is_a_drop_on_a_part_that_is_not_a_connector()
    {
        var machine = Open();
        var clicks = new CablePlug(machine);
        clicks.ClickPlug(machine.CableOf("disk-ribbon").Plugs[1]);

        Assert.Equal(Refusal.NotAConnector, clicks.ClickPlug(machine.CableOf("floppy-ribbon").Plugs[1]));

        Assert.Null(clicks.Held);
        Assert.True(machine.CableOf("floppy-ribbon").Plugs[1].IsPluggedIn);
    }

    [Fact]
    public void With_the_cover_on_a_plug_is_neither_pulled_nor_held_and_the_refusal_says_why()
    {
        var machine = CableTestData.Wired().Machine;
        var clicks = new CablePlug(machine);

        Assert.Equal(Refusal.CoverMustBeOff, clicks.ClickPlug(machine.CableOf("disk-ribbon").Plugs[1]));
        Assert.Equal(Refusal.CoverMustBeOff, clicks.ClickPlug(machine.CableOf("disk-ribbon").Plugs[1]));

        Assert.Null(clicks.Held);
        Assert.True(machine.CableOf("disk-ribbon").IsPluggedAtEveryEnd);
    }

    [Fact]
    public void With_the_cover_on_a_loose_plug_is_not_held_either()
    {
        var machine = CableTestData.Wired("disk-ribbon").Machine;
        var clicks = new CablePlug(machine);

        Assert.Equal(Refusal.CoverMustBeOff, clicks.ClickPlug(machine.CableOf("disk-ribbon").Plugs[0]));
        Assert.Null(clicks.Held);
    }

    [Fact]
    public void With_the_power_on_a_plug_is_not_pulled()
    {
        var machine = Open();
        machine.PowerOn();
        var clicks = new CablePlug(machine);

        Assert.Equal(Refusal.PowerMustBeOff, clicks.ClickPlug(machine.CableOf("disk-ribbon").Plugs[1]));
        Assert.Null(clicks.Held);
    }

    [Fact]
    public void A_click_elsewhere_with_nothing_held_does_nothing_and_cancel_lets_go_of_a_held_plug()
    {
        var machine = Open();
        var clicks = new CablePlug(machine);
        var plug = machine.CableOf("disk-ribbon").Plugs[1];

        Assert.Null(clicks.ClickElsewhere(DropTarget.Space));
        clicks.Cancel();
        clicks.ClickPlug(plug);
        clicks.Cancel();

        Assert.Null(clicks.Held);
        Assert.False(plug.IsPluggedIn);
        Assert.Throws<System.ArgumentNullException>(() => clicks.ClickPlug(null!));
        Assert.Throws<System.ArgumentNullException>(() => new CablePlug(null!));
    }

    [Fact]
    public void No_call_path_takes_a_cable_to_the_hand_or_the_bin()
    {
        var names = typeof(CablePlug).GetMethods().Select(method => method.Name).Concat(typeof(Cable).GetMethods().Select(method => method.Name)).Concat(typeof(Plug).GetMethods().Select(method => method.Name));

        Assert.DoesNotContain(names, name => name.Contains("Hand", System.StringComparison.Ordinal) || name.Contains("Bin", System.StringComparison.Ordinal) || name.Contains("Carry", System.StringComparison.Ordinal) || name.Contains("Box", System.StringComparison.Ordinal));
        Assert.DoesNotContain(typeof(CablePlug).GetConstructors().SelectMany(constructor => constructor.GetParameters()), parameter => parameter.ParameterType.Name is "HandHold" or "CardCarry" or "PartsBox");
        Assert.Equal([Tool.Hand], ThingKind.Cable.AcceptedTools);
    }
}
