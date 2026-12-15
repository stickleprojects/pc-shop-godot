using System;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

public class MachineTests
{
    private const bool CoverOff = true;
    private const bool CoverOn = false;
    private const int PowerCycles = 10;
    private const int PowerOnAndOff = 2; // the changes announced by one switch-on and one switch-off

    private static Machine WithDeadCard() => new(Card.DeadVga);

    private static Machine WithWorkingCard() => new(Card.WorkingVga);

    private static Machine Emptied()
    {
        var machine = WithDeadCard();
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out _);
        return machine;
    }

    [Fact]
    public void A_new_machine_has_a_working_fan_and_one_made_without_reports_it()
    {
        Assert.True(WithDeadCard().FanWorks);
        Assert.False(new Machine(Card.DeadVga, fanWorks: false).FanWorks);
    }

    [Fact]
    public void The_picture_is_set_by_POST_at_power_on_and_cleared_at_power_off()
    {
        var machine = WithWorkingCard();
        Assert.False(machine.HasPicture);
        machine.PowerOn();
        Assert.True(machine.HasPicture);
        machine.PowerOff();
        Assert.False(machine.HasPicture);
        var dead = WithDeadCard();
        dead.PowerOn();
        Assert.False(dead.HasPicture);
    }

    [Fact]
    public void A_dead_card_fails_POST_with_the_video_code()
    {
        var result = WithDeadCard().Post();
        Assert.False(result.Boots);
        Assert.Equal(BeepKind.VideoFault, result.Beep);
    }

    [Fact]
    public void A_working_card_boots_with_the_good_boot_code()
    {
        var result = WithWorkingCard().Post();
        Assert.True(result.Boots);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Fact]
    public void No_card_at_all_fails_with_the_video_code()
    {
        var result = Emptied().Post();
        Assert.False(result.Boots);
        Assert.Equal(BeepKind.VideoFault, result.Beep);
    }

    [Fact]
    public void A_working_card_seated_but_not_screwed_does_not_boot()
    {
        var machine = Emptied();
        machine.TryFit(Card.WorkingVga, CoverOff);
        Assert.False(machine.Post().Boots);
        machine.TryScrew(CoverOff);
        Assert.True(machine.Post().Boots);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_result_is_the_same_over_repeated_power_cycles(bool working)
    {
        var machine = new Machine(working ? Card.WorkingVga : Card.DeadVga);
        for (var cycle = 0; cycle < PowerCycles; cycle++)
        {
            Assert.Equal(working, machine.PowerOn().Boots);
            Assert.True(machine.IsPoweredOn);
            machine.PowerOff();
            Assert.False(machine.IsPoweredOn);
        }
    }

    [Fact]
    public void Swapping_cards_back_and_forth_gives_each_card_its_own_result()
    {
        var machine = WithDeadCard();
        foreach (var working in new[] { false, true, false, true, true, false })
        {
            Assert.Null(machine.TryUnscrew(CoverOff));
            Assert.Null(machine.TryPull(CoverOff, out _));
            var card = working ? Card.WorkingVga : Card.DeadVga;
            Assert.Null(machine.TryFit(card, CoverOff));
            Assert.Null(machine.TryScrew(CoverOff));
            Assert.Equal(working, machine.PowerOn().Boots);
            machine.PowerOff();
        }
    }

    [Fact]
    public void Powering_on_twice_changes_nothing_the_second_time()
    {
        var machine = WithWorkingCard();
        var changes = 0;
        machine.Changed += () => changes++;
        machine.PowerOn();
        Assert.True(machine.PowerOn().Boots);
        machine.PowerOff();
        machine.PowerOff();
        Assert.Equal(PowerOnAndOff, changes);
    }

    [Fact]
    public void Booted_since_change_is_set_by_a_good_boot_and_cleared_by_any_change_to_the_card_or_screw()
    {
        var machine = WithWorkingCard();
        Assert.False(machine.BootedSinceChange);
        machine.PowerOn();
        Assert.True(machine.BootedSinceChange);
        machine.PowerOff();
        Assert.True(machine.BootedSinceChange);
        machine.TryUnscrew(CoverOff);
        Assert.False(machine.BootedSinceChange);
        machine.TryScrew(CoverOff);
        machine.PowerOn();
        Assert.True(machine.BootedSinceChange);
    }

    [Fact]
    public void A_failed_POST_does_not_count_as_a_boot()
    {
        var machine = WithDeadCard();
        machine.PowerOn();
        Assert.False(machine.BootedSinceChange);
    }

    [Fact]
    public void Every_slot_action_with_the_cover_on_is_refused_and_changes_nothing()
    {
        var machine = WithDeadCard();
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryUnscrew(CoverOn));
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryScrew(CoverOn));
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryPull(CoverOn, out var card));
        Assert.Null(card);
        Assert.Equal(Refusal.CoverMustBeOff, machine.TryFit(Card.WorkingVga, CoverOn));
        Assert.Equal(SlotState.Fitted, machine.Slot.State);
    }

    [Fact]
    public void Pulling_with_the_power_on_is_refused_even_with_the_screw_out()
    {
        var machine = WithDeadCard();
        machine.TryUnscrew(CoverOff);
        machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryPull(CoverOff, out var card));
        Assert.Null(card);
        Assert.Equal(SlotState.Seated, machine.Slot.State);
    }

    [Fact]
    public void Fitting_with_the_power_on_is_refused()
    {
        var machine = Emptied();
        machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, machine.TryFit(Card.WorkingVga, CoverOff));
        Assert.Equal(SlotState.Empty, machine.Slot.State);
    }

    [Fact]
    public void Pulling_with_the_screw_in_is_refused_by_the_slot()
    {
        Assert.Equal(Refusal.BracketScrewIn, WithDeadCard().TryPull(CoverOff, out _));
    }

    [Fact]
    public void Fitting_into_a_taken_slot_is_refused_by_the_slot()
    {
        Assert.Equal(Refusal.SlotTaken, WithDeadCard().TryFit(Card.WorkingVga, CoverOff));
    }

    [Fact]
    public void Pull_hands_back_the_card_that_was_in_the_slot()
    {
        var machine = WithDeadCard();
        machine.TryUnscrew(CoverOff);
        Assert.Null(machine.TryPull(CoverOff, out var card));
        Assert.Same(Card.DeadVga, card);
    }

    [Fact]
    public void The_parts_are_exactly_the_five_the_change_names()
    {
        Assert.Equal(
            [MachinePart.Case, MachinePart.IsaSlot, MachinePart.VgaCard, MachinePart.PowerSwitch, MachinePart.Monitor],
            Machine.Parts.OrderBy(p => (int)p));
        Assert.Equal(Enum.GetValues<MachinePart>().Length, Machine.Parts.Count);
    }

    [Fact]
    public void A_null_card_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => WithDeadCard().TryFit(null!, CoverOff));
    }

    [Fact]
    public void Toggling_the_power_switches_on_with_POST_s_result_and_then_off()
    {
        var machine = WithWorkingCard();
        var on = machine.TogglePower();
        Assert.Equal(machine.Post(), on);
        Assert.True(machine.IsPoweredOn);
        Assert.Null(machine.TogglePower());
        Assert.False(machine.IsPoweredOn);
    }

    [Theory]
    [InlineData(Tool.Hand)]
    [InlineData(Tool.Screwdriver)]
    public void Pressing_the_switch_with_any_tool_flips_the_power(Tool tool)
    {
        var machine = WithWorkingCard();
        Assert.Equal(machine.Post(), machine.PressSwitch(tool));
        Assert.True(machine.IsPoweredOn);
        Assert.Null(machine.PressSwitch(tool));
        Assert.False(machine.IsPoweredOn);
    }

    [Fact]
    public void Every_tool_there_is_flips_the_power_both_ways()
    {
        Assert.All(Enum.GetValues<Tool>(), tool =>
        {
            var machine = WithWorkingCard();
            machine.PressSwitch(tool);
            Assert.True(machine.IsPoweredOn);
            machine.PressSwitch(tool);
            Assert.False(machine.IsPoweredOn);
        });
    }

    [Fact]
    public void Toggling_a_dead_card_on_gives_the_video_code_and_does_not_boot()
    {
        var machine = WithDeadCard();
        Assert.Equal(new PostResult(false, BeepKind.VideoFault), machine.TogglePower());
        Assert.False(machine.BootedSinceChange);
    }

    [Fact]
    public void Reaching_the_card_needs_the_cover_off()
    {
        Assert.Null(Machine.Reach(CoverOff));
        Assert.Equal(Refusal.CoverMustBeOff, Machine.Reach(CoverOn));
        Assert.Equal(1, Machine.BracketScrews);
    }
}
