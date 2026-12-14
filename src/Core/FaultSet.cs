using System;
using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>The faults a machine can have. The first change has exactly one (R15, AC19).</summary>
public enum Fault
{
    /// <summary>The ISA VGA card is dead.</summary>
    DeadVgaCard,
}

/// <summary>The one fault of the first job, and how to tell whether a machine has it.</summary>
public static class FaultSet
{
    /// <summary>Every fault the game knows: exactly one.</summary>
    public static IReadOnlyList<Fault> All { get; } = [Fault.DeadVgaCard];

    /// <summary>The faults <paramref name="machine"/> has now: a dead video card in the slot, seated or fitted.</summary>
    public static IReadOnlyList<Fault> Present(Machine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        var card = machine.Slot.Card;
        return card is { Kind: CardKind.Vga, IsWorking: false } ? [Fault.DeadVgaCard] : [];
    }
}
