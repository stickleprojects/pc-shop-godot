using System.Collections.Generic;
using PcShop.Core.Config;

namespace PcShop.Core.Cables;

/// <summary>What a shop needs to give its machine cables: the settings, the career's hint level (whether there are any cables at it) and the types of cable (change 0038).</summary>
/// <param name="Settings">The cable settings: the threshold and the routing.</param>
/// <param name="Types">The types of cable, as <c>data/cables.json</c> gives them.</param>
/// <param name="HintLevel">The career's hint level (<see cref="CareerSettings.HintLevel"/>): the machine has cables when it is below the settings' threshold.</param>
public sealed record Cabling(CableSettings Settings, IReadOnlyList<CableType> Types, int HintLevel = CareerSettings.DefaultHintLevel)
{
    /// <summary>No cables: today's game, where a fitted part counts as connected.</summary>
    public static Cabling None { get; } = new(CableSettings.Off, []);

    /// <summary>True when the machine has cables to connect and remove at the hint level.</summary>
    public bool CablesPresent => Settings.CablesPresentAt(HintLevel);
}
