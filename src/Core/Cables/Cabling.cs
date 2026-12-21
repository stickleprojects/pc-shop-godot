using System;
using System.Collections.Generic;
using PcShop.Core.Config;

namespace PcShop.Core.Cables;

/// <summary>What a shop needs to give its machine cables: the settings (whether there are any at this hint level) and the types of cable (change 0038).</summary>
/// <param name="Settings">The cable settings; the machine has cables when <see cref="CableSettings.CablesPresent"/>.</param>
/// <param name="Types">The types of cable, as <c>data/cables.json</c> gives them.</param>
public sealed record Cabling(CableSettings Settings, IReadOnlyList<CableType> Types)
{
    /// <summary>No cables: today's game, where a fitted part counts as connected.</summary>
    public static Cabling None { get; } = new(CableSettings.Off, []);
}
