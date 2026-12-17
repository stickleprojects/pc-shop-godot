using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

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
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(Said(runner)).IsEqual(Refusal.PowerMustBeOff.Reason());
    }

    [TestCase]
    public async Task Fitting_the_card_with_the_power_on_is_refused_the_card_is_not_seated_and_it_goes_back_to_the_bench()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        await ClickPowerSwitch(runner);
        await FitBoughtCard(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Empty);
        AssertThat(bench.Shop.RestPlace.Card?.IsWorking).IsEqual(true);
        AssertThat(bench.RestCard.Visible).IsTrue();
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
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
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
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        // the message goes after its time; then a drag on the bracket gives it again
        await Wait.Until(runner, () => !hud.Message.Visible, TestTimings.Beyond(MessageState.ShowSeconds), "the message to go");
        await ToggleScrewdriver(runner);
        await DragCard(runner, at, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.CoverMustBeOff.Reason());
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        AssertThat(bench.SlotCard.Visible).IsTrue();
    }

    // Playtest 15 Dec 2026 (Kieron): the drag was ignored with the screwdriver selected, and nothing said why.
    [TestCase]
    public async Task A_drag_on_the_card_with_a_tool_in_hand_moves_nothing_and_says_to_pick_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await ToggleScrewdriver(runner);
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.ToolInHand.Reason());
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_drag_on_a_card_resting_on_the_bench_with_a_tool_in_hand_says_to_pick_the_hand_too()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, bench.RestCard) ?? throw new System.InvalidOperationException("the resting card cannot be seen");
        await ToggleScrewdriver(runner);
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.ToolInHand.Reason());
        AssertThat(bench.Shop.RestPlace.Card?.IsWorking).IsEqual(true);
    }

    [TestCase]
    public async Task A_drag_on_a_card_lying_in_the_parts_box_with_a_tool_in_hand_says_to_pick_the_hand_too()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await DragSlotCardToBoxAndPutDown(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        await ToggleScrewdriver(runner);
        await DragBoxCardTo(runner, 0, BinPoint(runner));
        AssertThat(Said(runner)).IsEqual(Refusal.ToolInHand.Reason());
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(1);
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

    [TestCase]
    public async Task Handing_back_with_the_power_off_and_the_working_card_unscrewed_is_refused_the_same_way()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        await FitBoughtCard(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
        await Click(runner, HudOf(runner).Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertRefusedAsNotBooting(runner, data.StartMoney - data.Card.Price);
    }
}
