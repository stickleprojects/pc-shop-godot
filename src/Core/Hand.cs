using System;

namespace PcShop.Core;

/// <summary>The one loose-card rest spot on the bench (a card in hand rests there): at most one card at a time.</summary>
public sealed class Hand
{
    /// <summary>Raised after the card on the rest spot changes.</summary>
    public event Action? Changed;

    /// <summary>The card resting on the bench, or null.</summary>
    public Card? Held { get; private set; }

    /// <summary>Puts a card down on the rest spot; refuses with <see cref="Refusal.PutOtherCardDown"/> when one is already there.</summary>
    public Refusal? TryPlace(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (Held is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        Held = card;
        Changed?.Invoke();
        return null;
    }

    /// <summary>Picks the resting card up, to drop it on the slot or the bin; null (and nothing changes) when none rests there.</summary>
    public Card? TryTake()
    {
        var card = Held;
        if (card is null)
        {
            return null;
        }

        Held = null;
        Changed?.Invoke();
        return card;
    }
}
