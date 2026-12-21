using System;

namespace PcShop.Core.Workbench;

/// <summary>
/// The tray at the bottom right (R12): it holds the screws that have been taken out. It has no limit for now (Kieron, 21 Dec 2026): any screw undone goes in,
/// so the tray never turns one away, including the bracket screw made when a card is fitted in a connector the machine had no card in (a spares bin is
/// deferred to a later change).
/// </summary>
public sealed class Tray
{
    /// <summary>Raised after <see cref="Count"/> changes.</summary>
    public event Action<int>? Changed;

    /// <summary>How many screws are in it.</summary>
    public int Count { get; private set; }

    /// <summary>What the tray's label says.</summary>
    public string Text => $"Tray: {Count}";

    /// <summary>Puts one screw in; the tray never refuses one.</summary>
    public void Add()
    {
        Count++;
        Changed?.Invoke(Count);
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
