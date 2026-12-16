namespace PcShop.Core;

/// <summary>The machine's power supply: it gives power, and its fan turns or does not.</summary>
/// <param name="FanId">Which fan the power supply has: the key of its model in the data.</param>
/// <param name="FanWorks">True when the fan turns. Always true in the shop's machine for now; nothing breaks it yet.</param>
public sealed record PowerSupply(string FanId, bool FanWorks = true);
