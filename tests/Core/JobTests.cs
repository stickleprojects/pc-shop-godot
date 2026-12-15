using System;
using Xunit;

namespace PcShop.Core.Tests;

public class JobTests
{
    private const int Start = 50;
    private const int Price = 45;
    private const int Pay = 120;
    private const bool CoverOff = true;

    private static Machine BootedWithWorkingCard()
    {
        var machine = new Machine(Card.WorkingVga);
        machine.PowerOn();
        return machine;
    }

    private static Job Accepted()
    {
        var job = new Job(Pay);
        job.Accept();
        return job;
    }

    [Fact]
    public void A_new_job_is_offered_and_accepting_opens_it_once()
    {
        var job = new Job(Pay);
        Assert.Equal(JobState.Offered, job.State);
        Assert.True(job.Accept());
        Assert.Equal(JobState.Accepted, job.State);
        Assert.False(job.Accept());
    }

    [Fact]
    public void The_whole_arithmetic_is_start_minus_price_plus_pay()
    {
        var wallet = new Wallet(Start);
        new Stock("VGA card", Price, wallet, new RestPlace()).TryTake();
        Assert.Equal(Start - Price, wallet.Money);
        var job = Accepted();
        Assert.Null(job.TryHandBack(BootedWithWorkingCard(), wallet));
        Assert.Equal(Start - Price + Pay, wallet.Money);
        Assert.Equal(JobState.Closed, job.State);
    }

    [Fact]
    public void A_second_hand_back_is_refused_and_pays_nothing()
    {
        var wallet = new Wallet(Start);
        var job = Accepted();
        var machine = BootedWithWorkingCard();
        job.TryHandBack(machine, wallet);
        Assert.Equal(Refusal.NoOpenJob, job.TryHandBack(machine, wallet));
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void Handing_back_a_job_not_yet_accepted_is_refused()
    {
        var wallet = new Wallet(Start);
        Assert.Equal(Refusal.NoOpenJob, new Job(Pay).TryHandBack(BootedWithWorkingCard(), wallet));
        Assert.Equal(Start, wallet.Money);
    }

    [Fact]
    public void The_dead_card_fitted_is_refused_with_money_and_ticket_unchanged()
    {
        var wallet = new Wallet(Start);
        var job = Accepted();
        var machine = new Machine(Card.DeadVga);
        machine.PowerOn();
        Assert.Equal(Refusal.DoesNotBoot, job.TryHandBack(machine, wallet));
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(JobState.Accepted, job.State);
    }

    [Fact]
    public void A_working_card_fitted_but_never_powered_on_since_is_refused()
    {
        var machine = new Machine(Card.DeadVga);
        machine.TryUnscrew(CoverOff);
        machine.TryPull(CoverOff, out _);
        machine.TryFit(Card.WorkingVga, CoverOff);
        machine.TryScrew(CoverOff);
        var wallet = new Wallet(Start);
        Assert.Equal(Refusal.DoesNotBoot, Accepted().TryHandBack(machine, wallet));
    }

    [Fact]
    public void A_working_card_unscrewed_after_the_boot_is_refused()
    {
        var machine = BootedWithWorkingCard();
        machine.PowerOff();
        machine.TryUnscrew(CoverOff);
        Assert.Equal(Refusal.DoesNotBoot, Accepted().TryHandBack(machine, new Wallet(Start)));
    }

    [Fact]
    public void Changes_are_announced_and_bad_arguments_are_programming_errors()
    {
        var job = new Job(Pay);
        var changes = 0;
        job.Changed += () => changes++;
        job.Accept();
        job.TryHandBack(BootedWithWorkingCard(), new Wallet(Start));
        Assert.Equal(AcceptAndHandBack, changes);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Job(-1));
        Assert.Throws<ArgumentNullException>(() => job.TryHandBack(null!, new Wallet(Start)));
        Assert.Throws<ArgumentNullException>(() => job.TryHandBack(BootedWithWorkingCard(), null!));
    }

    private const int AcceptAndHandBack = 2; // one change announced for each
}
