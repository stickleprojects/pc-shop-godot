using System;

namespace PcShop.Core;

/// <summary>Where a card was lifted from.</summary>
public enum CardOrigin
{
    /// <summary>The ISA slot.</summary>
    Slot,

    /// <summary>The loose-card rest spot on the bench.</summary>
    Rest,
}

/// <summary>Where a card is after it has been let go.</summary>
public enum CardPlace
{
    /// <summary>In the ISA slot (seated, its screw out).</summary>
    Slot,

    /// <summary>On the loose-card rest spot.</summary>
    Rest,

    /// <summary>In the bin: gone from the bench.</summary>
    Bin,
}

/// <summary>What the player let go of a carried card over.</summary>
public enum CardDropTarget
{
    /// <summary>The slot's place on the case.</summary>
    Slot,

    /// <summary>The bin panel.</summary>
    Bin,

    /// <summary>Anywhere else: the card goes to the rest spot.</summary>
    Elsewhere,
}

/// <summary>What happened to a card that was let go: where it is now, and the refusal when its drop was refused (the card then went back where it came from).</summary>
/// <param name="Now">Where the card is.</param>
/// <param name="Refusal">Why the drop was refused, or null when the card went where it was dropped.</param>
public readonly record struct CardDropResult(CardPlace Now, Refusal? Refusal);

/// <summary>Which drop target a release is over (R6, R8).</summary>
public static class CardDrop
{
    /// <summary>How near the slot, in metres along the slot's plane, a released card must be to count as over the slot.</summary>
    public const double SlotReachMetres = 0.06;

    /// <summary>The bin wins when the pointer is over it; otherwise the slot when the card is within reach of it; otherwise the rest spot.</summary>
    public static CardDropTarget Choose(bool overBin, double metresFromSlot)
    {
        if (overBin)
        {
            return CardDropTarget.Bin;
        }

        return metresFromSlot <= SlotReachMetres ? CardDropTarget.Slot : CardDropTarget.Elsewhere;
    }
}

/// <summary>
/// The card the player has lifted (R6, R8): taken out of the slot or off the rest spot, it is carried until it is let go.
/// Every action goes through the machine's guards first; a refusal changes nothing, and a card whose drop is refused goes back
/// where it came from, so a card is never lost and never in two places.
/// </summary>
public sealed class CardCarry
{
    private readonly Shop _shop;

    /// <summary>A carry on <paramref name="shop"/>'s machine and rest spot.</summary>
    public CardCarry(Shop shop)
    {
        _shop = shop ?? throw new ArgumentNullException(nameof(shop));
    }

    /// <summary>Raised after a card is lifted or let go.</summary>
    public event Action? Changed;

    /// <summary>The card being carried, or null.</summary>
    public Card? Carried { get; private set; }

    /// <summary>Where the carried card came from.</summary>
    public CardOrigin Origin { get; private set; }

    /// <summary>
    /// Lifts the card from the slot or the rest spot. From the slot this is the machine's pull guard: refused with the cover on, the power
    /// on, the slot empty or the screw in. Refused with <see cref="Refusal.PutOtherCardDown"/> when a card is already carried.
    /// </summary>
    /// <param name="from">Where to lift from.</param>
    /// <param name="coverOff">True when the cover is off the case.</param>
    /// <returns>Why the lift was refused, or null when the card is now carried.</returns>
    /// <exception cref="InvalidOperationException">The rest spot holds no card (the game only lifts a card it shows).</exception>
    public Refusal? TryLift(CardOrigin from, bool coverOff)
    {
        if (Carried is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        Card? card;
        if (from == CardOrigin.Slot)
        {
            var refusal = _shop.Machine.TryPull(coverOff, out card);
            if (refusal is not null)
            {
                return refusal;
            }
        }
        else
        {
            card = _shop.Hand.TryTake() ?? throw new InvalidOperationException("no card rests on the bench to lift");
        }

        Carried = card;
        Origin = from;
        Changed?.Invoke();
        return null;
    }

    /// <summary>
    /// Lets the carried card go over <paramref name="target"/>. Over the slot it is fitted (refused with the cover on, the power on or the slot
    /// taken); over the bin it is gone; elsewhere it rests on the bench (refused when another card already rests there). A refused card goes back
    /// to where it came from.
    /// </summary>
    /// <param name="target">What the card was let go over.</param>
    /// <param name="coverOff">True when the cover is off the case.</param>
    /// <returns>Where the card is now, and the refusal if the drop was refused.</returns>
    /// <exception cref="InvalidOperationException">No card is carried.</exception>
    public CardDropResult Drop(CardDropTarget target, bool coverOff)
    {
        var card = Carried ?? throw new InvalidOperationException("no card is being carried");
        Carried = null;
        CardDropResult result;
        switch (target)
        {
            case CardDropTarget.Slot:
                var fit = _shop.Machine.TryFit(card, coverOff);
                result = fit is null ? new CardDropResult(CardPlace.Slot, null) : GoBack(card, fit.Value);
                break;
            case CardDropTarget.Bin:
                result = new CardDropResult(CardPlace.Bin, null);
                break;
            default:
                var place = _shop.Hand.TryPlace(card);
                result = place is null ? new CardDropResult(CardPlace.Rest, null) : GoBack(card, place.Value);
                break;
        }

        Changed?.Invoke();
        return result;
    }

    // A card whose drop was refused returns to where it was lifted from, which is free (it was emptied by the lift),
    // unless the other place has been taken since: then it rests on the bench if it can, else the slot.
    private CardDropResult GoBack(Card card, Refusal refusal)
    {
        if (Origin == CardOrigin.Slot && _shop.Machine.Slot.TrySeat(card) is null)
        {
            return new CardDropResult(CardPlace.Slot, refusal);
        }

        if (_shop.Hand.TryPlace(card) is null)
        {
            return new CardDropResult(CardPlace.Rest, refusal);
        }

        _shop.Machine.Slot.TrySeat(card);
        return new CardDropResult(CardPlace.Slot, refusal);
    }
}
