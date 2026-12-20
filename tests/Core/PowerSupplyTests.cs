using System.Collections.Generic;
using System.IO;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0032, step 2: the power supply supplies power, switched from the chassis (R7 to R13).
public class PowerSupplyTests
{
    private const double Hold = ScrewState.DefaultHoldSeconds;

    private static ShopData Job(bool pluggedIn)
    {
        var json = File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "first_job.json"));
        const string Stored = "\"mainsPluggedIn\": true";
        Assert.Contains(Stored, json, System.StringComparison.Ordinal);
        return ShopData.Parse(pluggedIn ? json : json.Replace(Stored, "\"mainsPluggedIn\": false", System.StringComparison.Ordinal), TestParts.Catalogue).Value;
    }

    private static void SwitchOnAndWait(Machine machine)
    {
        machine.Chassis.SwitchOn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
    }

    // AC9
    [Fact]
    public void The_supply_gives_power_only_with_the_mains_cable_plugged_in()
    {
        var supply = new PowerSupply(TestMachines.ShippedFanId, pluggedIn: false);
        Assert.False(supply.HasPower);
        supply.PlugIn();
        Assert.True(supply.HasPower);
        supply.Unplug();
        Assert.False(supply.HasPower);
    }

    [Fact]
    public void The_supply_tells_of_the_cable_only_when_it_moves()
    {
        var supply = new PowerSupply(TestMachines.ShippedFanId);
        var changes = 0;
        supply.Changed += () => changes++;
        supply.PlugIn();
        Assert.Equal(0, changes);
        supply.Unplug();
        supply.Unplug();
        Assert.Equal(1, changes);
    }

    [Fact]
    public void The_machine_has_power_only_when_switched_on_with_mains()
    {
        var chassis = TestMachines.ClosedChassis();
        Assert.False(chassis.HasPower);
        chassis.SwitchOn();
        Assert.True(chassis.HasPower);
        chassis.SwitchOff();
        Assert.False(chassis.HasPower);
    }

    // AC10
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_job_says_whether_the_machine_starts_plugged_in(bool pluggedIn)
    {
        var data = Job(pluggedIn);
        Assert.Equal(pluggedIn, data.Machine.MainsPluggedIn);
        var machine = TestMachines.Open(data).Machine;
        Assert.Equal(pluggedIn, machine.PowerSupply.IsPluggedIn);
        machine.PowerOn();
        Assert.Equal(pluggedIn, machine.IsPoweredOn);
    }

    // AC11
    [Fact]
    public void Without_mains_the_switch_does_nothing_and_there_is_no_fan_light_POST_or_picture()
    {
        var machine = TestMachines.Of(Card.WorkingVga, pluggedIn: false);
        var checks = new List<PostResult>();
        var changes = 0;
        machine.Checked += checks.Add;
        machine.Changed += () => changes++;
        machine.Chassis.PressSwitch(Tool.Hand);
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.False(machine.Chassis.IsSwitchedOn);
        Assert.False(machine.IsPoweredOn);
        Assert.False(machine.IsStartingUp);
        Assert.False(machine.HasPicture);
        Assert.Empty(checks);
        Assert.Equal(0, changes);
        Assert.Equal(new PowerSigns(false, false, MonitorLight.Amber), PowerSigns.Of(machine));
    }

    // AC13
    [Fact]
    public void A_pulled_cable_goes_back_when_the_last_screw_goes_in_and_not_before()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.Unscrew();
        machine.PowerSupply.Unplug();
        var screws = machine.Chassis.CoverScrews;
        machine.Chassis.DragCover(-machine.Chassis.Cover.Travel);
        foreach (var screw in screws)
        {
            screw.Refit(Hold);
            Assert.False(machine.PowerSupply.IsPluggedIn);
        }

        machine.Screw();
        Assert.True(machine.PowerSupply.IsPluggedIn);
    }

    [Fact]
    public void With_every_cover_screw_in_and_the_bracket_screw_out_the_cable_stays_out()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.Unscrew();
        machine.PowerSupply.Unplug();
        machine.CloseChassis();
        Assert.False(machine.PowerSupply.IsPluggedIn);
    }

    [Fact]
    public void In_a_job_that_starts_unplugged_the_screws_plug_nothing_in()
    {
        var machine = TestMachines.Of(Card.WorkingVga, pluggedIn: false);
        machine.Unscrew();
        machine.CloseChassis();
        machine.Screw();
        Assert.True(machine.Chassis.AllScrewsIn);
        Assert.False(machine.PowerSupply.IsPluggedIn);
    }

    // AC14, AC15
    [Fact]
    public void Plugging_in_powers_nothing_until_the_switch_is_pressed()
    {
        var machine = TestMachines.Of(Card.WorkingVga, pluggedIn: false);
        var checks = new List<PostResult>();
        machine.Checked += checks.Add;
        machine.Chassis.PressCable(Tool.Hand);
        Assert.True(machine.PowerSupply.IsPluggedIn);
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.False(machine.IsPoweredOn);
        Assert.Empty(checks);
        SwitchOnAndWait(machine);
        Assert.Single(checks);
        Assert.True(machine.HasPicture);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unplugging_while_on_switches_off_and_plugging_back_runs_no_POST_until_the_switch_is_pressed(bool fromTheSupply)
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        var checks = new List<PostResult>();
        var changes = 0;
        SwitchOnAndWait(machine);
        machine.Checked += checks.Add;
        machine.Changed += () => changes++;
        if (fromTheSupply)
        {
            machine.PowerSupply.Unplug();
        }
        else
        {
            machine.Chassis.PressCable(Tool.Hand);
        }

        Assert.False(machine.Chassis.IsSwitchedOn);
        Assert.False(machine.IsPoweredOn);
        Assert.False(machine.HasPicture);
        Assert.Equal(1, changes);
        machine.PowerSupply.PlugIn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.False(machine.IsPoweredOn);
        Assert.Empty(checks);
        SwitchOnAndWait(machine);
        Assert.Single(checks);
    }

    [Fact]
    public void Switched_off_with_the_cable_in_the_inside_is_safe_to_work_on()
    {
        var machine = TestMachines.Of(Card.DeadVga);
        machine.Unscrew();
        machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryPull(TestMachines.CardConnector, out _));
        machine.PowerOff();
        Assert.True(machine.PowerSupply.IsPluggedIn);
        Assert.Null(machine.TryPull(TestMachines.CardConnector, out _));
    }

    [Fact]
    public void The_screwdriver_does_not_work_the_cable()
    {
        var chassis = TestMachines.ClosedChassis();
        chassis.PressCable(Tool.Screwdriver);
        Assert.True(chassis.PowerSupply.IsPluggedIn);
    }

    // AC16
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_hand_back_is_the_same_with_the_cable_in_or_out(bool powerOnFirst)
    {
        HandBackResult Result(bool unplugged)
        {
            var shop = TestMachines.Open(Job(pluggedIn: true));
            shop.Job.Accept();
            if (powerOnFirst)
            {
                SwitchOnAndWait(shop.Machine);
                shop.Machine.PowerOff();
            }

            if (unplugged)
            {
                shop.Machine.PowerSupply.Unplug();
            }

            return shop.Job.TryHandBack(HandBackFacts.From(shop.Machine, TestMachines.CardConnector), shop.Wallet);
        }

        Assert.Equal(Result(unplugged: false), Result(unplugged: true));
    }
}
