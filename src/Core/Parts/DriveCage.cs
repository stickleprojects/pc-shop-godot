using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// A drive cage (change 0036, R9): a frame that fits a bay of the case and holds drives in slots of its own. What it holds travels with it, so taking the cage out takes its disk
/// too, and the disk can come out of it first (the chassis decides when). It owns which drive is in which of its slots; whether a screw holds the cage or a drive in it is the chassis's.
/// </summary>
public sealed class DriveCage : IPart
{
    /// <summary>The kind of part that is a drive cage, as the part ids name it (<c>base/drive-cage/cage525</c>).</summary>
    public const string KindId = "drive-cage";

    /// <summary>The kind of bay the shipped cage fits.</summary>
    public const string BayFits = "drive-5.25";

    private readonly Dictionary<string, IPart> _held = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<PartSlot> _slots;

    /// <summary>A cage with the id <paramref name="unit"/>, of the model <paramref name="modelId"/>, fitting <paramref name="fits"/> and having <paramref name="slots"/>, all empty.</summary>
    public DriveCage(UnitId unit, string modelId, string? fits, IReadOnlyList<PartSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(modelId);
        ArgumentNullException.ThrowIfNull(slots);
        Unit = unit;
        ModelId = modelId;
        Fits = fits;
        _slots = slots;
    }

    /// <inheritdoc/>
    public UnitId Unit { get; }

    /// <inheritdoc/>
    public string ModelId { get; }

    /// <inheritdoc/>
    public string? Fits { get; }

    /// <summary>The cage's own slots, in the order of its part's data.</summary>
    public IReadOnlyList<PartSlot> Slots => _slots;

    /// <summary>What the cage holds now, in the order of its slots.</summary>
    public IReadOnlyList<IPart> Held => [.. _slots.Select(slot => In(slot.Point)).OfType<IPart>()];

    /// <summary>The part in the slot at <paramref name="point"/>, or null when it is empty or the cage has no such slot.</summary>
    public IPart? In(string point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return _held.GetValueOrDefault(point);
    }

    /// <summary>Puts <paramref name="part"/> in the slot at <paramref name="point"/> (the job's start, or the chassis fitting it); refuses with <see cref="Refusal.SlotTaken"/> when it holds a part, <see cref="Refusal.WrongKind"/> when the cage has no such slot.</summary>
    internal Refusal? TryHold(string point, IPart part)
    {
        ArgumentNullException.ThrowIfNull(point);
        ArgumentNullException.ThrowIfNull(part);
        if (_slots.All(slot => slot.Point != point))
        {
            return Refusal.WrongKind;
        }

        return _held.TryAdd(point, part) ? null : Refusal.SlotTaken;
    }

    /// <summary>Lifts the part out of the slot at <paramref name="point"/>; refuses with <see cref="Refusal.SlotEmpty"/> when it holds none.</summary>
    internal Refusal? TryRelease(string point, out IPart? part)
    {
        ArgumentNullException.ThrowIfNull(point);
        part = null;
        if (!_held.Remove(point, out var held))
        {
            return Refusal.SlotEmpty;
        }

        part = held;
        return null;
    }
}
