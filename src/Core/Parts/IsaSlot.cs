using System;
using PcShop.Core.Bios;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Parts;

/// <summary>Where the card in the ISA slot is (R6, R8): not there, sitting in the slot, or sitting in it and held by its bracket screw.</summary>
public enum SlotState
{
    /// <summary>No card.</summary>
    Empty,

    /// <summary>A card is in the slot, its bracket screw out: it still boots, but it counts as left undone when the machine is handed back.</summary>
    Seated,

    /// <summary>A card is in the slot with its bracket screw in: it counts as fitted and secure.</summary>
    Fitted,
}

/// <summary>
/// The machine's one ISA slot. A card goes Empty, Seated, Fitted and back; the bracket screw is in exactly while the card is fitted. A card in the slot answers the checks whether or not its screw is in.
/// The slot knows nothing of power or the cover: <see cref="Machine"/> adds those guards.
/// </summary>
public sealed class IsaSlot
{
    /// <summary>Raised after the card or its screw changes.</summary>
    public event Action? Changed;

    /// <summary>Raised after a card is seated or removed, before <see cref="Changed"/>; not when the bracket screw moves.</summary>
    public event Action? CardChanged;

    /// <summary>Where the card is.</summary>
    public SlotState State { get; private set; }

    /// <summary>The card in the slot, or null when empty.</summary>
    public Card? Card { get; private set; }

    /// <summary>True while the bracket screw is in.</summary>
    public bool ScrewIn => State == SlotState.Fitted;

    /// <summary>A slot that already holds <paramref name="card"/>, screwed in (the machine as the job brings it).</summary>
    public static IsaSlot WithFitted(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return new IsaSlot { Card = card, State = SlotState.Fitted };
    }

    /// <summary>How the slot answers the checks: its card's answer, seated or screwed in; an empty slot does not pass.</summary>
    public StageAnswer Answer() => Card?.Answer() ?? StageAnswer.Dead;

    /// <summary>Seats a card, screw out; refuses with <see cref="Refusal.SlotTaken"/> when the slot is not empty.</summary>
    public Refusal? TrySeat(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (State != SlotState.Empty)
        {
            return Refusal.SlotTaken;
        }

        Card = card;
        State = SlotState.Seated;
        CardChanged?.Invoke();
        Changed?.Invoke();
        return null;
    }

    /// <summary>Puts the bracket screw in. Refuses with <see cref="Refusal.SlotEmpty"/> on an empty slot; a screw already in is left as it is.</summary>
    public Refusal? TryScrew()
    {
        if (State == SlotState.Empty)
        {
            return Refusal.SlotEmpty;
        }

        if (State == SlotState.Seated)
        {
            State = SlotState.Fitted;
            Changed?.Invoke();
        }

        return null;
    }

    /// <summary>Takes the bracket screw out. Refuses with <see cref="Refusal.SlotEmpty"/> on an empty slot; a screw already out is left as it is.</summary>
    public Refusal? TryUnscrew()
    {
        if (State == SlotState.Empty)
        {
            return Refusal.SlotEmpty;
        }

        if (State == SlotState.Fitted)
        {
            State = SlotState.Seated;
            Changed?.Invoke();
        }

        return null;
    }

    /// <summary>
    /// Lifts the card out. Refuses with <see cref="Refusal.SlotEmpty"/> on an empty slot and with
    /// <see cref="Refusal.BracketScrewIn"/> while the screw is in; <paramref name="card"/> is the card on success, else null.
    /// </summary>
    public Refusal? TryRemove(out Card? card)
    {
        card = null;
        if (State == SlotState.Empty)
        {
            return Refusal.SlotEmpty;
        }

        if (State == SlotState.Fitted)
        {
            return Refusal.BracketScrewIn;
        }

        card = Card;
        Card = null;
        State = SlotState.Empty;
        CardChanged?.Invoke();
        Changed?.Invoke();
        return null;
    }
}
