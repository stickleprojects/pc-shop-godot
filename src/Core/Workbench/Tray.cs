using System;

namespace PcShop.Core.Workbench;

/// <summary>The tray at the bottom right (R12): it holds the screws that have been taken out, up to the number the case has.</summary>
public sealed class Tray
{
    /// <summary>A tray that takes up to <paramref name="capacity"/> screws.</summary>
    public Tray(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        Capacity = capacity;
    }

    /// <summary>Raised after <see cref="Count"/> changes.</summary>
    public event Action<int>? Changed;

    /// <summary>How many screws the tray can hold.</summary>
    public int Capacity { get; }

    /// <summary>How many screws are in it.</summary>
    public int Count { get; private set; }

    /// <summary>What the tray's label says.</summary>
    public string Text => $"Tray: {Count}";

    /// <summary>Puts one screw in; false (and nothing changes) when the tray is full.</summary>
    public bool Add()
    {
        if (Count >= Capacity)
        {
            return false;
        }

        Count++;
        Changed?.Invoke(Count);
        return true;
    }

    /// <summary>Takes one screw out (to put it back in the case); false (and nothing changes) when the tray is empty.</summary>
    public bool TryTake()
    {
        if (Count <= 0)
        {
            return false;
        }

        Count--;
        Changed?.Invoke(Count);
        return true;
    }
}
