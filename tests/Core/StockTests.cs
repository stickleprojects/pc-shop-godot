using System;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;
using PcShop.Domain.Chassis;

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
        var restPlace = new RestPlace();
        var stock = new Stock(Name, Price, wallet, restPlace, new UnitIds());
        Assert.Null(stock.TryTake());
        Assert.Equal(Start - Price, wallet.Money);
        var card = Assert.IsType<Card>(restPlace.Card);
        Assert.True(card.IsWorking);
        Assert.Equal(CardKind.Vga, card.Kind);
    }

    [Fact]
    public void Too_little_money_is_refused_and_nothing_changes()
    {
        var wallet = new Wallet(Price - 1);
        var restPlace = new RestPlace();
        var stock = new Stock(Name, Price, wallet, restPlace, new UnitIds());
        Assert.Equal(Refusal.NotEnoughMoney, stock.TryTake());
        Assert.Equal(Price - 1, wallet.Money);
        Assert.Null(restPlace.Card);
    }

    [Fact]
    public void A_card_in_the_parts_box_does_not_stop_the_card_being_taken()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        shop.Box.Put(Card.DeadVga);
        Assert.Null(shop.Stock.TryTake());
        Assert.Equal(1, shop.Box.Count);
        Assert.True(Assert.IsType<Card>(shop.RestPlace.Card).IsWorking);
    }

    [Fact]
    public void A_card_on_the_rest_place_refuses_before_any_money_is_taken()
    {
        var wallet = new Wallet(Start);
        var restPlace = new RestPlace();
        restPlace.TryPlace(Card.DeadVga);
        var stock = new Stock(Name, Price, wallet, restPlace, new UnitIds());
        Assert.Equal(Refusal.BenchFull, stock.TryTake());
        Assert.Equal(Start, wallet.Money);
        Assert.Same(Card.DeadVga, restPlace.Card);
    }

    [Fact]
    public void The_name_and_price_are_what_the_panel_shows()
    {
        var stock = new Stock(Name, Price, new Wallet(0), new RestPlace(), new UnitIds());
        Assert.Equal(Name, stock.Name);
        Assert.Equal(Price, stock.Price);
    }

    [Fact]
    public void Bad_arguments_are_programming_errors()
    {
        Assert.Throws<ArgumentException>(() => new Stock(" ", Price, new Wallet(0), new RestPlace(), new UnitIds()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Stock(Name, -1, new Wallet(0), new RestPlace(), new UnitIds()));
        Assert.Throws<ArgumentNullException>(() => new Stock(Name, Price, null!, new RestPlace(), new UnitIds()));
        Assert.Throws<ArgumentNullException>(() => new Stock(Name, Price, new Wallet(0), null!, new UnitIds()));
    }
}
