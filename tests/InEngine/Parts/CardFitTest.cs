using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>R8 (AC9): with the cover and the power off, the bought card is dragged into the empty slot (seated, not yet fitted), the screwdriver does up its bracket screw (fitted, the tray one fewer), and only a fitted card boots the machine.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CardFitTest
{
    // doing up the one card's screw takes one screw from the tray
    private const int OneBracketScrew = 1;

    private static async Task EmptyTheSlot(ISceneRunner runner)
    {
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
    }

    [TestCase]
    public async Task Dragging_the_bought_card_into_the_empty_slot_seats_it_without_counting_it_as_fitted_though_it_boots()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        await EmptyTheSlot(runner);
        await FitBoughtCard(runner);
        var machine = bench.Shop.Machine;
        AssertThat(machine.SlotState()).IsEqual(SlotState.Seated);
        AssertThat((machine.SlotCard() as Card)?.IsWorking).IsEqual(true);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(bench.Shop.Machine.Chassis.Motherboard!.Post().Boots).OverrideFailureMessage("a working card that is seated but not screwed in boots").IsTrue();
    }

    // AC10: the case's drive bays take drives, not cards: a card dropped on the empty 5.25-inch bay (the 3.5-inch one holds the floppy drive now) is not fitted, and goes where a card dropped anywhere else but the slot goes.
    [TestCase]
    public async Task A_card_dropped_on_the_empty_5_25_inch_bay_is_not_fitted_and_stays_where_a_missed_drop_leaves_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await EmptyTheSlot(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, bench.RestCard) ?? throw new System.InvalidOperationException("the resting card cannot be seen");
        var bay = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName("slot.bay_525_lower"));
        await DragCard(runner, from, CameraOf(runner).UnprojectPosition(bay.GlobalPosition));
        AssertThat(bench.Shop.Machine.SlotState()).OverrideFailureMessage("a card dropped on a drive bay was fitted").IsEqual(SlotState.Empty);
        AssertThat(bench.SlotCard.Visible).IsFalse();
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the refused card is not still in the hand").IsNotNull();
        // a click away from every slot lets it go, and it lies where a missed drop leaves it
        await ClickAt(runner, from);
        AssertThat(bench.Cards.Carry.Carried).IsNull();
        AssertThat(bench.Shop.RestPlace.Card).OverrideFailureMessage("the card did not stay where a missed drop leaves it").IsNotNull();
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_bought_card_is_clean_and_the_dead_card_is_burnt()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        AssertThat(Nodes.Find<Node3D>(bench.SlotCard, CardView.ScorchName).Visible).OverrideFailureMessage("the dead card in the slot shows no scorch").IsTrue();
        await EmptyTheSlot(runner);
        await FitBoughtCard(runner);
        AssertThat(Nodes.Find<Node3D>(bench.SlotCard, CardView.ScorchName).Visible).OverrideFailureMessage("the bought card shows a scorch").IsFalse();
    }

    [TestCase]
    public async Task The_screwdriver_on_the_seated_cards_screw_hole_fits_it_and_the_tray_gives_one_screw_up()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var tray = HudOf(runner).Tray.Tray;
        await EmptyTheSlot(runner);
        await FitBoughtCard(runner);
        var inTray = tray.Count;
        await DoUpBracketScrew(runner);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat(tray.Count).IsEqual(inTray - OneBracketScrew);
        AssertThat(bench.Shop.Machine.Chassis.Motherboard!.Post().Boots).IsTrue();
    }
}
