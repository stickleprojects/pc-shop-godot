using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0038 (Kieron, 21 Dec 2026): a cable is connected or removed with the Cable tool, never held. A click on a plugged cable removes it whole; a click on an empty connector brings back the cable
/// that belongs to it, plugged in at every end; the tool works on cables only, on any cable wherever it is, and never with the power on.
/// </summary>
public class CableToolTests
{
    private static readonly string[] AllCables = ["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"];

    private static Machine Open(params string[] removed) => CableTestData.Wired(removed).Machine;

    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void A_click_on_a_plugged_cable_removes_every_plug_of_it_the_supply_end_too(string id)
    {
        var machine = Open();
        var cable = machine.CableOf(id);

        Assert.Null(machine.TryRemoveCable(cable));

        Assert.All(cable.Plugs, plug => Assert.False(plug.IsPluggedIn));
    }

    [Fact]
    public void The_cable_tool_removes_a_cable_with_the_cover_on_for_it_works_on_a_cable_wherever_it_is()
    {
        var machine = Open();

        Assert.False(machine.Chassis.Cover.IsOff);
        Assert.Null(machine.TryRemoveCable(machine.CableOf("disk-ribbon")));
        Assert.False(machine.CableOf("disk-ribbon").Plugs[0].IsPluggedIn);
    }

    [Theory]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    [InlineData("drive-power")]
    public void A_drive_whose_cable_is_removed_is_not_found_and_is_found_again_when_the_cable_is_connected(string id)
    {
        var machine = Open();
        var drive = machine.CableOf(id).Plugs[^1].In!;
        var found = id == "disk-ribbon" ? machine.Disk().IsFound : machine.Floppy().IsFound;
        Assert.True(found);

        Assert.Null(machine.TryRemoveCable(machine.CableOf(id)));
        Assert.False(id == "disk-ribbon" ? machine.Disk().IsFound : machine.Floppy().IsFound);

        Assert.Null(machine.TryConnect(drive));
        Assert.True(id == "disk-ribbon" ? machine.Disk().IsFound : machine.Floppy().IsFound);
    }

    // Every connector of every cable, in turn: the cable removed, then a click on that connector alone brings the whole cable back, plugged in at every end and in each plug's own connector.
    [Theory]
    [InlineData("p8")]
    [InlineData("p9")]
    [InlineData("drive-power")]
    [InlineData("floppy-ribbon")]
    [InlineData("disk-ribbon")]
    public void A_click_on_any_empty_connector_of_a_removed_cable_brings_back_the_whole_cable_plugged_in_at_every_end(string id)
    {
        var machine = Open();
        var cable = machine.CableOf(id);
        var homes = cable.Plugs.Select(plug => plug.In!).ToList();

        foreach (var clicked in homes)
        {
            Assert.Null(machine.TryRemoveCable(cable));
            Assert.Null(machine.TryConnect(clicked));

            Assert.True(cable.IsPluggedAtEveryEnd, $"{id}: clicking {clicked.Id} did not bring the whole cable back");
            Assert.Equal(homes, cable.Plugs.Select(plug => plug.In));
        }
    }

    [Fact]
    public void A_click_on_an_empty_connector_no_cable_belongs_to_is_refused_with_no_cable_goes_here_and_changes_nothing()
    {
        var machine = Open();
        var spare = machine.Chassis.ConnectorOwners.SelectMany(owner => owner.Connectors).Where(connector => connector.IsSource && !connector.IsPluggedIn).ToList();
        Assert.NotEmpty(spare);

        foreach (var outlet in spare)
        {
            Assert.Equal(Refusal.NoCableHere, machine.TryConnect(outlet));
            Assert.False(outlet.IsPluggedIn);
        }

        Assert.Equal("no cable goes here", Refusal.NoCableHere.Reason());
        Assert.All(AllCables, id => Assert.True(machine.CableOf(id).IsPluggedAtEveryEnd));
    }

    [Fact]
    public void A_click_on_a_connector_that_holds_a_plug_changes_nothing()
    {
        var machine = Open();

        Assert.Null(machine.TryConnect(machine.CableOf("p8").Plugs[^1].In!));
        Assert.All(AllCables, id => Assert.True(machine.CableOf(id).IsPluggedAtEveryEnd));
    }

    [Fact]
    public void Removing_a_cable_that_is_out_already_changes_nothing()
    {
        var machine = Open("p9");

        Assert.Null(machine.TryRemoveCable(machine.CableOf("p9")));
        Assert.All(machine.CableOf("p9").Plugs, plug => Assert.False(plug.IsPluggedIn));
    }

    [Fact]
    public void A_job_that_starts_with_a_cable_missing_has_it_put_back_with_the_tool()
    {
        var machine = Open("floppy-ribbon");
        var cable = machine.CableOf("floppy-ribbon");
        Assert.All(cable.Plugs, plug => Assert.False(plug.IsPluggedIn));

        Assert.Null(machine.TryConnect(cable.Plugs[^1].Home!));

        Assert.True(cable.IsPluggedAtEveryEnd);
        Assert.True(machine.Floppy().IsFound);
    }

    [Fact]
    public void With_the_power_on_removing_and_connecting_are_both_refused_with_the_reason_and_change_nothing()
    {
        var machine = Open();
        var gone = machine.CableOf("disk-ribbon");
        Assert.Null(machine.TryRemoveCable(machine.CableOf("floppy-ribbon")));
        machine.PowerOn();

        Assert.Equal(Refusal.PowerMustBeOff, machine.TryRemoveCable(gone));
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryConnect(machine.CableOf("floppy-ribbon").Plugs[0].Home!));

        Assert.True(gone.IsPluggedAtEveryEnd);
        Assert.False(machine.CableOf("floppy-ribbon").Plugs[0].IsPluggedIn);
    }

    [Fact]
    public void The_cable_tool_works_on_cables_only_and_a_cable_answers_to_no_other_tool()
    {
        Assert.True(ToolUse.Acts(Tool.Cable, ThingKind.Cable));
        Assert.False(ToolUse.Acts(Tool.Hand, ThingKind.Cable));
        Assert.False(ToolUse.Acts(Tool.Screwdriver, ThingKind.Cable));
        Assert.All(new[] { ThingKind.Screw, ThingKind.ScrewHole, ThingKind.Cover, ThingKind.Card, ThingKind.MainsCable, ThingKind.Bin, ThingKind.PartsBox, ThingKind.Dressing }, kind => Assert.False(ToolUse.Acts(Tool.Cable, kind), $"the cable tool acts on {kind}"));
    }
}
