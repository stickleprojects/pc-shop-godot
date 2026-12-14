using System;
using Xunit;

namespace PcShop.Core.Tests;

public class StockTests
{
    private const string Name = "VGA card";
    private const int Price = 45;
    private const int Start = 50;

    [Fact]
    public void Taking_the_card_pays_its_price_and_puts_a_working_card_on_the_rest_spot()
    {
        var wallet = new Wallet(Start);
        var hand = new Hand();
        var stock = new Stock(Name, Price, wallet, hand);
        Assert.Null(stock.TryTake());
        Assert.Equal(Start - Price, wallet.Money);
        Assert.True(hand.At(0)!.IsWorking);
        Assert.Equal(CardKind.Vga, hand.At(0)!.Kind);
    }

    [Fact]
    public void Too_little_money_is_refused_and_nothing_changes()
    {
        var wallet = new Wallet(Price - 1);
        var hand = new Hand();
        var stock = new Stock(Name, Price, wallet, hand);
        Assert.Equal(Refusal.NotEnoughMoney, stock.TryTake());
        Assert.Equal(Price - 1, wallet.Money);
        Assert.Null(hand.At(0));
    }

    [Fact]
    public void A_card_already_lying_on_the_bench_does_not_stop_the_card_being_taken()
    {
        var wallet = new Wallet(Start);
        var hand = new Hand();
        hand.TryPlace(Card.DeadVga);
        var stock = new Stock(Name, Price, wallet, hand);
        Assert.Null(stock.TryTake());
        Assert.Equal(Start - Price, wallet.Money);
        Assert.Same(Card.DeadVga, hand.At(0));
        Assert.True(hand.At(1)!.IsWorking);
    }

    [Fact]
    public void A_full_bench_refuses_before_any_money_is_taken()
    {
        var wallet = new Wallet(Start);
        var hand = new Hand();
        hand.TryPlace(Card.DeadVga);
        hand.TryPlace(Card.WorkingVga);
        var stock = new Stock(Name, Price, wallet, hand);
        Assert.Equal(Refusal.BenchFull, stock.TryTake());
        Assert.Equal(Start, wallet.Money);
        Assert.Equal(Hand.Spots, hand.Count);
    }

    [Fact]
    public void The_name_and_price_are_what_the_panel_shows()
    {
        var stock = new Stock(Name, Price, new Wallet(0), new Hand());
        Assert.Equal(Name, stock.Name);
        Assert.Equal(Price, stock.Price);
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentException>(() => new Stock(" ", Price, new Wallet(0), new Hand()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Stock(Name, -1, new Wallet(0), new Hand()));
        Assert.Throws<ArgumentNullException>(() => new Stock(Name, Price, null!, new Hand()));
        Assert.Throws<ArgumentNullException>(() => new Stock(Name, Price, new Wallet(0), null!));
    }
}
