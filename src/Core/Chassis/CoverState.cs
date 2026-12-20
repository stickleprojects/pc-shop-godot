using System;

namespace PcShop.Core.Chassis;

/// <summary>What a drag on the cover did (R13, R14, R15).</summary>
public enum CoverDragOutcome
{
    /// <summary>Nothing changed (no movement, or a pull away from the case on a cover that is already aside).</summary>
    None,

    /// <summary>The cover slid along its rails.</summary>
    Moved,

    /// <summary>A screw is in: the cover did not move, and should shake and click.</summary>
    Locked,

    /// <summary>The drag took the cover past the end of its rails: it has slid right off (the game then sends it to the background, see CoverSequence).</summary>
    SetAside,
}

/// <summary>
/// Where the cover is (R13 to R15): on its rails, <see cref="Position"/> metres back from closed, or slid
/// right off them (then it is "aside": the game sends it to the background). It is locked while any screw is in.
/// A drag past the end of the rails sets it aside, and a drag back towards the case picks it up again onto the rails. Plain metres, so it is testable without Godot.
/// </summary>
public sealed class CoverState
{
    /// <summary>A cover that slides <paramref name="travel"/> metres back to come off.</summary>
    public CoverState(double travel)
    {
        if (!double.IsFinite(travel) || travel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(travel), "the cover's travel must be a positive number of metres");
        }

        Travel = travel;
    }

    /// <summary>Raised after the cover moves or is set aside or picked up.</summary>
    public event Action? Changed;

    /// <summary>How far the cover slides back along its rails to come off, in metres.</summary>
    public double Travel { get; }

    /// <summary>How far back from closed it is on its rails, 0 to <see cref="Travel"/> (the end of the rails while aside).</summary>
    public double Position { get; private set; }

    /// <summary>True while the cover is slid right off its rails, off the case.</summary>
    public bool IsAside { get; private set; }

    /// <summary>True when the cover is fully on the case.</summary>
    public bool IsClosed => !IsAside && Position <= 0;

    /// <summary>True when the cover is clear of the case, so the card can be reached: slid right off, or at the very end of its rails.</summary>
    public bool IsOff => IsAside || Position >= Travel;

    /// <summary>
    /// Drags the cover <paramref name="metres"/> along its rails (positive is back, off the case). <paramref name="locked"/> is true while any screw is in:
    /// only the chassis knows that, so it is dragged through <see cref="Chassis.DragCover"/>.
    /// </summary>
    internal CoverDragOutcome Drag(double metres, bool locked)
    {
        if (locked)
        {
            return CoverDragOutcome.Locked;
        }

        if (!double.IsFinite(metres) || metres == 0)
        {
            return CoverDragOutcome.None;
        }

        if (IsAside)
        {
            if (metres > 0)
            {
                return CoverDragOutcome.None;
            }

            IsAside = false;
            Position = Math.Max(0, Travel + metres);
            Changed?.Invoke();
            return CoverDragOutcome.Moved;
        }

        var next = Math.Clamp(Position + metres, 0, Travel);
        if (next == Position)
        {
            return CoverDragOutcome.None;
        }

        Position = next;
        if (Position >= Travel)
        {
            IsAside = true;
            Changed?.Invoke();
            return CoverDragOutcome.SetAside;
        }

        Changed?.Invoke();
        return CoverDragOutcome.Moved;
    }
}
