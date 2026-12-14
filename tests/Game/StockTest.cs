using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R7, R11 e (AC8, AC15a, AC19): the stock panel offers the one working card at its price; taking it costs exactly that and rests the card on the bench, and with too little money it is refused with its reason.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StockTest
{
    [TestCase]
    public void The_panel_offers_the_one_card_with_its_price_from_the_data()
    {
        var runner = ISceneRunner.Load(MainScene);
        var data = ShopLoader.Load();
        var stock = HudOf(runner).Stock;
        AssertThat(stock.Item.Text).IsEqual(ShopText.StockLine(data.Card.Name, data.Card.Price));
        AssertThat(Nodes.FindAll<Button>(stock, "*").Count).IsEqual(1);
        AssertThat(HudOf(runner).Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        runner.Dispose();
    }

    [TestCase]
    public async Task Taking_the_card_lowers_the_money_by_exactly_its_price_and_rests_a_working_card_on_the_bench()
    {
        var runner = ISceneRunner.Load(MainScene);
        var data = ShopLoader.Load();
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        AssertThat(bench.RestCard.Visible).IsFalse();
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        AssertThat(bench.Shop.Hand.Held?.IsWorking).IsEqual(true);
        AssertThat(bench.RestCard.IsVisibleInTree()).IsTrue();
        AssertThat(hud.Message.Visible).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task A_second_take_is_refused_while_the_first_card_still_rests_there()
    {
        var runner = ISceneRunner.Load(MainScene);
        var data = ShopLoader.Load();
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.PutOtherCardDown.Reason());
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        runner.Dispose();
    }

    [TestCase]
    public async Task With_less_money_than_the_price_taking_is_refused_with_its_reason_and_nothing_changes()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        var runner = ISceneRunner.Load(MainScene);
        var data = ShopLoader.Load();
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        AssertThat(data.StartMoney).OverrideFailureMessage("the fixture must leave less money than the card costs").IsLess(data.Card.Price);
        await Click(runner, hud.Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        AssertThat(bench.Shop.Hand.Held).IsNull();
        AssertThat(bench.RestCard.Visible).IsFalse();
        AssertThat(hud.Message.Visible).IsTrue();
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.NotEnoughMoney.Reason());
        runner.Dispose();
    }

    [TestCase]
    public async Task The_message_goes_after_its_time()
    {
        using var poor = ShopDataPath.Use(ShopDataPath.PoorShop);
        var runner = ISceneRunner.Load(MainScene);
        var hud = HudOf(runner);
        await Click(runner, hud.Stock.Take);
        await Wait.Until(runner, () => hud.Message.Visible, TestTimings.Slack, "the refusal to show");
        await Wait.Until(runner, () => !hud.Message.Visible, TestTimings.Beyond(MessageState.ShowSeconds), "the message to go");
        AssertThat(hud.Message.Text.Text).IsEqual(string.Empty);
        runner.Dispose();
    }
}
