using System;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Jobs;

/// <summary>The player's money, in whole pounds (R7, R10).</summary>
public sealed class Wallet
{
    /// <summary>A wallet that starts with <paramref name="money"/> pounds.</summary>
    public Wallet(int money)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(money);
        Money = money;
    }

    /// <summary>Raised after <see cref="Money"/> changes.</summary>
    public event Action<int>? Changed;

    /// <summary>The money in pounds.</summary>
    public int Money { get; private set; }

    /// <summary>What the money readout says.</summary>
    public string Text => Pounds(Money);

    /// <summary>An amount as the game writes money.</summary>
    public static string Pounds(int amount) => $"£{amount}";

    /// <summary>Takes <paramref name="price"/> out; refuses with <see cref="Refusal.NotEnoughMoney"/> (money unchanged) when it is more than is held.</summary>
    public Refusal? TryDeduct(int price)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        if (price > Money)
        {
            return Refusal.NotEnoughMoney;
        }

        Money -= price;
        Changed?.Invoke(Money);
        return null;
    }

    /// <summary>Adds <paramref name="amount"/> pounds (a job's pay).</summary>
    public void Add(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Money += amount;
        Changed?.Invoke(Money);
    }
}
