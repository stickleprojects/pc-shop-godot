namespace PcShop.Core.Boot;

/// <summary>The machine's power supply: it gives power, and its fan turns or does not.</summary>
/// <param name="FanId">Which fan the power supply has: the id of the fan part fitted in it (<c>base/fan/f80</c>).</param>
/// <param name="FanWorks">True when the fan turns. Always true in the shop's machine for now; nothing breaks it yet.</param>
public sealed record PowerSupply(string FanId, bool FanWorks = true)
{
    /// <summary>The kind of part that is a power supply, as the part ids name it (<c>base/power-supply/abc1</c>).</summary>
    public const string KindId = "power-supply";
}
