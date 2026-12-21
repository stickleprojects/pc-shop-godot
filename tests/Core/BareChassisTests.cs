using System.Collections.Generic;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

// Kieron, 21 Dec 2026: a chassis can have zero motherboard and zero anything; no constraint such as "exactly one hard disk" is built into the model.
// Only a job file and its loader may ask for parts.
public class BareChassisTests
{
    private const double Travel = 0.4;
    private const double Hold = ScrewState.DefaultHoldSeconds;
    private const int CoverScrews = 2;
    private const double LongerThanStartUp = 5;
    private const int FloppyKilobytes = 1440;
    private const string Connector = TestMachines.CardConnector;

    private static Chassis.Chassis Bare(PowerSupply? supply = null, Motherboard? board = null, IReadOnlyList<HardDisk>? disks = null, IReadOnlyList<FloppyDrive>? floppies = null) =>
        new(Travel, CoverScrews, Hold, supply, board, disks, floppies) { Unit = TestMachines.NewUnit() };

    private static PowerSupply Supply(bool pluggedIn = true) => new(TestMachines.ShippedFanId, pluggedIn: pluggedIn) { Unit = TestMachines.NewUnit() };

    [Fact]
    public void A_chassis_with_nothing_in_it_can_be_made_and_has_no_power_no_board_and_no_drive()
    {
        var chassis = Bare();

        Assert.Null(chassis.PowerSupply);
        Assert.Null(chassis.Motherboard);
        Assert.Empty(chassis.HardDisks);
        Assert.Empty(chassis.FloppyDrives);
        Assert.False(chassis.HasPower);
        chassis.SwitchOn();
        chassis.ToggleSwitch();
        chassis.PressCable(Tool.Hand);
        Assert.False(chassis.IsSwitchedOn);
        Assert.False(chassis.HasPower);
        Assert.Equal(CoverScrews, chassis.CoverScrewCount);
    }

    [Fact]
    public void Its_screws_and_cover_work_as_in_any_chassis_and_a_screw_going_in_plugs_nothing()
    {
        var chassis = Bare();
        foreach (var screw in chassis.CoverScrews)
        {
            screw.Hold(Hold);
            screw.Refit(Hold);
        }

        Assert.True(chassis.AllScrewsIn);
        Assert.True(chassis.CoverLocked);
        Assert.Null(chassis.PowerSupply);
    }

    [Fact]
    public void A_machine_in_a_bare_chassis_starts_nothing_shows_nothing_and_refuses_a_card_without_throwing()
    {
        var machine = new Machine(Bare());
        var checks = new List<object>();
        machine.Checked += checks.Add!;
        machine.Changed += () => checks.Add("changed");

        machine.PowerOn();
        machine.Advance(LongerThanStartUp);
        machine.PowerOff();

        Assert.False(machine.IsPoweredOn);
        Assert.False(machine.IsStartingUp);
        Assert.False(machine.HasPicture);
        Assert.False(machine.BootedSinceChange);
        Assert.False(machine.ShowedPictureSinceChange);
        Assert.Null(machine.PowerSupply);
        Assert.Null(machine.CardIn(Connector));
        Assert.Empty(checks);
        Assert.Equal(new PowerSigns(false, false, MonitorLight.Amber), PowerSigns.Of(machine));
        machine.OpenChassis();
        Assert.Equal(Refusal.NoMotherboard, machine.TryFit(Connector, Card.WorkingVga));
        Assert.Equal(Refusal.NoMotherboard, machine.TryPull(Connector, out var card));
        Assert.Null(card);
    }

    [Fact]
    public void Only_a_power_supply_gives_power_and_the_switch_follows_its_cable_but_nothing_else_starts()
    {
        var chassis = Bare(Supply());
        var machine = new Machine(chassis);

        machine.PowerOn();

        Assert.True(machine.IsPoweredOn);
        Assert.True(PowerSigns.Of(machine).FanWhirrs);
        Assert.False(machine.HasPicture);
        machine.Advance(LongerThanStartUp);
        Assert.False(machine.IsStartingUp);

        chassis.PressCable(Tool.Hand);
        Assert.False(chassis.IsSwitchedOn);
        Assert.False(machine.IsPoweredOn);
        Assert.False(Bare(Supply(pluggedIn: false)).HasPower);
    }

    [Fact]
    public void A_supply_with_no_fan_gives_power_and_never_whirrs()
    {
        var machine = new Machine(Bare(new PowerSupply(null) { Unit = TestMachines.NewUnit() }));

        machine.PowerOn();

        Assert.True(machine.IsPoweredOn);
        Assert.False(machine.PowerSupply!.FanWorks);
        Assert.False(PowerSigns.Of(machine).FanWhirrs);
    }

    [Fact]
    public void Only_a_board_has_no_power_and_so_no_picture_and_its_POST_starts_from_no_disk()
    {
        var board = TestMachines.BoardWith(Card.WorkingVga);
        var chassis = Bare(board: board);
        var machine = new Machine(chassis);

        machine.PowerOn();
        machine.Advance(LongerThanStartUp);

        Assert.False(machine.IsPoweredOn);
        Assert.False(machine.HasPicture);
        var post = board.Post();
        Assert.True(post.Boots);
        Assert.Null(post.StartsFrom);
    }

    [Fact]
    public void A_powered_board_with_no_disk_shows_a_picture_but_starts_from_nothing_and_a_disk_alone_changes_nothing_else()
    {
        var withBoard = new Machine(Bare(Supply(), TestMachines.BoardWith(Card.WorkingVga)));
        withBoard.PowerOn();
        withBoard.Advance(1);
        Assert.True(withBoard.HasPicture);
        Assert.Null(withBoard.Board().Post().StartsFrom);

        var diskOnly = Bare(disks: TestMachines.OneDisk, floppies: [new FloppyDrive(FloppyKilobytes) { Unit = TestMachines.NewUnit() }]);
        Assert.Single(diskOnly.HardDisks);
        Assert.Single(diskOnly.FloppyDrives);
        Assert.False(diskOnly.HasPower);
    }

    [Fact]
    public void A_board_and_a_disk_without_a_supply_do_not_start()
    {
        var board = TestMachines.BoardWith(Card.WorkingVga);
        var machine = new Machine(Bare(board: board, disks: TestMachines.OneDisk));

        machine.PowerOn();
        machine.Advance(LongerThanStartUp);

        Assert.False(machine.HasPicture);
        Assert.Same(TestMachines.OneDisk[0], board.Post().StartsFrom);
    }
}
