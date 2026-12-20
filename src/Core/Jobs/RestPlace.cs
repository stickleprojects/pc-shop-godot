using System;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Jobs;

/// <summary>
/// The bench's one rest place (R9): the card bought from stock arrives and lies here. A removed part goes to the parts box and not here, so
/// the new card stands alone (Kieron, 15 Dec 2026, playtesting: the second place made the two cards hard to tell apart).
/// </summary>
public sealed class RestPlace
{
    /// <summary>Raised after a card is put down or picked up.</summary>
    public event Action? Changed;

    /// <summary>The card resting here, or null.</summary>
    public IIsaCard? Card { get; private set; }

    /// <summary>
    /// Puts a card down; refuses with <see cref="Refusal.BenchFull"/>, and nothing changes, when a card already rests here.
    /// </summary>
    public Refusal? TryPlace(IIsaCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (Card is not null)
        {
            return Refusal.BenchFull;
        }

        Card = card;
        Changed?.Invoke();
        return null;
    }

    /// <summary>Picks up the card, to drop it on the slot, the box or the bin; null (and nothing changes) when none rests here.</summary>
    public IIsaCard? TryTake()
    {
        var card = Card;
        if (card is null)
        {
            return null;
        }

        Card = null;
        Changed?.Invoke();
        return card;
    }
}
