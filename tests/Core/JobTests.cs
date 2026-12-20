using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class JobTests
{
    private const int Start = 50;
    private const int Price = 45;
    private const int Pay = 120;
    private const bool CoverOff = true;
    private const int CoverScrews = 5;
    private const int OneScrewOut = CoverScrews - 1;
    private const int AcceptAndHandBack = 2; // one change announced for each
    private const int AltCriteria = 2; // the picture and the boot, as valid_alt.json lists them

    private const double StartUp = 1; // the machine's start-up delay, in seconds
    private const double JustUnder = 0.999; // short of the delay

    // The shipped list's places.
    private const int PictureAt = 0;
    private const int BootAt = 1;
    private const int CardAt = 2;
    private const int CoverAt = 3;
    private const int ScrewsAt = 4;

    private static readonly Closure Closed = new(true, CoverScrews);
    private static readonly Closure CoverRemoved = new(false, CoverScrews);

    private static IReadOnlyList<SuccessCriterion> Shipped => ShopTests.Shipped().Criteria;

    private static Machine BootedWithWorkingCard()
    {
        var machine = TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);
        machine.PowerOn();
        machine.Advance(StartUp);
        return machine;
    }

    // The card swapped for the working one, with the cover off, the power off and the machine not yet switched on.
    private static Machine FixedNotBooted()
    {
        var machine = TestMachines.Of(Card.DeadVga, startUpSeconds: StartUp);
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        machine.TryFit(TestMachines.CardConnector, Card.WorkingVga);
        machine.Screw();
        return machine;
    }

    // The machine's own facts, with the chassis as the test says it stands.
    private static HandBackFacts FactsOf(Machine machine, Closure closure) =>
        HandBackFacts.From(machine, TestMachines.CardConnector) with { CoverClosed = closure.CoverClosed, ScrewsIn = closure.ScrewsIn };

    private static Job Accepted(IReadOnlyList<SuccessCriterion>? criteria = null)
    {
        var job = new Job(Pay, criteria ?? Shipped);
        job.Accept();
        return job;
    }

    private static List<SuccessCriterion> Listing(params CriterionCheck[] checks) => [.. checks.Select(check => new SuccessCriterion(check, check.Id()))];

    [Fact]
    public void A_new_job_is_offered_and_accepting_opens_it_once()
    {
        var job = new Job(Pay, Shipped);
        Assert.Equal(JobState.Offered, job.State);
        Assert.True(job.Accept());
        Assert.Equal(JobState.Accepted, job.State);
        Assert.False(job.Accept());
    }

    [Fact]
    public void A_job_has_its_criteria_in_order_and_none_is_met_before_a_press()
    {
        var job = new Job(Pay, Shipped);
        Assert.Equal(Shipped, job.Criteria);
        Assert.Equal(Shipped.Count, job.MetAtLastCheck.Count);
        Assert.All(job.MetAtLastCheck, met => Assert.False(met));
        Assert.All(job.Marks, mark => Assert.Equal(CriterionMark.NotChecked, mark));
    }

    [Fact]
    public void One_press_with_nothing_right_crosses_every_criterion()
    {
        var job = Accepted();
        job.TryHandBack(new HandBackFacts(false, false, false, false, 0, CoverScrews), new Wallet(Start));
        Assert.Equal(Shipped.Count, job.Marks.Count);
        Assert.All(job.Marks, mark => Assert.Equal(CriterionMark.NotMet, mark));
    }

    [Fact]
    public void The_whole_arithmetic_is_start_minus_price_plus_pay()
    {
        var wallet = new Wallet(Start);
        new Stock("VGA card", Price, wallet, new RestPlace()).TryTake();
        Assert.Equal(Start - Price, wallet.Money);
        var job = Accepted();
        Assert.Equal(HandBackResult.Paid, job.TryHandBack(FactsOf(BootedWithWorkingCard(), Closed), wallet));
        Assert.Equal(Start - Price + Pay, wallet.Money);
        Assert.Equal(JobState.Closed, job.State);
    }

    [Fact]
    public void The_first_job_pays_with_the_card_fixed_booted_the_cover_on_and_five_screws_in_and_the_ticket_closes()
    {
        var machine = FixedNotBooted();
        machine.PowerOn();
        machine.Advance(StartUp);
        var wallet = new Wallet(Start);
        var job = Accepted();
        Assert.Equal(HandBackResult.Paid, job.TryHandBack(FactsOf(machine, Closed), wallet));
        Assert.Equal(Start + Pay, wallet.Money);
        Assert.Equal(JobState.Closed, job.State);
        Assert.All(job.MetAtLastCheck, met => Assert.True(met));
    }

    [Fact]
    public void The_shipped_job_and_the_alternative_job_judge_the_same_machine_by_their_own_lists()
    {
        var machine = BootedWithWorkingCard();
        var facts = FactsOf(machine, CoverRemoved);
        var wallet = new Wallet(Start);
        Assert.Equal(HandBackOutcome.NotDone, Accepted().TryHandBack(facts, wallet).Outcome);
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(HandBackResult.Paid, Accepted(ShopTests.Alt().Criteria).TryHandBack(facts, wallet));
        Assert.Equal(Start + Pay, wallet.Money);
        Assert.NotEqual(Shipped.Select(c => c.Check), ShopTests.Alt().Criteria.Select(c => c.Check));
    }

    [Fact]
    public void A_second_hand_back_is_refused_and_pays_nothing()
    {
        var wallet = new Wallet(Start);
        var job = Accepted();
        var facts = FactsOf(BootedWithWorkingCard(), Closed);
        job.TryHandBack(facts, wallet);
        Assert.Equal(HandBackResult.NoOpenJob, job.TryHandBack(facts, wallet));
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void Handing_back_a_job_not_yet_accepted_is_refused_and_checks_nothing()
    {
        var wallet = new Wallet(Start);
        var job = new Job(Pay, Shipped);
        var checks = 0;
        job.HandBackChecked += () => checks++;
        Assert.Equal(HandBackResult.NoOpenJob, job.TryHandBack(FactsOf(BootedWithWorkingCard(), Closed), wallet));
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(0, checks);
        Assert.All(job.MetAtLastCheck, met => Assert.False(met));
    }

    [Fact]
    public void A_picture_without_a_boot_meets_the_picture_and_not_the_boot()
    {
        var job = Accepted();
        var facts = new HandBackFacts(true, false, true, true, CoverScrews, CoverScrews);
        var result = job.TryHandBack(facts, new Wallet(Start));
        Assert.Equal(HandBackResult.NotDone(HandBackProblem.NotWorking), result);
        Assert.Equal([true, false, true, true, true], job.MetAtLastCheck);
        Assert.Equal([CriterionMark.Met, CriterionMark.NotMet, CriterionMark.Met, CriterionMark.Met, CriterionMark.Met], job.Marks);
    }

    [Fact]
    public void The_dead_card_screwed_in_is_secure_but_meets_neither_the_picture_nor_the_boot()
    {
        var machine = TestMachines.Of(Card.DeadVga, startUpSeconds: StartUp);
        machine.PowerOn();
        machine.Advance(StartUp);
        var wallet = new Wallet(Start);
        var job = Accepted();
        var result = job.TryHandBack(FactsOf(machine, Closed), wallet);
        Assert.Equal(HandBackResult.NotDone(HandBackProblem.NotWorking), result);
        Assert.False(job.MetAtLastCheck[PictureAt]);
        Assert.False(job.MetAtLastCheck[BootAt]);
        Assert.True(job.MetAtLastCheck[CardAt]);
        Assert.True(job.MetAtLastCheck[CoverAt]);
        Assert.True(job.MetAtLastCheck[ScrewsAt]);
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(JobState.Accepted, job.State);
    }

    [Fact]
    public void A_boot_that_ends_without_a_system_disk_still_boots_without_a_fault()
    {
        var text = ShopTests.ShippedText().Replace("\"prompt\": \"C:\\\\>\"", "\"prompt\": \"No system disk\"", StringComparison.Ordinal);
        Assert.Contains("No system disk", text, StringComparison.Ordinal);
        var data = ShopData.Parse(text, TestParts.Catalogue).Value;
        Assert.Equal("No system disk", data.Post.Prompt);
        var job = Accepted(data.Criteria);
        var machine = BootedWithWorkingCard();
        Assert.Equal(HandBackResult.Paid, job.TryHandBack(FactsOf(machine, Closed), new Wallet(Start)));
        Assert.True(job.MetAtLastCheck[BootAt]);
    }

    [Fact]
    public void The_cover_off_pays_nothing_keeps_the_job_open_and_counts_as_left_undone()
    {
        var wallet = new Wallet(Start);
        var job = Accepted();
        var result = job.TryHandBack(FactsOf(BootedWithWorkingCard(), CoverRemoved), wallet);
        Assert.Equal(HandBackOutcome.NotDone, result.Outcome);
        Assert.Equal(HandBackProblem.LeftUndone, result.Problem);
        Assert.Equal(CriterionMark.NotMet, job.Marks[CoverAt]);
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(JobState.Accepted, job.State);
    }

    // Kieron, 16 Dec 2026: the card's screw was forgotten in a playtest, and nothing pointed at it.
    [Fact]
    public void A_working_card_seated_but_not_screwed_in_boots_but_is_not_secure_so_it_counts_as_left_undone()
    {
        var machine = TestMachines.Of(Card.WorkingVga, startUpSeconds: StartUp);
        machine.Unscrew();
        machine.PowerOn();
        machine.Advance(StartUp);
        var job = Accepted();
        var wallet = new Wallet(Start);
        var result = job.TryHandBack(FactsOf(machine, Closed), wallet);
        Assert.Equal(HandBackResult.NotDone(HandBackProblem.LeftUndone), result);
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(JobState.Accepted, job.State);
        Assert.Equal(CriterionMark.NotMet, job.Marks[CardAt]);
        Assert.Equal(Enumerable.Range(0, Shipped.Count).Select(at => at != CardAt), job.MetAtLastCheck);
        machine.Screw();
        job.TryHandBack(FactsOf(machine, Closed), new Wallet(Start));
        Assert.Equal(CriterionMark.Met, job.Marks[CardAt]);
    }

    [Fact]
    public void An_empty_slot_is_not_a_secure_card()
    {
        var machine = BootedWithWorkingCard();
        machine.PowerOff();
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        Assert.Equal(SlotState.Empty, machine.SlotState());
        var job = Accepted();
        job.TryHandBack(FactsOf(machine, Closed), new Wallet(Start));
        Assert.Equal(CriterionMark.NotMet, job.Marks[CardAt]);
    }

    [Theory]
    [InlineData(PictureAt, HandBackProblem.NotWorking)]
    [InlineData(BootAt, HandBackProblem.NotWorking)]
    [InlineData(CardAt, HandBackProblem.LeftUndone)]
    [InlineData(CoverAt, HandBackProblem.LeftUndone)]
    [InlineData(ScrewsAt, HandBackProblem.LeftUndone)]
    public void Each_criterion_failing_alone_gives_its_own_kind_of_problem(int failing, HandBackProblem expected)
    {
        var facts = new HandBackFacts(failing != PictureAt, failing != BootAt, failing != CardAt, failing != CoverAt, failing == ScrewsAt ? 0 : CoverScrews, CoverScrews);
        var job = Accepted();
        var result = job.TryHandBack(facts, new Wallet(Start));
        Assert.Equal(HandBackResult.NotDone(expected), result);
        Assert.Equal(Enumerable.Range(0, Shipped.Count).Select(at => at != failing), job.MetAtLastCheck);
    }

    [Fact]
    public void With_both_kinds_unmet_it_still_does_not_work_whatever_the_list_s_order_and_the_money_does_not_move()
    {
        var wallet = new Wallet(Start);
        var facts = new HandBackFacts(true, false, true, false, 0, CoverScrews);
        var result = Accepted().TryHandBack(facts, wallet);
        Assert.Equal(HandBackProblem.NotWorking, result.Problem);
        Assert.Equal(Start, wallet.Money);
        var reversed = Listing(CriterionCheck.CoverScrewsIn, CoverCheck, CriterionCheck.BootsWithoutFault, CriterionCheck.ShowsPicture);
        var reordered = Accepted(reversed).TryHandBack(facts, wallet);
        Assert.Equal(HandBackProblem.NotWorking, reordered.Problem);
        Assert.Equal(Start, wallet.Money);
    }

    private const CriterionCheck CoverCheck = CriterionCheck.CoverOn;

    [Fact]
    public void Every_press_judges_the_whole_list_afresh()
    {
        var job = Accepted();
        var wallet = new Wallet(Start);
        var machine = BootedWithWorkingCard();
        job.TryHandBack(FactsOf(machine, Closed with { ScrewsIn = OneScrewOut }), wallet);
        Assert.False(job.MetAtLastCheck[ScrewsAt]);
        var second = job.TryHandBack(FactsOf(machine, CoverRemoved), wallet);
        var fresh = Accepted().TryHandBack(FactsOf(machine, CoverRemoved), new Wallet(Start));
        Assert.Equal(fresh, second);
        Assert.Equal([true, true, true, false, true], job.MetAtLastCheck);
        var third = job.TryHandBack(FactsOf(machine, Closed), wallet);
        Assert.Equal(HandBackResult.Paid, third);
    }

    [Fact]
    public void A_criterion_met_on_one_press_and_not_on_the_next_loses_its_tick_and_the_machine_is_refused_for_it()
    {
        var machine = FixedNotBooted();
        var job = Accepted();
        var wallet = new Wallet(Start);
        Assert.Equal(HandBackProblem.NotWorking, job.TryHandBack(FactsOf(machine, Closed), wallet).Problem);
        Assert.Equal([false, false, true, true, true], job.MetAtLastCheck);
        machine.PowerOn();
        machine.Advance(StartUp);
        var result = job.TryHandBack(FactsOf(machine, Closed with { ScrewsIn = OneScrewOut }), wallet);
        Assert.Equal(HandBackProblem.LeftUndone, result.Problem);
        Assert.Equal([true, true, true, true, false], job.MetAtLastCheck);
    }

    [Fact]
    public void A_working_card_fitted_but_never_powered_on_since_is_refused_for_the_picture()
    {
        var machine = FixedNotBooted();
        var result = Accepted().TryHandBack(FactsOf(machine, Closed), new Wallet(Start));
        Assert.Equal(HandBackProblem.NotWorking, result.Problem);
    }

    [Fact]
    public void A_card_swapped_after_an_earlier_boot_is_refused_until_the_machine_has_booted_again()
    {
        var machine = BootedWithWorkingCard();
        machine.PowerOff();
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        machine.TryFit(TestMachines.CardConnector, Card.WorkingVga);
        machine.Screw();
        var result = Accepted().TryHandBack(FactsOf(machine, Closed), new Wallet(Start));
        Assert.Equal(HandBackProblem.NotWorking, result.Problem);
    }

    [Fact]
    public void A_newly_fitted_working_card_is_refused_during_its_first_delay_and_paid_once_the_checks_have_booted_it()
    {
        var machine = FixedNotBooted();
        var wallet = new Wallet(Start);
        var job = Accepted();
        machine.PowerOn();
        machine.Advance(JustUnder);
        Assert.Equal(HandBackOutcome.NotDone, job.TryHandBack(FactsOf(machine, Closed), wallet).Outcome);
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(JobState.Accepted, job.State);
        machine.Advance(StartUp - JustUnder);
        Assert.Equal(HandBackResult.Paid, job.TryHandBack(FactsOf(machine, Closed), wallet));
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void A_machine_that_booted_earlier_can_be_handed_back_during_a_later_delay()
    {
        var machine = BootedWithWorkingCard();
        machine.PowerOff();
        machine.PowerOn();
        machine.Advance(JustUnder);
        var wallet = new Wallet(Start);
        Assert.Equal(HandBackResult.Paid, Accepted().TryHandBack(FactsOf(machine, Closed), wallet));
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void A_working_card_tested_and_then_unscrewed_is_refused_as_left_undone()
    {
        var machine = BootedWithWorkingCard();
        machine.PowerOff();
        machine.Unscrew();
        Assert.Equal(HandBackProblem.LeftUndone, Accepted().TryHandBack(FactsOf(machine, Closed), new Wallet(Start)).Problem);
    }

    [Fact]
    public void An_entry_with_only_a_check_and_words_is_required_so_the_job_pays_only_when_each_is_met()
    {
        var alt = ShopTests.Alt().Criteria;
        Assert.Equal(AltCriteria, alt.Count);
        var wallet = new Wallet(Start);
        var job = Accepted(alt);
        var picture = new HandBackFacts(true, false, true, true, CoverScrews, CoverScrews);
        Assert.Equal(HandBackResult.NotDone(HandBackProblem.NotWorking), job.TryHandBack(picture, wallet));
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(HandBackResult.Paid, job.TryHandBack(picture with { ChecksPassed = true }, wallet));
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void The_money_changes_by_exactly_the_pay_when_all_are_met_and_not_at_all_otherwise()
    {
        var machine = BootedWithWorkingCard();
        var wallet = new Wallet(Start);
        var job = Accepted();
        foreach (var facts in new[]
        {
            FactsOf(machine, CoverRemoved),
            FactsOf(machine, Closed with { ScrewsIn = 0 }),
            new HandBackFacts(false, true, true, true, CoverScrews, CoverScrews),
            new HandBackFacts(true, false, true, true, CoverScrews, CoverScrews),
        })
        {
            job.TryHandBack(facts, wallet);
            Assert.Equal(Start, wallet.Money);
        }

        job.TryHandBack(FactsOf(machine, Closed), wallet);
        Assert.Equal(Start + Pay, wallet.Money);
    }

    [Fact]
    public void A_refused_press_announces_the_check_only_and_a_paid_one_announces_the_check_then_the_state()
    {
        var job = new Job(Pay, Shipped);
        var changes = 0;
        var checks = 0;
        job.Changed += () => changes++;
        job.HandBackChecked += () => checks++;
        job.Accept();
        Assert.Equal(1, changes);
        job.TryHandBack(FactsOf(BootedWithWorkingCard(), CoverRemoved), new Wallet(Start));
        Assert.Equal(1, changes);
        Assert.Equal(1, checks);
        job.TryHandBack(FactsOf(BootedWithWorkingCard(), Closed), new Wallet(Start));
        Assert.Equal(AcceptAndHandBack, changes);
        Assert.Equal(AcceptAndHandBack, checks);
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        var job = new Job(Pay, Shipped);
        var facts = FactsOf(BootedWithWorkingCard(), Closed);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Job(-1, Shipped));
        Assert.Throws<ArgumentNullException>(() => new Job(Pay, null!));
        Assert.Throws<ArgumentException>(() => new Job(Pay, []));
        Assert.Throws<ArgumentNullException>(() => job.TryHandBack(null!, new Wallet(Start)));
        Assert.Throws<ArgumentNullException>(() => job.TryHandBack(facts, null!));
    }
}
