using System;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>Where a card was lifted from.</summary>
public enum CarryOrigin
{
    /// <summary>The ISA slot.</summary>
    Slot,

    /// <summary>The bench's rest place.</summary>
    Rest,

    /// <summary>The parts box.</summary>
    Box,
}

/// <summary>Where a card is after it has been let go.</summary>
public enum CarryPlace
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
public enum CarryTarget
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
public readonly record struct CarryResult(CarryPlace Now, Refusal? Refusal);

/// <summary>Which drop target a release is over (R6, R8).</summary>
public static class CarryDrop
{
    /// <summary>How near the slot, in metres along the slot's plane, a released card must be to count as over the slot.</summary>
    public const double SlotReachMetres = 0.06;

    /// <summary>The bin wins when the pointer is over it, then the parts box; otherwise the slot when the card is within reach of it; otherwise elsewhere.</summary>
    public static CarryTarget Choose(bool overBin, bool overBox, double metresFromSlot)
    {
        if (overBin)
        {
            return CarryTarget.Bin;
        }

        if (overBox)
        {
            return CarryTarget.Box;
        }

        return metresFromSlot <= SlotReachMetres ? CarryTarget.Slot : CarryTarget.Elsewhere;
    }

    /// <summary>
    /// True when a drop opens the close look at once (0018, R7): the card was pulled out of its slot and has landed in the parts box, whether it
    /// was let go over the box or elsewhere, with nothing refused. A refused drop, the bin, the slot again and a card that began on the bench
    /// or in the box open nothing.
    /// </summary>
    public static bool OpensLook(CarryOrigin origin, CarryResult result) => origin == CarryOrigin.Slot && result is { Now: CarryPlace.Box, Refusal: null };
}

/// <summary>
/// The part the player has lifted (R4, R10, R17): taken out of a place in the machine, off the rest spot or out of the parts box, it is carried until it is let go.
/// It is any part (<see cref="IPart"/>), found in the box by its hidden id. Every action goes through the chassis's guards first; a refusal changes nothing, and a
/// part whose drop is refused goes back where it came from, so a part is never lost and never in two places.
/// </summary>
public sealed class PartCarry
{
    private readonly Shop _shop;

    /// <summary>A carry on <paramref name="shop"/>'s machine, rest spot and box.</summary>
    public PartCarry(Shop shop)
    {
        _shop = shop ?? throw new ArgumentNullException(nameof(shop));
    }

    /// <summary>Raised after a part is lifted or let go.</summary>
    public event Action? Changed;

    /// <summary>The part being carried, or null.</summary>
    public IPart? Carried { get; private set; }

    /// <summary>Where the carried part came from.</summary>
    public CarryOrigin Origin { get; private set; }

    /// <summary>The place the carried part was lifted from, when it came out of the machine: where it goes back to when its drop is refused.</summary>
    public Place? FromPlace { get; private set; }

    /// <summary>Where the carried part was fitted before it came to the bin or the hand, for the bin's label when it goes back there; null when that is not known.</summary>
    public Place? WasIn { get; private set; }

    /// <summary>
    /// Lifts the part out of <paramref name="place"/> of the machine: the chassis's take-out, refused with the cover on, the power on, the place empty or the part held.
    /// Refused with <see cref="Refusal.PutOtherCardDown"/> when a part is already carried.
    /// </summary>
    /// <returns>Why the lift was refused, or null when the part is now carried.</returns>
    public Refusal? TryLiftFromMachine(Place place)
    {
        if (Carried is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        var refusal = _shop.Machine.Chassis.TakeOut(place, out var part);
        if (refusal is not null)
        {
            return refusal;
        }

        Lift(part!, CarryOrigin.Slot, place, place);
        return null;
    }

    /// <summary>Lifts the card resting on the bench. Refused with <see cref="Refusal.PutOtherCardDown"/> when a part is already carried.</summary>
    /// <exception cref="InvalidOperationException">No card rests on the bench.</exception>
    public Refusal? TryLiftFromRest()
    {
        if (Carried is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        Lift(_shop.RestPlace.TryTake() ?? throw new InvalidOperationException("no card rests on the bench to lift"), CarryOrigin.Rest, null, null);
        return null;
    }

    /// <summary>Lifts the part with the id <paramref name="unit"/> out of the parts box. Refused with <see cref="Refusal.PutOtherCardDown"/> when a part is already carried.</summary>
    /// <exception cref="ArgumentException">The box does not hold that part.</exception>
    public Refusal? TryLiftFromBox(UnitId unit)
    {
        if (Carried is not null)
        {
            return Refusal.PutOtherCardDown;
        }

        var was = _shop.Box.WasIn(unit);
        Lift(_shop.Box.TakeById(unit), CarryOrigin.Box, null, was);
        return null;
    }

    private void Lift(IPart part, CarryOrigin origin, Place? place, Place? wasIn)
    {
        Carried = part;
        WasIn = wasIn;
        Origin = origin;
        FromPlace = place;
        Changed?.Invoke();
    }

    /// <summary>
    /// Lets the carried part go over <paramref name="target"/>. Over the slot it is fitted in <paramref name="place"/> (refused with the cover on, the power on, a slot of another kind or the
    /// slot taken); over the bin it is gone; over the box it goes into the box; elsewhere a part from the slot or the box goes to the box, and a card from the
    /// rest place goes back to it. A refused part goes back to where it came from.
    /// </summary>
    /// <param name="target">What the part was let go over.</param>
    /// <param name="place">The place the slot is, when <paramref name="target"/> is the slot; ignored otherwise.</param>
    /// <returns>Where the part is now, and the refusal if the drop was refused.</returns>
    /// <exception cref="InvalidOperationException">No part is carried.</exception>
    public CarryResult Drop(CarryTarget target, Place place)
    {
        var part = Carried ?? throw new InvalidOperationException("no part is being carried");
        Carried = null;
        CarryResult result;
        switch (target)
        {
            case CarryTarget.Slot:
                var fit = _shop.Machine.Chassis.Fit(place, part);
                result = fit is null ? new CarryResult(CarryPlace.Slot, null) : GoBack(part, fit.Value);
                break;
            case CarryTarget.Bin:
                result = new CarryResult(CarryPlace.Bin, null);
                break;
            case CarryTarget.Box:
                result = PutInBox(part);
                break;
            default:
                result = Origin == CarryOrigin.Rest && part is IIsaCard card ? BackOnRestPlace(card) : PutInBox(part);
                break;
        }

        Changed?.Invoke();
        return result;
    }

    private CarryResult PutInBox(IPart part)
    {
        _shop.Box.Put(part, WasIn);
        return new CarryResult(CarryPlace.Box, null);
    }

    private CarryResult BackOnRestPlace(IIsaCard card) =>
        _shop.RestPlace.TryPlace(card) is null ? new CarryResult(CarryPlace.Rest, null) : PutInBox(card);

    // A part whose drop was refused returns to where it was lifted from, which is free (the lift emptied it); if it cannot (the chassis's guards
    // refuse the place again), the box takes it, as it takes anything.
    private CarryResult GoBack(IPart part, Refusal refusal)
    {
        if (Origin == CarryOrigin.Slot && FromPlace is { } from && _shop.Machine.Chassis.Fit(from, part) is null)
        {
            return new CarryResult(CarryPlace.Slot, refusal);
        }

        if (Origin == CarryOrigin.Rest && part is IIsaCard card && _shop.RestPlace.TryPlace(card) is null)
        {
            return new CarryResult(CarryPlace.Rest, refusal);
        }

        _shop.Box.Put(part, WasIn);
        return new CarryResult(CarryPlace.Box, refusal);
    }
}
