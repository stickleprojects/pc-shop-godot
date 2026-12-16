using System;
using System.IO;
using Xunit;

namespace PcShop.Core.Tests;

public class ShopTests
{
    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
    }

    internal static string ShippedText() => File.ReadAllText(Path.Combine(RepoRoot(), "data", "first_job.json"));

    internal static ShopData Shipped() => ShopData.Parse(ShippedText()).Value;

    // The fixture whose job lists only the picture and the boot.
    internal static ShopData Alt() => ShopData.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tests", "Core", "Fixtures", "shop", "valid_alt.json"))).Value;

    [Fact]
    public void A_new_shop_starts_from_the_data()
    {
        var data = Shipped();
        var shop = Shop.Open(data);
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
        var machine = Shop.Open(Shipped()).Machine;
        Assert.Equal(SlotState.Fitted, machine.Slot.State);
        Assert.False(machine.Slot.Card!.IsWorking);
        Assert.False(machine.IsPoweredOn);
    }

    [Fact]
    public void Taking_the_card_from_the_shops_stock_pays_from_the_shops_wallet_and_fills_its_hand()
    {
        var data = Shipped();
        var shop = Shop.Open(data);
        Assert.Null(shop.Stock.TryTake());
        Assert.Equal(data.StartMoney - data.Card.Price, shop.Wallet.Money);
        Assert.True(shop.RestPlace.Card!.IsWorking);
    }

    [Fact]
    public void A_shop_needs_its_data()
    {
        Assert.Throws<ArgumentNullException>(() => Shop.Open(null!));
    }
}
