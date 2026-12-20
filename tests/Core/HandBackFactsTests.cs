using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class HandBackFactsTests
{
    private const bool CoverOff = true;
    private const double StartUp = 1; // the machine's start-up delay, in seconds
    private const double JustUnder = 0.999; // short of the delay
    private const int CoverScrews = 5;
    private const int OneScrewOut = CoverScrews - 1;

    private static readonly CaseClosure Closed = new(true, CoverScrews, CoverScrews);

    private static Machine Booted()
    {
        var machine = TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);
        machine.PowerOn();
        machine.Advance(StartUp);
        return machine;
    }

    private static void AssertBothMet(Machine machine)
    {
        var facts = HandBackFacts.From(machine, Closed);
        Assert.True(facts.Meets(CriterionCheck.ShowsPicture));
        Assert.True(facts.Meets(CriterionCheck.BootsWithoutFault));
    }

    private static void AssertNeitherMet(Machine machine)
    {
        var facts = HandBackFacts.From(machine, Closed);
        Assert.False(facts.Meets(CriterionCheck.ShowsPicture));
        Assert.False(facts.Meets(CriterionCheck.BootsWithoutFault));
    }

    [Fact]
    public void Each_check_is_judged_on_its_own_fact()
    {
        var all = new HandBackFacts(true, true, true, true, CoverScrews, CoverScrews);
        Assert.All(Enum.GetValues<CriterionCheck>(), check => Assert.True(all.Meets(check)));
        Assert.False((all with { PictureSeen = false }).Meets(CriterionCheck.ShowsPicture));
        Assert.False((all with { ChecksPassed = false }).Meets(CriterionCheck.BootsWithoutFault));
        Assert.False((all with { CoverClosed = false }).Meets(CriterionCheck.CoverOn));
        Assert.False((all with { ScrewsIn = OneScrewOut }).Meets(CriterionCheck.CoverScrewsIn));
        Assert.False((all with { ScrewsIn = 0 }).Meets(CriterionCheck.CoverScrewsIn));
    }

    [Fact]
    public void A_fault_may_fail_one_check_and_pass_another()
    {
        var picture = new HandBackFacts(true, false, true, true, CoverScrews, CoverScrews);
        Assert.True(picture.Meets(CriterionCheck.ShowsPicture));
        Assert.False(picture.Meets(CriterionCheck.BootsWithoutFault));
        Assert.True(picture.Meets(CriterionCheck.CoverOn));
        Assert.True(picture.Meets(CriterionCheck.CoverScrewsIn));
    }

    [Fact]
    public void An_unknown_check_is_a_programming_error()
    {
        const int Undefined = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => new HandBackFacts(true, true, true, true, 0, 0).Meets((CriterionCheck)Undefined));
        Assert.Throws<ArgumentNullException>(() => HandBackFacts.From(null!, Closed));
    }

    [Fact]
    public void Facts_from_a_machine_and_its_case_carry_both_of_them()
    {
        var facts = HandBackFacts.From(Booted(), new CaseClosure(false, OneScrewOut, CoverScrews));
        Assert.Equal(new HandBackFacts(true, true, true, false, OneScrewOut, CoverScrews), facts);
    }

    [Fact]
    public void Picture_and_boot_are_both_met_after_the_checks_pass_and_stay_met_whatever_the_cover_does()
    {
        var machine = Booted();
        AssertBothMet(machine);
        var coverOff = HandBackFacts.From(machine, new CaseClosure(false, 0, CoverScrews));
        Assert.True(coverOff.Meets(CriterionCheck.ShowsPicture));
        Assert.True(coverOff.Meets(CriterionCheck.BootsWithoutFault));
        Assert.False(coverOff.Meets(CriterionCheck.CoverOn));
        AssertBothMet(machine);
    }

    [Fact]
    public void Picture_and_boot_stay_met_with_the_power_off_and_in_a_later_start_up_delay()
    {
        var machine = Booted();
        machine.PowerOff();
        AssertBothMet(machine);
        machine.PowerOn();
        machine.Advance(JustUnder);
        AssertBothMet(machine);
    }

    [Fact]
    public void Changing_the_card_clears_both_until_the_checks_pass_again_and_its_screw_does_not()
    {
        var machine = Booted();
        machine.PowerOff();
        machine.TryUnscrew(CoverOff);
        AssertBothMet(machine);
        machine.TryScrew(CoverOff);
        AssertBothMet(machine);
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out var card);
        AssertNeitherMet(machine);
        machine.TryFit(card!, CoverOff);
        AssertNeitherMet(machine);
        machine.TryScrew(CoverOff);
        AssertNeitherMet(machine);
        machine.PowerOn();
        machine.Advance(JustUnder);
        AssertNeitherMet(machine);
        machine.Advance(StartUp - JustUnder);
        AssertBothMet(machine);
        machine.PowerOff();
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out _);
        AssertNeitherMet(machine);
    }

    [Fact]
    public void The_dead_card_meets_neither_picture_nor_boot()
    {
        var machine = TestMachines.Of(Card.DeadVga, startUpSeconds: StartUp);
        machine.PowerOn();
        machine.Advance(StartUp);
        AssertNeitherMet(machine);
    }
}
