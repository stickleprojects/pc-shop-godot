using System;
using PcShop.Domain.Bios;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Parts;

/// <summary>
/// The machine's one ISA slot: empty, or holding a card. Whether the card is screwed in is the chassis's to say (change 0032). A card in the slot answers the checks either way.
/// The slot knows nothing of power, the cover or screws: <see cref="Machine"/> adds those guards, so only the core can seat or remove.
/// </summary>
public sealed class IsaSlot
{
    /// <summary>Raised after a card is seated or removed.</summary>
    public event Action? Changed;

    /// <summary>The card in the slot, or null when empty.</summary>
    public Card? Card { get; private set; }

    /// <summary>A slot that already holds <paramref name="card"/> (the machine as the job brings it).</summary>
    public static IsaSlot WithFitted(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return new IsaSlot { Card = card };
    }

    /// <summary>How the slot answers the checks: its card's answer; an empty slot does not pass.</summary>
    public StageAnswer Answer() => Card?.Answer() ?? StageAnswer.Dead;

    /// <summary>Seats a card; refuses with <see cref="Refusal.SlotTaken"/> when the slot is not empty.</summary>
    internal Refusal? TrySeat(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (Card is not null)
        {
            return Refusal.SlotTaken;
        }

        Card = card;
        Changed?.Invoke();
        return null;
    }

    /// <summary>Lifts the card out. Refuses with <see cref="Refusal.SlotEmpty"/> on an empty slot; <paramref name="card"/> is the card on success, else null.</summary>
    internal Refusal? TryRemove(out Card? card)
    {
        card = Card;
        if (card is null)
        {
            return Refusal.SlotEmpty;
        }

        Card = null;
        Changed?.Invoke();
        return null;
    }
}
