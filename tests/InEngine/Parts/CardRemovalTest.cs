using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>R6 (AC7): with the cover and the power off, the screwdriver undoes the card's bracket screw into the tray, a drag up lifts the card out of its slot, and dropping it on the bin removes it; before the screw is out the card stays.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CardRemovalTest
{
    // undoing the one card's screw puts one screw in the tray
    private const int OneBracketScrew = 1;

    [TestCase]
    public async Task The_screwdriver_turns_the_chassis_own_bracket_screw_out_into_the_tray_and_back_in()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var caseScrews = HudOf(runner).Tray.Tray.Count;
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        await UndoBracketScrew(runner);
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(caseScrews + OneBracketScrew);
        AssertThat(HudOf(runner).Tray.Tray.Capacity).IsEqual(caseScrews + bench.BracketScrewCount + bench.FixingScrewCount);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Seated);
        AssertThat(bench.Shop.Machine.SlotCard()).IsNotNull();
        var chassis = bench.Shop.Machine.Chassis;
        var connector = bench.Shop.Data.Parts.CardConnector!;
        AssertThat(bench.BracketScrew.State).IsSame(chassis.BracketScrew(connector));
        AssertThat(chassis.Secure(connector)).IsEqual(Refusal.NotScrewedIn);
        await DoUpBracketScrew(runner);
        AssertThat(chassis.Secure(connector)).IsNull();
    }

    [TestCase]
    public async Task Dragging_the_card_up_before_the_screw_is_out_leaves_it_in_its_slot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BinPoint(runner));
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    [TestCase]
    public async Task Dragging_the_card_up_lifts_it_out_of_the_slot_and_it_follows_the_pointer()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.BracketScrewOut(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await LiftCard(runner, from);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Empty);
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
    }

    [TestCase]
    public async Task Dropping_the_lifted_dead_card_on_the_bin_removes_it_from_the_bench()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.DeadCardBinned(runner);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Empty);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.SlotCard.Visible).IsFalse();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    [TestCase]
    public async Task Dropping_the_lifted_card_elsewhere_puts_it_in_the_box_and_the_dead_card_shows_its_scorch()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.BracketScrewOut(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BenchPoints.EmptyBench);
        // pulling the card out into the parts box opened the close view on it: put it down, as the player does
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("pulling the card into the box did not open the close view").IsTrue();
        await PutDownHeldPart(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat((bench.Shop.Box.At(0) as Card)?.IsWorking).IsEqual(false);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(Nodes.Find<Node3D>(bench.BoxView.Cards[0], CardView.ScorchName).Visible).IsTrue();
    }
}
