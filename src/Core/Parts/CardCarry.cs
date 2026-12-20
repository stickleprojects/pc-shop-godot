using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>Where a card was lifted from.</summary>
public enum CardOrigin
{
    /// <summary>The ISA slot.</summary>
    Slot,

    /// <summary>The bench's rest place.</summary>
    Rest,

    /// <summary>The parts box.</summary>
    Box,
}

/// <summary>Where a card is after it has been let go.</summary>
public enum CardPlace
{
    /// <summary>In the ISA slot (seated, its screw out).</summary>
    Slot,

    /// <summary>On the rest place on the bench.</summary>
    Rest,

    /// <summary>In the parts box.</summary>
    Box,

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

    /// <summary>The parts box.</summary>
    Box,

    /// <summary>Anywhere else: a card from the slot or the box goes to the box, and a card from the rest place goes back to it.</summary>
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

    /// <summary>The bin wins when the pointer is over it, then the parts box; otherwise the slot when the card is within reach of it; otherwise elsewhere.</summary>
    public static CardDropTarget Choose(bool overBin, bool overBox, double metresFromSlot)
    {
        if (overBin)
        {
            return CardDropTarget.Bin;
        }

        if (overBox)
        {
            return CardDropTarget.Box;
        }

        return metresFromSlot <= SlotReachMetres ? CardDropTarget.Slot : CardDropTarget.Elsewhere;
    }

    /// <summary>
    /// True when a drop opens the close look at once (0018, R7): the card was pulled out of its slot and has landed in the parts box, whether it
    /// was let go over the box or elsewhere, with nothing refused. A refused drop, the bin, the slot again and a card that began on the bench
    /// or in the box open nothing.
    /// </summary>
    public static bool OpensLook(CardOrigin origin, CardDropResult result) => origin == CardOrigin.Slot && result is { Now: CardPlace.Box, Refusal: null };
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
    public IIsaCard? Carried { get; private set; }

    /// <summary>Where the carried card came from.</summary>
    public CardOrigin Origin { get; private set; }

    /// <summary>The ISA connector the carried card was lifted for: where a card from the slot goes back to when its drop is refused.</summary>
    public string FromConnector { get; private set; } = string.Empty;

    /// <summary>Which place in the parts box the carried card came from, when it came out of the box.</summary>
    public int FromIndex { get; private set; }

    /// <summary>
    /// Lifts the card from the connector, the rest place or the parts box. From the connector this is the machine's pull guard: refused with the cover on, the power
    /// on, the connector empty or the screw in. Refused with <see cref="Refusal.PutOtherCardDown"/> when a card is already carried.
    /// </summary>
    /// <param name="from">Where to lift from.</param>
    /// <param name="connector">The ISA connector to lift from, when lifting from the slot; the game passes the graphics card's connector point.</param>
    /// <param name="index">Which part of the box to lift, when lifting from the box (found by position, never by equality).</param>
    /// <returns>Why the lift was refused, or null when the card is now carried.</returns>
    /// <exception cref="InvalidOperationException">The place holds no card, or the box part is not a card (the game only lifts a card it shows).</exception>
    public Refusal? TryLift(CardOrigin from, string connector, int index = 0)
    {
        if (Carried is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        IIsaCard? card;
        switch (from)
        {
            case CardOrigin.Slot:
                var refusal = _shop.Machine.TryPull(connector, out card);
                if (refusal is not null)
                {
                    return refusal;
                }

                break;
            case CardOrigin.Rest:
                card = _shop.RestPlace.TryTake() ?? throw new InvalidOperationException("no card rests on the bench to lift");
                break;
            default:
                card = _shop.Box.At(index) as IIsaCard ?? throw new InvalidOperationException("that part of the box is not a card to lift");
                _shop.Box.TakeAt(index);
                break;
        }

        Carried = card;
        Origin = from;
        FromConnector = connector;
        FromIndex = index;
        Changed?.Invoke();
        return null;
    }

    /// <summary>
    /// Lets the carried card go over <paramref name="target"/>. Over the slot it is fitted on <paramref name="connector"/> (refused with the cover on, the power on or the slot
    /// taken); over the bin it is gone; over the box it goes into the box; elsewhere a card from the slot or the box goes to the box, and a card from the
    /// rest place goes back to it. A refused card goes back to where it came from.
    /// </summary>
    /// <param name="target">What the card was let go over.</param>
    /// <param name="connector">The ISA connector the slot is: the graphics card's connector point.</param>
    /// <returns>Where the card is now, and the refusal if the drop was refused.</returns>
    /// <exception cref="InvalidOperationException">No card is carried.</exception>
    public CardDropResult Drop(CardDropTarget target, string connector)
    {
        var card = Carried ?? throw new InvalidOperationException("no card is being carried");
        Carried = null;
        CardDropResult result;
        switch (target)
        {
            case CardDropTarget.Slot:
                var fit = _shop.Machine.TryFit(connector, card);
                result = fit is null ? new CardDropResult(CardPlace.Slot, null) : GoBack(card, fit.Value);
                break;
            case CardDropTarget.Bin:
                result = new CardDropResult(CardPlace.Bin, null);
                break;
            case CardDropTarget.Box:
                result = PutInBox(card);
                break;
            default:
                result = Origin == CardOrigin.Rest ? BackOnRestPlace(card) : PutInBox(card);
                break;
        }

        Changed?.Invoke();
        return result;
    }

    private CardDropResult PutInBox(IIsaCard card)
    {
        _shop.Box.Put(card);
        return new CardDropResult(CardPlace.Box, null);
    }

    private CardDropResult BackOnRestPlace(IIsaCard card) =>
        _shop.RestPlace.TryPlace(card) is null ? new CardDropResult(CardPlace.Rest, null) : PutInBox(card);

    // A card whose drop was refused returns to where it was lifted from, which is free (the lift emptied it); if it cannot (the machine's guards
    // refuse the slot again), the box takes it, as it takes anything.
    private CardDropResult GoBack(IIsaCard card, Refusal refusal)
    {
        if (Origin == CardOrigin.Slot && _shop.Machine.TryFit(FromConnector, card) is null)
        {
            return new CardDropResult(CardPlace.Slot, refusal);
        }

        if (Origin == CardOrigin.Rest && _shop.RestPlace.TryPlace(card) is null)
        {
            return new CardDropResult(CardPlace.Rest, refusal);
        }

        _shop.Box.Put(card);
        return new CardDropResult(CardPlace.Box, refusal);
    }
}
