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

/// <summary>R6 (AC7): with the cover and the power off, the screwdriver undoes the card's bracket screw into the tray, a drag up lifts the card out of its slot, and dropping it on the bin removes it; before the screw is out the card stays.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CardRemovalTest
{
    [TestCase]
    public async Task The_screwdriver_undoes_the_bracket_screw_into_the_tray_and_the_cases_screws_do_not_count_it()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var caseScrews = HudOf(runner).Tray.Tray.Count;
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        await UndoBracketScrew(runner);
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(caseScrews + Machine.BracketScrews);
        AssertThat(HudOf(runner).Tray.Tray.Capacity).IsEqual(caseScrews + Machine.BracketScrews);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        AssertThat(bench.Shop.Machine.Slot.Card).IsNotNull();
        runner.Dispose();
    }

    [TestCase]
    public async Task Dragging_the_card_up_before_the_screw_is_out_leaves_it_in_its_slot()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task Dragging_the_card_up_lifts_it_out_of_the_slot_and_it_follows_the_pointer()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await LiftCard(runner, from);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Empty);
        AssertThat(bench.SlotCard.Visible).IsFalse();
        AssertThat(bench.CarriedCard.Visible).IsTrue();
        var slot = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName("slot.isa.1"));
        var first = bench.CarriedCard.GlobalPosition;
        // moved to the bench's empty corner it follows on the slot's plane (level with the slot)
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.CarriedCard.GlobalPosition.DistanceTo(first)).IsGreater(Tolerances.Moved);
        AssertThat(Mathf.Abs(bench.CarriedCard.GlobalPosition.Y - slot.GlobalPosition.Y)).IsLess(Tolerances.Computed);
        await Release(runner);
        runner.Dispose();
    }

    [TestCase]
    public async Task Dropping_the_lifted_dead_card_on_the_bin_removes_it_from_the_bench()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Empty);
        AssertThat(bench.Shop.Hand.At(0)).IsNull();
        AssertThat(bench.SlotCard.Visible).IsFalse();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task Dropping_the_lifted_card_elsewhere_puts_it_on_the_bench_and_the_dead_card_shows_its_scorch()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BenchPoints.EmptyBench);
        AssertThat(bench.Shop.Hand.At(0)?.IsWorking).IsEqual(false);
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(Nodes.Find<Node3D>(bench.RestCard, CardView.ScorchName).Visible).IsTrue();
        runner.Dispose();
    }

    [TestCase]
    public async Task A_card_let_go_nearest_each_loose_card_place_rests_on_that_place()
    {
        foreach (var spot in Enumerable.Range(0, Hand.Spots))
        {
            var runner = ISceneRunner.Load(MainScene);
            var bench = BenchOf(runner);
            await TakeCoverOff(runner);
            await UndoBracketScrew(runner);
            await DragSlotCardToBench(runner, spot);
            AssertThat(bench.Shop.Hand.At(spot)?.IsWorking).OverrideFailureMessage($"nothing rests on place {spot}").IsEqual(false);
            AssertThat(bench.RestCards[spot].Visible).IsTrue();
            AssertThat(bench.RestCards.Count(card => card.Visible)).IsEqual(1);
            runner.Dispose();
        }
    }
}
