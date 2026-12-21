using System.Collections.Generic;

namespace PcShop.Core.Config;

/// <summary>The <c>machine</c> object of a job file, as it is stored (ADR 0006): what the file holds, with no behaviour. <see cref="MachineConfigReader"/> fills and checks it.</summary>
public sealed record MachineConfig
{
    /// <summary>The machine's model, as the ticket says it.</summary>
    public required string Name { get; init; }

    /// <summary>The year the machine is from.</summary>
    public required int Year { get; init; }

    /// <summary>How long the machine takes from switch-on to its power-on checks, in seconds.</summary>
    public required double StartUpSeconds { get; init; }

    /// <summary>True when the machine comes in with its mains cable plugged in.</summary>
    public required bool MainsPluggedIn { get; init; }

    /// <summary>The ids of the cables that arrive removed at a hint level that has cables (<c>drive-power</c>); empty when every cable arrives plugged in, as in the first job.</summary>
    public List<string> Unplugged { get; init; } = [];

    /// <summary>True when the job starts with the machine taken apart: the desk empty and every part in the bin (change 0036, R21). Left out, the machine comes in whole.</summary>
    public bool StartsApart { get; init; }

    /// <summary>The case and every part in it.</summary>
    public required FittedPartConfig Build { get; init; }
}

/// <summary>One part of the machine's tree as it is stored: the part's id, the parts in its slots, and, for a card, what is wrong with it.</summary>
public sealed record FittedPartConfig
{
    /// <summary>The id of the part.</summary>
    public required string Part { get; init; }

    /// <summary>The parts in the part's own slots, by slot name; empty when none is named.</summary>
    public Dictionary<string, FittedPartConfig> Slots { get; init; } = [];

    /// <summary>A graphics card's faults by id; null when the key is not there.</summary>
    public List<string>? Faults { get; init; }
}
