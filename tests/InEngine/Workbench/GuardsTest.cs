using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Presentation;
using PcShop.Tests.Support;
using PcShop.Domain.Chassis;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>R11 (AC13, AC14, AC15): each guard refuses what cannot be done, says why on the message line, and changes nothing.</summary>
[TestSuite]
[RequireGodotRuntime]
public class GuardsTest
{
    private static string Said(ISceneRunner runner) => HudOf(runner).Message.Text.Text;

    [TestCase]
    public async Task Pulling_the_card_with_the_power_on_is_refused_and_the_card_stays_in_its_slot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.BracketScrewOut(runner);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Seated);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(Said(runner)).IsEqual(Refusal.PowerMustBeOff.Reason());
    }

    [TestCase]
    public async Task With_the_screw_still_in_a_lift_is_refused_and_says_so()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.BracketScrewIn.Reason());
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
    }

    [TestCase]
    public async Task With_the_cover_on_the_screwdriver_on_the_cards_bracket_and_a_drag_on_it_do_nothing_and_say_the_cover_must_be_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ToggleScrewdriver(runner);
        var at = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card's bracket cannot be seen with the cover on");
        await PressAt(runner, at);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(Said(runner)).IsEqual(Refusal.CoverMustBeOff.Reason());
        await Release(runner);
        AssertThat(bench.BracketScrew.State.Progress).IsEqual(0.0);
        AssertThat(hud.Tray.Tray.Count).IsEqual(0);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        // the message goes after its time; then a drag on the bracket gives it again
        await Wait.Until(runner, () => !hud.Message.Visible, TestTimings.Beyond(MessageState.ShowSeconds), "the message to go");
        await ToggleScrewdriver(runner);
        await DragCard(runner, at, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.CoverMustBeOff.Reason());
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat(bench.SlotCard.Visible).IsTrue();
    }

    // Playtest 15 Dec 2026 (Kieron): the drag was ignored with the screwdriver selected, and nothing said why.
    [TestCase]
    public async Task A_drag_on_the_card_with_a_tool_in_hand_moves_nothing_and_says_to_pick_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.BracketScrewOut(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await ToggleScrewdriver(runner);
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.ToolInHand.Reason());
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Seated);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    // money and ticket are as they were, the customer says it still does not work, and the ticket crosses the picture and the boot.
    private static void AssertRefusedAsNotBooting(ISceneRunner runner, int moneyBefore)
    {
        var bench = BenchOf(runner);
        AssertThat(bench.Shop.Data.NotDoneReplies[HandBackProblem.NotWorking]).Contains(Said(runner));
        AssertThat(MarkOf(runner, CriterionCheck.ShowsPicture)).OverrideFailureMessage("the picture is not crossed").IsEqual(CriterionMark.NotMet);
        AssertThat(MarkOf(runner, CriterionCheck.BootsWithoutFault)).OverrideFailureMessage("the boot is not crossed").IsEqual(CriterionMark.NotMet);
        AssertThat(HudOf(runner).Money.Text.Text).IsEqual(Wallet.Pounds(moneyBefore));
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(HudOf(runner).Ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Accepted));
        AssertThat(HudOf(runner).Ticket.HandBack.Visible).IsTrue();
    }

    [TestCase]
    public async Task Handing_back_with_the_dead_card_still_fitted_is_refused_and_says_the_machine_does_not_boot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        var money = bench.Shop.Data.StartMoney;
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertRefusedAsNotBooting(runner, money);
        // and after a power-on that did not boot
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertRefusedAsNotBooting(runner, money);
    }
}
