using System;
using System.Collections.Generic;
using PcShop.Domain.Parts;

namespace PcShop.Core.Parts;

/// <summary>
/// The parts box (R7, R8, R10): the removed parts, in the order they were put in, any number of them. A part is found by its hidden id
/// (<see cref="UnitId"/>), never by equality, so two parts of one model are still told apart; the position says only where it lies.
/// </summary>
public sealed class PartsBox
{
    private readonly List<IPart> _parts = new();

    /// <summary>Raised after a part is put in or taken out.</summary>
    public event Action? Changed;

    /// <summary>How many parts the box holds.</summary>
    public int Count => _parts.Count;

    /// <summary>The part at <paramref name="index"/>, counting from the first put in.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such part.</exception>
    public IPart At(int index)
    {
        CheckIndex(index);
        return _parts[index];
    }

    /// <summary>The part with the id <paramref name="unit"/>, or null when the box does not hold it.</summary>
    public IPart? Find(UnitId unit) => _parts.Find(part => part.Unit == unit);

    /// <summary>Takes the part with the id <paramref name="unit"/> out and returns it; the others keep their order.</summary>
    /// <exception cref="ArgumentException">The box does not hold that part.</exception>
    public IPart TakeById(UnitId unit)
    {
        var index = _parts.FindIndex(part => part.Unit == unit);
        return index < 0 ? throw new ArgumentException("the box does not hold that part", nameof(unit)) : TakeAt(index);
    }

    /// <summary>Puts <paramref name="part"/> in, after the others. The box never refuses.</summary>
    public void Put(IPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        _parts.Add(part);
        Changed?.Invoke();
    }

    /// <summary>Takes the part at <paramref name="index"/> out and returns it; the others keep their order.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such part.</exception>
    public IPart TakeAt(int index)
    {
        CheckIndex(index);
        var part = _parts[index];
        _parts.RemoveAt(index);
        Changed?.Invoke();
        return part;
    }

    private void CheckIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _parts.Count);
    }
}
