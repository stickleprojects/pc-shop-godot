using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class PowerSignsTests
{
    private const bool CoverOff = true;

    private static Machine WithNoCard()
    {
        var machine = TestMachines.Of(Card.DeadVga);
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        return machine;
    }

    [Fact]
    public void Off_the_case_LED_is_dark_the_fan_silent_and_the_light_amber()
    {
        foreach (var machine in new[] { TestMachines.Of(Card.DeadVga), TestMachines.Of(Card.WorkingVga), WithNoCard() })
        {
            Assert.Equal(new PowerSigns(false, false, MonitorLight.Amber), PowerSigns.Of(machine));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void On_with_a_dead_card_or_none_the_LED_is_lit_the_fan_whirrs_and_the_light_is_amber(bool noCard)
    {
        var machine = noCard ? WithNoCard() : TestMachines.Of(Card.DeadVga);
        machine.PowerOn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.Equal(new PowerSigns(true, true, MonitorLight.Amber), PowerSigns.Of(machine));
    }

    [Fact]
    public void On_with_a_working_card_the_light_is_amber_during_the_start_up_delay_and_green_with_the_picture()
    {
        const double StartUp = 1;
        const double JustUnder = 0.999;
        var machine = TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);
        machine.PowerOn();
        Assert.Equal(new PowerSigns(true, true, MonitorLight.Amber), PowerSigns.Of(machine));
        machine.Advance(JustUnder);
        Assert.Equal(MonitorLight.Amber, PowerSigns.Of(machine).MonitorLight);
        machine.Advance(StartUp - JustUnder);
        Assert.Equal(new PowerSigns(true, true, MonitorLight.Green), PowerSigns.Of(machine));
    }

    [Fact]
    public void A_working_card_seated_but_not_screwed_gives_a_picture_so_the_light_is_green()
    {
        var machine = WithNoCard();
        machine.TryFit(TestMachines.CardConnector, Card.WorkingVga);
        machine.PowerOn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.Equal(MonitorLight.Green, PowerSigns.Of(machine).MonitorLight);
    }

    [Fact]
    public void Unscrewing_the_card_while_running_leaves_the_picture_and_the_light_green()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.PowerOn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        machine.Unscrew();
        Assert.Equal(MonitorLight.Green, PowerSigns.Of(machine).MonitorLight);
    }

    [Fact]
    public void Switching_off_returns_the_light_to_amber()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.PowerOn();
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        machine.PowerOff();
        Assert.Equal(new PowerSigns(false, false, MonitorLight.Amber), PowerSigns.Of(machine));
    }

    [Fact]
    public void The_signs_are_already_current_when_Changed_is_raised()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        PowerSigns? seen = null;
        machine.Changed += () => seen = PowerSigns.Of(machine);
        machine.PowerOn();
        Assert.Equal(MonitorLight.Amber, seen?.MonitorLight);
        machine.Advance(machine.Chassis.Motherboard.StartUpSeconds);
        Assert.Equal(MonitorLight.Green, seen?.MonitorLight);
        machine.PowerOff();
        Assert.Equal(MonitorLight.Amber, seen?.MonitorLight);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void A_dead_fan_never_whirrs_and_the_light_is_never_dark(bool powerOn, bool working)
    {
        var machine = TestMachines.Of(working ? Card.WorkingVga : Card.DeadVga, fanWorks: false);
        if (powerOn)
        {
            machine.PowerOn();
        }

        var signs = PowerSigns.Of(machine);
        Assert.False(signs.FanWhirrs);
        Assert.Contains(signs.MonitorLight, new[] { MonitorLight.Amber, MonitorLight.Green });
        Assert.Equal(powerOn, signs.CaseLedLit);
    }
}
