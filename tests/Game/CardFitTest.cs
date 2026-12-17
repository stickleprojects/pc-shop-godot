using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

/// <summary>R8 (AC9): with the cover and the power off, the bought card is dragged into the empty slot (seated, not yet fitted), the screwdriver does up its bracket screw (fitted, the tray one fewer), and only a fitted card boots the machine.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CardFitTest
{
    private static async Task EmptyTheSlot(ISceneRunner runner)
    {
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
    }

    [TestCase]
    public async Task Dragging_the_bought_card_into_the_empty_slot_seats_it_without_counting_it_as_fitted_though_it_boots()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await EmptyTheSlot(runner);
        await FitBoughtCard(runner);
        var slot = bench.Shop.Machine.Slot;
        AssertThat(slot.State).IsEqual(SlotState.Seated);
        AssertThat(slot.Card?.IsWorking).IsEqual(true);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(bench.Shop.Machine.Post().Boots).OverrideFailureMessage("a working card that is seated but not screwed in boots").IsTrue();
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
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        AssertThat(tray.Count).IsEqual(inTray - Machine.BracketScrews);
        AssertThat(bench.Shop.Machine.Post().Boots).IsTrue();
    }

    [TestCase]
    public async Task A_seated_but_unscrewed_card_boots_with_a_picture_and_screwing_it_in_keeps_the_result()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await EmptyTheSlot(runner);
        await FitBoughtCard(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
        AssertThat(bench.Shop.Machine.HasPicture).IsTrue();
        await ClickPowerSwitch(runner);
        await DoUpBracketScrew(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).OverrideFailureMessage("doing up the bracket screw keeps the last result").IsTrue();
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
    }
}
