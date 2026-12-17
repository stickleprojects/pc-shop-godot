using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

/// <summary>R7, R11 e (AC8, AC15a, AC19): the stock panel offers the one working card at its price; taking it costs exactly that and rests the card on the bench, and with too little money it is refused with its reason.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StockTest
{
    [TestCase]
    public void The_panel_offers_the_one_card_with_its_price_from_the_data()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var stock = HudOf(runner).Stock;
        AssertThat(stock.Item.Text).IsEqual(ShopText.StockLine(data.Card.Name, data.Card.Price));
        AssertThat(Nodes.FindAll<Button>(stock, "*").Count).IsEqual(1);
        AssertThat(HudOf(runner).Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
    }

    [TestCase]
    public async Task Taking_the_card_lowers_the_money_by_exactly_its_price_and_rests_a_working_card_on_the_bench()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        AssertThat(bench.RestCard.Visible).IsFalse();
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        AssertThat(bench.Shop.RestPlace.Card?.IsWorking).IsEqual(true);
        AssertThat(bench.RestCard.IsVisibleInTree()).IsTrue();
        AssertThat(hud.Message.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_second_take_with_too_little_money_left_is_refused_with_that_reason_and_takes_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        // the bought card leaves the rest place (the place is checked before the money), so only the money can refuse the second take
        BenchOf(runner).Shop.RestPlace.TryTake();
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.NotEnoughMoney.Reason());
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
    }

    // Playtest 15 Dec 2026 (Kieron): "clicking vga card take is telling me to put down the other card, when its clearly on the desk".
    [TestCase]
    public async Task Taking_the_card_works_while_the_dead_card_lies_in_the_parts_box()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BenchPoints.EmptyBench);
        // pulling the card out into the parts box opened the close view on it: put it down, as the player does
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("pulling the card into the box did not open the close view").IsTrue();
        await PutDownHeldPart(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Message.Visible).OverrideFailureMessage($"the take was refused: {hud.Message.Text.Text}").IsFalse();
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        AssertThat(bench.Shop.RestPlace.Card?.IsWorking).IsEqual(true);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(Nodes.Find<Node3D>(bench.RestCard, CardView.ScorchName).Visible).IsFalse();
        AssertThat(Nodes.Find<Node3D>(bench.BoxView.Cards[0], CardView.ScorchName).Visible).IsTrue();
    }

    [TestCase]
    public async Task A_second_take_while_the_bought_card_still_rests_is_refused_as_no_room_and_takes_no_money()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.BenchFull.Reason());
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
    }

    [TestCase]
    public async Task With_less_money_than_the_price_taking_is_refused_with_its_reason_and_nothing_changes()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var data = ShopLoader.Load();
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        AssertThat(data.StartMoney).OverrideFailureMessage("the fixture must leave less money than the card costs").IsLess(data.Card.Price);
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(hud.Message.Visible).IsTrue();
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.NotEnoughMoney.Reason());
    }

    [TestCase]
    public async Task The_message_goes_after_its_time()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        await Wait.Until(runner, () => hud.Message.Visible, TestTimings.Slack, "the refusal to show");
        await Wait.Until(runner, () => !hud.Message.Visible, TestTimings.Beyond(MessageState.ShowSeconds), "the message to go");
        AssertThat(hud.Message.Text.Text).IsEqual(string.Empty);
    }
}
