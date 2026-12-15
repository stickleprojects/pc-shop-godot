using System;
using System.Linq;

namespace PcShop.Core;

/// <summary>
/// The loose-card places on the bench (a card put down rests on one): <see cref="Spots"/> of them, at most one card on each. Kieron,
/// playtesting M5 (15 Dec 2026), pulled the dead card out onto the bench and found he could not take the working card: both cards
/// have to be able to lie on the bench together.
/// </summary>
public sealed class RestPlace
{
    /// <summary>How many cards the bench can hold at once.</summary>
    public const int Spots = 2;

    private readonly Card?[] _cards = new Card?[Spots];

    /// <summary>Raised after a card is put down or picked up.</summary>
    public event Action? Changed;

    /// <summary>How many cards rest on the bench.</summary>
    public int Count => _cards.Count(card => card is not null);

    /// <summary>The card resting on place <paramref name="spot"/>, or null.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such place.</exception>
    public Card? At(int spot)
    {
        CheckSpot(spot);
        return _cards[spot];
    }

    /// <summary>
    /// Puts a card down on place <paramref name="spot"/>, or on the first free place when that one is taken; refuses with
    /// <see cref="Refusal.BenchFull"/> when every place is taken. The place it landed on is in <paramref name="landed"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such place.</exception>
    public Refusal? TryPlace(Card card, int spot, out int landed)
    {
        ArgumentNullException.ThrowIfNull(card);
        CheckSpot(spot);
        landed = _cards[spot] is null ? spot : Array.FindIndex(_cards, held => held is null);
        if (landed < 0)
        {
            landed = spot;
            return Refusal.BenchFull;
        }

        _cards[landed] = card;
        Changed?.Invoke();
        return null;
    }

    /// <summary>Puts a card down on the first free place; refuses with <see cref="Refusal.BenchFull"/> when every place is taken.</summary>
    public Refusal? TryPlace(Card card) => TryPlace(card, 0, out _);

    /// <summary>Picks up the card on place <paramref name="spot"/>, to drop it on the slot or the bin; null (and nothing changes) when none rests there.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such place.</exception>
    public Card? TryTake(int spot)
    {
        CheckSpot(spot);
        var card = _cards[spot];
        if (card is null)
        {
            return null;
        }

        _cards[spot] = null;
        Changed?.Invoke();
        return card;
    }

    private static void CheckSpot(int spot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(spot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(spot, Spots);
    }
}
