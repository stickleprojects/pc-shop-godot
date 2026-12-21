using System;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Jobs;

/// <summary>The stock panel's one item, a working video card (R7): taking it costs its price and puts the card on the rest place.</summary>
public sealed class Stock
{
    private readonly Wallet _wallet;
    private readonly RestPlace _restPlace;
    private readonly UnitIds _ids;

    /// <summary>A stock of one working VGA card named <paramref name="name"/>, priced <paramref name="price"/> pounds, paid from <paramref name="wallet"/> and put down on <paramref name="restPlace"/>; the card gets an id from <paramref name="ids"/>.</summary>
    public Stock(string name, int price, Wallet wallet, RestPlace restPlace, UnitIds ids)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _restPlace = restPlace ?? throw new ArgumentNullException(nameof(restPlace));
        _ids = ids ?? throw new ArgumentNullException(nameof(ids));
        Name = name;
        Price = price;
    }

    /// <summary>What the stock panel calls the card.</summary>
    public string Name { get; }

    /// <summary>The price in pounds, from the data.</summary>
    public int Price { get; }

    /// <summary>
    /// Buys the card. Refuses, with the money and the bench unchanged, when the rest place holds a card
    /// or the money is short. The rest place is checked first so that money is never taken for a card with nowhere to go.
    /// </summary>
    public Refusal? TryTake()
    {
        if (_restPlace.Card is not null)
        {
            return Refusal.BenchFull;
        }

        var refusal = _wallet.TryDeduct(Price);
        if (refusal is not null)
        {
            return refusal;
        }

        return _restPlace.TryPlace(Card.Working(_ids.Next()));
    }
}
