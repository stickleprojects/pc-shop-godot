using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

/// <summary>
/// R10, R3 (AC11): after the working card is fitted and the machine has booted, the ticket's Hand back button pays the job and closes the ticket, and a second
/// hand-back is not possible. Success criteria (change 0016): every press checks the whole list afresh, the ticket's marks change only at a press, and the customer's
/// reply says only what kind of thing is wrong while the marks say what.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandBackTest
{
    private static async Task Press(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static void AssertReplyOfKind(ISceneRunner runner, HandBackProblem kind)
    {
        var hud = HudOf(runner);
        AssertThat(hud.Message.Visible).OverrideFailureMessage("the customer said nothing").IsTrue();
        AssertThat(BenchOf(runner).Shop.Data.NotDoneReplies[kind]).Contains(hud.Message.Text.Text);
    }

    private static void AssertMarks(ISceneRunner runner, params (CriterionCheck Check, CriterionMark Mark)[] expected)
    {
        foreach (var (check, mark) in expected)
        {
            AssertThat(MarkOf(runner, check)).OverrideFailureMessage($"the mark of {check}").IsEqual(mark);
        }
    }

    // A working card fitted and screwed, the machine switched on and its checks run; the cover is still off.
    private static async Task FixAndBoot(ISceneRunner runner)
    {
        await SwapCard(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
    }

    [TestCase]
    public async Task Handing_back_a_booted_machine_pays_the_job_closes_the_ticket_and_cannot_be_done_twice()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var hud = HudOf(runner);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        AssertThat(hud.Ticket.HandBack.Visible).IsTrue();

        await FixAndBoot(runner);
        await CloseCase(runner);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();

        var view = CameraOf(runner).View!;
        var (distance, elevation, yaw) = (view.Distance, view.Elevation, view.Yaw);
        await Press(runner);
        // the view stays where it was: handing back does not zoom out
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.IsEasing).IsFalse();
        AssertThat(view.Distance).IsEqual(distance);
        AssertThat(view.Elevation).IsEqual(elevation);
        AssertThat(view.Yaw).IsEqual(yaw);
        var paid = data.StartMoney - data.Card.Price + data.Pay;
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Closed));
        AssertThat(hud.Ticket.HandBack.Visible).IsFalse();
        AssertThat(hud.Ticket.Accept.Visible).IsFalse();
        AssertThat(hud.Message.Visible).IsFalse();
        AssertThat(hud.Ticket.Marks.All(mark => mark.Mark == CriterionMark.Met)).OverrideFailureMessage("a closed ticket does not show every criterion ticked").IsTrue();

        // a second go: the button is gone, a click where it was does nothing, and Core refuses too
        await Click(runner, hud.Ticket.HandBack);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
        var facts = HandBackFacts.From(bench.Shop.Machine, bench.CaseClosureNow());
        AssertThat(bench.Shop.Job.TryHandBack(facts, bench.Shop.Wallet)).IsEqual(HandBackResult.NoOpenJob);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
    }

    [TestCase]
    public async Task A_working_card_fitted_but_never_powered_on_since_is_refused_as_not_working_and_the_marks_say_what_is_missing()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await SwapCard(runner);
        await CloseCase(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        await Press(runner);
        AssertReplyOfKind(runner, HandBackProblem.NotWorking);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(bench.Shop.Data.StartMoney - bench.Shop.Data.Card.Price));
        AssertMarks(
            runner,
            (CriterionCheck.ShowsPicture, CriterionMark.NotMet),
            (CriterionCheck.BootsWithoutFault, CriterionMark.NotMet),
            (CriterionCheck.CardSecure, CriterionMark.Met),
            (CriterionCheck.CoverOn, CriterionMark.Met),
            (CriterionCheck.CoverScrewsIn, CriterionMark.Met));
    }

    [TestCase]
    public async Task During_the_first_start_up_delay_the_button_is_refused_and_after_the_checks_it_pays()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        var money = bench.Shop.Data.StartMoney - bench.Shop.Data.Card.Price;
        await SwapCard(runner);
        await CloseCase(runner);
        bench.Power.SetProcess(false);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsStartingUp).IsTrue();
        await Press(runner);
        AssertReplyOfKind(runner, HandBackProblem.NotWorking);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(money));
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);

        FinishStartUp(runner);
        await Press(runner);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(money + bench.Shop.Data.Pay));
    }

    [TestCase]
    public async Task A_machine_that_booted_earlier_is_handed_back_during_a_later_delay()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await FixAndBoot(runner);
        await CloseCase(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
        await ClickPowerSwitch(runner);
        bench.Power.SetProcess(false);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsStartingUp).IsTrue();
        await Press(runner);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(bench.Shop.Data.StartMoney - bench.Shop.Data.Card.Price + bench.Shop.Data.Pay));
    }

    [TestCase]
    public async Task A_booted_machine_with_the_cover_off_is_refused_with_a_reply_for_something_left_undone_then_paid_once_the_case_is_closed()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        var money = bench.Shop.Data.StartMoney - bench.Shop.Data.Card.Price;
        await FixAndBoot(runner);
        await Press(runner);
        AssertReplyOfKind(runner, HandBackProblem.LeftUndone);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(money));
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertMarks(
            runner,
            (CriterionCheck.ShowsPicture, CriterionMark.Met),
            (CriterionCheck.BootsWithoutFault, CriterionMark.Met),
            (CriterionCheck.CardSecure, CriterionMark.Met),
            (CriterionCheck.CoverOn, CriterionMark.NotMet),
            (CriterionCheck.CoverScrewsIn, CriterionMark.NotMet));

        await CloseCase(runner);
        await Press(runner);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(money + bench.Shop.Data.Pay));
    }

    [TestCase]
    public async Task No_criterion_is_marked_on_a_new_ticket_and_none_after_the_fix_the_boot_and_closing_the_case_until_Hand_back_is_pressed()
    {
        using var runner = SceneRunners.Load(MainScene);
        var ticket = HudOf(runner).Ticket;
        AssertThat(ticket.Marks.Count).IsEqual(BenchOf(runner).Shop.Data.Criteria.Count);
        AssertThat(ticket.Marks.All(mark => mark.Mark == CriterionMark.NotChecked)).IsTrue();
        await FixAndBoot(runner);
        await CloseCase(runner);
        AssertThat(ticket.Marks.All(mark => mark.Mark == CriterionMark.NotChecked)).OverrideFailureMessage("a mark changed without a press").IsTrue();
    }

    [TestCase]
    public async Task After_a_refused_press_each_line_shows_a_tick_or_a_cross_and_the_marks_stay_as_they_are_when_the_machine_then_changes()
    {
        using var runner = SceneRunners.Load(MainScene);
        var ticket = HudOf(runner).Ticket;
        await FixAndBoot(runner);
        await Press(runner);
        var after = ticket.Marks.Select(mark => mark.Mark).ToList();
        AssertMarks(
            runner,
            (CriterionCheck.ShowsPicture, CriterionMark.Met),
            (CriterionCheck.BootsWithoutFault, CriterionMark.Met),
            (CriterionCheck.CardSecure, CriterionMark.Met),
            (CriterionCheck.CoverOn, CriterionMark.NotMet),
            (CriterionCheck.CoverScrewsIn, CriterionMark.NotMet));
        await CloseCase(runner);
        await ClickPowerSwitch(runner);
        AssertThat(ticket.Marks.Select(mark => mark.Mark).ToList()).IsEqual(after);
    }

    [TestCase]
    public async Task A_press_judges_the_whole_list_afresh_so_a_tick_is_lost_when_a_screw_is_out_again()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        await SwapCard(runner);
        await CloseCase(runner);
        await Press(runner);
        AssertReplyOfKind(runner, HandBackProblem.NotWorking);
        AssertMarks(
            runner,
            (CriterionCheck.ShowsPicture, CriterionMark.NotMet),
            (CriterionCheck.BootsWithoutFault, CriterionMark.NotMet),
            (CriterionCheck.CardSecure, CriterionMark.Met),
            (CriterionCheck.CoverOn, CriterionMark.Met),
            (CriterionCheck.CoverScrewsIn, CriterionMark.Met));

        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        var screw = Nodes.ScrewViewOf(Screws(runner)[0]);
        screw.State.Hold(ScrewState.MaxHoldSeconds);
        screw.Apply();
        await Press(runner);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertReplyOfKind(runner, HandBackProblem.LeftUndone);
        AssertMarks(
            runner,
            (CriterionCheck.ShowsPicture, CriterionMark.Met),
            (CriterionCheck.BootsWithoutFault, CriterionMark.Met),
            (CriterionCheck.CardSecure, CriterionMark.Met),
            (CriterionCheck.CoverOn, CriterionMark.Met),
            (CriterionCheck.CoverScrewsIn, CriterionMark.NotMet));
    }

    [TestCase]
    public async Task A_working_card_seated_but_not_screwed_in_crosses_card_secure_until_the_screw_is_done_up_and_Hand_back_is_pressed_again()
    {
        using var runner = SceneRunners.Load(MainScene);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        await FitBoughtCard(runner);
        AssertThat(BenchOf(runner).Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        await Press(runner);
        AssertReplyOfKind(runner, HandBackProblem.NotWorking);
        AssertMarks(runner, (CriterionCheck.CardSecure, CriterionMark.NotMet), (CriterionCheck.CoverOn, CriterionMark.NotMet));

        await DoUpBracketScrew(runner);
        AssertMarks(runner, (CriterionCheck.CardSecure, CriterionMark.NotMet));
        await Press(runner);
        AssertMarks(runner, (CriterionCheck.CardSecure, CriterionMark.Met), (CriterionCheck.CoverOn, CriterionMark.NotMet));
    }

    [TestCase]
    public async Task A_refused_press_does_not_raise_the_job_s_change_so_the_picker_is_not_prepared_again()
    {
        using var runner = SceneRunners.Load(MainScene);
        var job = BenchOf(runner).Shop.Job;
        var changes = 0;
        var checks = 0;
        job.Changed += () => changes++;
        job.HandBackChecked += () => checks++;
        await Press(runner);
        AssertThat(checks).IsEqual(1);
        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public async Task What_the_bench_tells_Core_about_the_case_follows_the_cover_and_its_screws()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var screws = bench.CaseClosureNow().ScrewCount;
        AssertThat(screws).IsEqual(BenchPoints.ScrewsOnCase);
        AssertThat(bench.CaseClosureNow()).IsEqual(new CaseClosure(true, screws, screws));
        await TakeScrewsOut(runner);
        AssertThat(bench.CaseClosureNow()).IsEqual(new CaseClosure(true, 0, screws));
        await TakeCoverOff(runner);
        AssertThat(bench.CaseClosureNow()).IsEqual(new CaseClosure(false, 0, screws));
        await CloseCase(runner);
        AssertThat(bench.CaseClosureNow()).IsEqual(new CaseClosure(true, screws, screws));
        var screw = Nodes.ScrewViewOf(Screws(runner)[0]);
        screw.State.Hold(ScrewState.MaxHoldSeconds);
        screw.Apply();
        AssertThat(bench.CaseClosureNow()).IsEqual(new CaseClosure(true, screws - 1, screws));
    }
}
