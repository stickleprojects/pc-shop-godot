using System;
using PcShop.Core.Jobs;
using Xunit;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Tests;

public class WalletTests
{
    private const int Start = 50;
    private const int Price = 45;
    private const int Pay = 120;

    [Fact]
    public void Deducting_the_price_lowers_the_money_by_exactly_that()
    {
        var wallet = new Wallet(Start);
        Assert.Null(wallet.TryDeduct(Price));
        Assert.Equal(Start - Price, wallet.Money);
    }

    [Fact]
    public void A_price_above_the_money_is_refused_and_the_money_stays()
    {
        var wallet = new Wallet(Price - 1);
        Assert.Equal(Refusal.NotEnoughMoney, wallet.TryDeduct(Price));
        Assert.Equal(Price - 1, wallet.Money);
    }

    [Fact]
    public void A_price_equal_to_the_money_is_allowed()
    {
        var wallet = new Wallet(Price);
        Assert.Null(wallet.TryDeduct(Price));
        Assert.Equal(0, wallet.Money);
    }

    [Fact]
    public void Buying_then_being_paid_is_the_whole_arithmetic_of_the_job()
    {
        var wallet = new Wallet(Start);
        wallet.TryDeduct(Price);
        wallet.Add(Pay);
        Assert.Equal(Start - Price + Pay, wallet.Money);
    }

    [Fact]
    public void The_readout_says_pounds_and_changes_are_announced()
    {
        var wallet = new Wallet(Start);
        var seen = -1;
        wallet.Changed += money => seen = money;
        wallet.Add(Pay);
        Assert.Equal(Start + Pay, seen);
        Assert.Equal($"£{Start + Pay}", wallet.Text);
        wallet.TryDeduct(Start + Pay + 1);
        Assert.Equal(Start + Pay, seen);
    }

    [Fact]
    public void Negative_amounts_are_programming_errors()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(Start).TryDeduct(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(Start).Add(-1));
    }
}
