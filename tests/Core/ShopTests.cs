using System;
using System.IO;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class ShopTests
{
    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    internal static string ShippedText() => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Game", "data", "first_job.json"));

    internal static ShopData Shipped() => ShopData.Parse(ShippedText(), TestParts.Catalogue).Value;

    // The fixture whose job lists only the picture and the boot.
    internal static ShopData Alt() => ShopData.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tests", "Core", "Fixtures", "shop", "valid_alt.json")), TestParts.Catalogue).Value;

    [Fact]
    public void A_new_shop_starts_from_the_data()
    {
        var data = Shipped();
        var shop = TestMachines.Open(data);
        Assert.Same(data, shop.Data);
        Assert.Equal(data.StartMoney, shop.Wallet.Money);
        Assert.Equal(data.Pay, shop.Job.Pay);
        Assert.Equal(JobState.Offered, shop.Job.State);
        Assert.Equal(data.Card.Price, shop.Stock.Price);
        Assert.Equal(data.Card.Name, shop.Stock.Name);
        Assert.Null(shop.RestPlace.Card);
        Assert.Equal(0, shop.Box.Count);
    }

    [Fact]
    public void The_machine_comes_in_with_the_dead_card_fitted_and_the_power_off()
    {
        var machine = TestMachines.Open(Shipped()).Machine;
        Assert.Equal(SlotState.Fitted, machine.SlotState());
        Assert.False(Assert.IsType<Card>(machine.SlotCard()).IsWorking);
        Assert.False(machine.IsPoweredOn);
    }

    [Fact]
    public void Taking_the_card_from_the_shops_stock_pays_from_the_shops_wallet_and_fills_its_hand()
    {
        var data = Shipped();
        var shop = TestMachines.Open(data);
        Assert.Null(shop.Stock.TryTake());
        Assert.Equal(data.StartMoney - data.Card.Price, shop.Wallet.Money);
        Assert.True(Assert.IsType<Card>(shop.RestPlace.Card).IsWorking);
    }

    [Fact]
    public void A_shop_needs_its_data()
    {
        Assert.Throws<ArgumentNullException>(() => TestMachines.Open(null!));
    }

    [Theory]
    [InlineData(HandBackProblem.NotWorking)]
    [InlineData(HandBackProblem.LeftUndone)]
    public void The_customer_s_reply_to_a_problem_is_one_of_the_data_s_for_that_kind(HandBackProblem problem)
    {
        const int Replies = 50; // enough that a reply of the other kind would show up
        var shop = TestMachines.Open(Shipped());
        for (var reply = 0; reply < Replies; reply++)
        {
            Assert.Contains(shop.ReplyTo(problem), shop.Data.NotDoneReplies[problem]);
        }
    }
}
