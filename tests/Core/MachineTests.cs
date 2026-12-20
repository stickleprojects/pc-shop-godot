using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class MachineTests
{
    private const bool CoverOff = true;
    private const bool CoverOn = false;
    private const int PowerCycles = 10;
    private const int PowerOnAndOff = 2; // the changes announced by one switch-on and one switch-off

    private const double StartUp = 1; // the shipped machine's start-up delay, in seconds
    private const double JustUnder = 0.999; // short of the delay
    private const double Rest = StartUp - JustUnder; // what is left of it after JustUnder
    private const double EarlyPart = 0.4; // the first part of the delay in the pause test
    private const double LaterPart = StartUp - EarlyPart; // what is left after EarlyPart
    private const double CustomStartUp = 2.5; // another machine's delay, as the data may give
    private const int SmallSteps = 1000; // many steps that add up to the delay
    private const int ManyDelays = 5; // how long the machine is left on, in delays, to show no check ever comes

    private static readonly PostResult VideoStop = new(PostStage.Video, false, BeepKind.VideoFault, null); // the dead card or no card: the screen stays blank

    private static Machine WithDeadCard() => TestMachines.Of(Card.DeadVga, startUpSeconds: StartUp);

    private static Machine WithWorkingCard() => TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);

    // Switches on and lets the whole start-up delay pass: the checks have run, and their result is returned.
    private static PostResult SwitchOnAndCheck(Machine machine)
    {
        PostResult? result = null;
        machine.Checked += r => result = r;
        machine.PowerOn();
        machine.Advance(machine.StartUpSeconds);
        return result ?? throw new InvalidOperationException("the checks did not run");
    }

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
        Assert.True(WithDeadCard().PowerSupply.FanWorks);
        Assert.False(TestMachines.Of(Card.DeadVga, fanWorks: false).PowerSupply.FanWorks);
    }

    [Fact]
    public void The_picture_is_set_by_POST_at_the_checks_and_cleared_at_power_off()
    {
        var machine = WithWorkingCard();
        Assert.False(machine.HasPicture);
        machine.PowerOn();
        Assert.False(machine.HasPicture);
        machine.Advance(StartUp);
        Assert.True(machine.HasPicture);
        machine.PowerOff();
        Assert.False(machine.HasPicture);
        var dead = WithDeadCard();
        SwitchOnAndCheck(dead);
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
    public void A_working_card_seated_but_not_screwed_boots_with_a_picture()
    {
        var machine = Emptied();
        machine.TryFit(Card.WorkingVga, CoverOff);
        var result = machine.Post();
        Assert.True(result.Boots);
        Assert.True(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
        machine.TryScrew(CoverOff);
        Assert.Equal(result, machine.Post());
    }

    [Fact]
    public void The_last_result_survives_the_bracket_screw_going_out_and_in()
    {
        var machine = WithWorkingCard();
        SwitchOnAndCheck(machine);
        Assert.True(machine.BootedSinceChange);
        Assert.True(machine.ShowedPictureSinceChange);
        machine.TryUnscrew(CoverOff);
        Assert.True(machine.BootedSinceChange);
        Assert.True(machine.ShowedPictureSinceChange);
        machine.TryScrew(CoverOff);
        Assert.True(machine.BootedSinceChange);
        Assert.True(machine.ShowedPictureSinceChange);
    }

    [Fact]
    public void Pulling_a_card_clears_the_last_result_and_fitting_one_leaves_it_clear_until_the_next_checks()
    {
        var machine = WithWorkingCard();
        SwitchOnAndCheck(machine);
        machine.PowerOff();
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out _);
        Assert.False(machine.BootedSinceChange);
        Assert.False(machine.ShowedPictureSinceChange);
        machine.TryFit(Card.WorkingVga, CoverOff);
        Assert.False(machine.BootedSinceChange);
        Assert.False(machine.ShowedPictureSinceChange);
        SwitchOnAndCheck(machine);
        Assert.True(machine.BootedSinceChange);
    }

    [Fact]
    public void A_machine_needs_at_least_one_drive_and_a_power_supply()
    {
        Assert.Throws<ArgumentException>(() => new Machine(new PowerSupply(TestMachines.ShippedFanId), Card.WorkingVga, []));
        Assert.Throws<ArgumentNullException>(() => new Machine(null!, Card.WorkingVga, TestMachines.OneDisk));
        Assert.Throws<ArgumentNullException>(() => new Machine(new PowerSupply(TestMachines.ShippedFanId), Card.WorkingVga, null!));
    }

    [Fact]
    public void A_repaired_machine_starts_from_its_hard_disk()
    {
        var result = WithWorkingCard().Post();
        Assert.Equal(new PostResult(null, true, BeepKind.GoodBoot, new HardDisk(TestMachines.ShippedDiskMegabytes)), result);
        Assert.Same(TestMachines.OneDisk[0], WithWorkingCard().Drives[0]);
    }

    [Fact]
    public void The_machine_answers_each_stage_and_refuses_a_stage_it_does_not_know()
    {
        var machine = WithDeadCard();
        Assert.Equal(StageAnswer.Healthy, machine.AnswerAt(PostStage.Power));
        Assert.Equal(StageAnswer.Healthy, machine.AnswerAt(PostStage.Cpu));
        Assert.Equal(StageAnswer.Healthy, machine.AnswerAt(PostStage.Memory));
        Assert.Equal(StageAnswer.Dead, machine.AnswerAt(PostStage.Video));
        Assert.Equal(StageAnswer.Healthy, machine.AnswerAt(PostStage.Drives));
        Assert.Throws<ArgumentOutOfRangeException>(() => machine.AnswerAt((PostStage)(-1)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_result_is_the_same_over_repeated_power_cycles(bool working)
    {
        var machine = TestMachines.Of(working ? Card.WorkingVga : Card.DeadVga, startUpSeconds: StartUp);
        for (var cycle = 0; cycle < PowerCycles; cycle++)
        {
            Assert.Equal(working, SwitchOnAndCheck(machine).Boots);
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
            Assert.Equal(working, SwitchOnAndCheck(machine).Boots);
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
        machine.PowerOn();
        machine.PowerOff();
        machine.PowerOff();
        Assert.Equal(PowerOnAndOff, changes);
    }

    [Fact]
    public void Booted_since_change_is_set_by_a_good_boot_and_cleared_by_pulling_or_fitting_a_card()
    {
        var machine = WithWorkingCard();
        Assert.False(machine.BootedSinceChange);
        SwitchOnAndCheck(machine);
        Assert.True(machine.BootedSinceChange);
        machine.PowerOff();
        Assert.True(machine.BootedSinceChange);
        machine.TryUnscrew(CoverOff);
        Assert.True(machine.BootedSinceChange);
        machine.TryPull(CoverOff, out var card);
        Assert.False(machine.BootedSinceChange);
        machine.TryFit(card!, CoverOff);
        SwitchOnAndCheck(machine);
        Assert.True(machine.BootedSinceChange);
    }

    [Fact]
    public void Showed_picture_since_change_is_set_by_the_checks_kept_at_power_off_and_cleared_by_pulling_or_fitting_a_card()
    {
        var machine = WithWorkingCard();
        Assert.False(machine.ShowedPictureSinceChange);
        machine.PowerOn();
        Assert.False(machine.ShowedPictureSinceChange);
        machine.Advance(StartUp);
        Assert.True(machine.ShowedPictureSinceChange);
        machine.PowerOff();
        Assert.True(machine.ShowedPictureSinceChange);
        Assert.False(machine.HasPicture);
        machine.PowerOn();
        Assert.True(machine.ShowedPictureSinceChange);
        machine.PowerOff();
        machine.TryUnscrew(CoverOff);
        Assert.True(machine.ShowedPictureSinceChange);
        machine.TryPull(CoverOff, out var card);
        Assert.False(machine.ShowedPictureSinceChange);
        machine.TryFit(card!, CoverOff);
        SwitchOnAndCheck(machine);
        Assert.True(machine.ShowedPictureSinceChange);
    }

    [Fact]
    public void A_failed_POST_does_not_count_as_a_picture_and_the_cover_does_not_matter()
    {
        var dead = WithDeadCard();
        SwitchOnAndCheck(dead);
        Assert.False(dead.ShowedPictureSinceChange);
        var machine = WithWorkingCard();
        SwitchOnAndCheck(machine);
        machine.TryUnscrew(CoverOn);
        Assert.True(machine.ShowedPictureSinceChange);
        Assert.True(machine.BootedSinceChange);
    }

    [Fact]
    public void A_failed_POST_does_not_count_as_a_boot()
    {
        var machine = WithDeadCard();
        SwitchOnAndCheck(machine);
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
    public void The_parts_are_exactly_the_seven_the_machine_names()
    {
        Assert.Equal(
            [MachinePart.Case, MachinePart.IsaSlot, MachinePart.VgaCard, MachinePart.PowerSupply, MachinePart.HardDisk, MachinePart.PowerSwitch, MachinePart.Monitor],
            Machine.Parts.OrderBy(p => (int)p));
        Assert.Equal(Enum.GetValues<MachinePart>().Length, Machine.Parts.Count);
    }

    [Fact]
    public void A_null_card_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => WithDeadCard().TryFit(null!, CoverOff));
    }

    [Fact]
    public void Toggling_the_power_switches_on_without_any_result_yet_and_then_off()
    {
        var machine = WithWorkingCard();
        machine.TogglePower();
        Assert.True(machine.IsPoweredOn);
        Assert.False(machine.HasPicture);
        machine.TogglePower();
        Assert.False(machine.IsPoweredOn);
    }

    [Theory]
    [InlineData(Tool.Hand)]
    [InlineData(Tool.Screwdriver)]
    public void Pressing_the_switch_with_any_tool_flips_the_power(Tool tool)
    {
        var machine = WithWorkingCard();
        machine.PressSwitch(tool);
        Assert.True(machine.IsPoweredOn);
        machine.PressSwitch(tool);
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
    public void A_dead_card_gives_the_video_code_at_the_checks_and_does_not_boot()
    {
        var machine = WithDeadCard();
        Assert.Equal(VideoStop, SwitchOnAndCheck(machine));
        Assert.False(machine.BootedSinceChange);
    }

    [Fact]
    public void Switched_on_the_power_signs_are_on_and_nothing_is_checked_until_the_delay_has_passed()
    {
        var machine = WithWorkingCard();
        var checks = new List<PostResult>();
        machine.Checked += checks.Add;
        machine.PowerOn();
        var signs = PowerSigns.Of(machine);
        Assert.True(signs.CaseLedLit);
        Assert.True(signs.FanWhirrs);
        Assert.True(machine.IsStartingUp);
        Assert.Empty(checks);
        machine.Advance(JustUnder);
        Assert.Empty(checks);
        Assert.True(machine.IsStartingUp);
        Assert.False(machine.HasPicture);
        machine.Advance(Rest);
        Assert.Single(checks);
        Assert.Equal(machine.Post(), checks[0]);
        Assert.False(machine.IsStartingUp);
        Assert.True(machine.HasPicture);
        machine.Advance(StartUp);
        Assert.Single(checks);
    }

    [Fact]
    public void A_machine_with_another_delay_runs_its_checks_after_that_delay()
    {
        var machine = TestMachines.Of(Card.WorkingVga, startUpSeconds: CustomStartUp);
        var checks = 0;
        machine.Checked += _ => checks++;
        machine.PowerOn();
        machine.Advance(StartUp);
        machine.Advance(StartUp);
        Assert.Equal(0, checks);
        machine.Advance(CustomStartUp - (StartUp + StartUp));
        Assert.Equal(1, checks);
    }

    [Fact]
    public void A_machine_with_no_delay_checks_on_the_first_time_passed_in()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        machine.PowerOn();
        Assert.False(machine.HasPicture);
        machine.Advance(0);
        Assert.True(machine.HasPicture);
    }

    [Fact]
    public void Many_small_steps_that_add_up_to_the_delay_still_reach_it()
    {
        var machine = WithWorkingCard();
        machine.PowerOn();
        for (var step = 0; step < SmallSteps; step++)
        {
            machine.Advance(StartUp / SmallSteps);
        }

        Assert.True(machine.HasPicture);
    }

    [Fact]
    public void Time_passed_with_the_power_off_counts_for_nothing()
    {
        var machine = WithWorkingCard();
        machine.Advance(StartUp * ManyDelays);
        machine.PowerOn();
        Assert.False(machine.HasPicture);
        machine.Advance(JustUnder);
        Assert.False(machine.HasPicture);
    }

    [Fact]
    public void With_no_time_passed_in_nothing_moves()
    {
        var machine = WithWorkingCard();
        var checks = 0;
        machine.Checked += _ => checks++;
        machine.PowerOn();
        machine.Advance(EarlyPart);
        machine.Advance(0);
        Assert.Equal(0, checks);
        Assert.True(machine.IsStartingUp);
        machine.Advance(LaterPart);
        Assert.Equal(1, checks);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Bad_time_is_a_programming_error_and_changes_nothing(double seconds)
    {
        var machine = WithWorkingCard();
        machine.PowerOn();
        Assert.Throws<ArgumentOutOfRangeException>(() => machine.Advance(seconds));
        Assert.True(machine.IsStartingUp);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_bad_start_up_delay_is_a_programming_error(double seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TestMachines.Of(Card.WorkingVga, startUpSeconds: seconds));
    }

    [Fact]
    public void Switching_off_during_the_delay_stops_the_signs_at_once_and_no_check_ever_comes()
    {
        var machine = WithWorkingCard();
        var checks = 0;
        machine.Checked += _ => checks++;
        machine.PowerOn();
        machine.Advance(EarlyPart);
        machine.PowerOff();
        var signs = PowerSigns.Of(machine);
        Assert.False(signs.CaseLedLit);
        Assert.False(signs.FanWhirrs);
        Assert.False(machine.IsStartingUp);
        machine.Advance(StartUp * ManyDelays);
        Assert.Equal(0, checks);
        Assert.False(machine.HasPicture);
    }

    [Fact]
    public void Switching_on_again_after_a_cancel_needs_a_full_new_delay()
    {
        var machine = WithWorkingCard();
        var checks = 0;
        machine.Checked += _ => checks++;
        machine.PowerOn();
        machine.Advance(JustUnder);
        machine.PowerOff();
        machine.PowerOn();
        machine.Advance(JustUnder);
        Assert.Equal(0, checks);
        machine.Advance(Rest);
        Assert.Equal(1, checks);
    }

    [Fact]
    public void An_earlier_boot_still_counts_during_a_later_delay_and_a_new_delay_does_not_boot_a_machine_that_never_did()
    {
        var booted = WithWorkingCard();
        SwitchOnAndCheck(booted);
        booted.PowerOff();
        booted.PowerOn();
        Assert.True(booted.BootedSinceChange);
        var fresh = WithWorkingCard();
        fresh.PowerOn();
        Assert.False(fresh.BootedSinceChange);
        fresh.Advance(JustUnder);
        Assert.False(fresh.BootedSinceChange);
    }

    [Fact]
    public void Undoing_the_bracket_screw_during_the_delay_does_not_change_what_the_checks_find()
    {
        var machine = WithWorkingCard();
        PostResult? result = null;
        machine.Checked += r => result = r;
        machine.PowerOn();
        machine.Advance(EarlyPart);
        machine.TryUnscrew(CoverOff);
        machine.Advance(LaterPart);
        Assert.NotNull(result);
        Assert.True(result.Boots);
        Assert.True(machine.HasPicture);
        Assert.True(machine.BootedSinceChange);
    }

    [Fact]
    public void Reaching_the_card_needs_the_cover_off()
    {
        Assert.Null(Machine.Reach(CoverOff));
        Assert.Equal(Refusal.CoverMustBeOff, Machine.Reach(CoverOn));
        Assert.Equal(1, Machine.BracketScrews);
    }
}
