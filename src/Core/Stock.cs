using System;

namespace PcShop.Core;

/// <summary>The stock panel's one item, a working video card (R7): taking it costs its price and puts the card on the rest spot.</summary>
public sealed class Stock
{
    private readonly Wallet _wallet;
    private readonly Hand _hand;

    /// <summary>A stock of one working VGA card named <paramref name="name"/>, priced <paramref name="price"/> pounds, paid from <paramref name="wallet"/> and put down on <paramref name="hand"/>.</summary>
    public Stock(string name, int price, Wallet wallet, Hand hand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _hand = hand ?? throw new ArgumentNullException(nameof(hand));
        Name = name;
        Price = price;
    }

    /// <summary>What the stock panel calls the card.</summary>
    public string Name { get; }

    /// <summary>The price in pounds, from the data.</summary>
    public int Price { get; }

    /// <summary>
    /// Buys the card. Refuses, with the money and the rest spot unchanged, when the rest spot already holds
    /// a card or the money is short. The rest spot is checked first so that money is never taken for a card with nowhere to go.
    /// </summary>
    public Refusal? TryTake()
    {
        if (_hand.Held is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        var refusal = _wallet.TryDeduct(Price);
        if (refusal is not null)
        {
            return refusal;
        }

        return _hand.TryPlace(Card.WorkingVga);
    }
}
