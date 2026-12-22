using System.Collections.Generic;

namespace PcShop.Domain.Cables;

/// <summary>The power rails of a PC of the period, by name (<c>+5V</c>): what a connector carries into a part, what a card draws and what a board is fed with.</summary>
public static class PowerRails
{
    /// <summary>Every rail, in the order a power supply lists them.</summary>
    public static IReadOnlyList<string> All { get; } = ["+5V", "+12V", "-5V", "-12V"];
}
