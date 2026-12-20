using System.Collections.Generic;

namespace PcShop.Core.Chassis;

/// <summary>A kind of case, as its part's data describes it (<c>noiseReductionDb</c> and <c>slots</c>).</summary>
/// <param name="NoiseReductionDecibels">How many decibels quieter the fan is with the cover on than with it off.</param>
/// <param name="Slots">The case's slots by name (<c>slot.bay_525_upper</c>), each with the kind of slot it takes (<c>drive-5.25</c>), so a part fits when its own <c>fits</c> says the same: from the case part's own <c>slots</c>.</param>
public sealed record CaseModel(double NoiseReductionDecibels, IReadOnlyDictionary<string, string> Slots)
{
    /// <summary>The kind of part that is a case, as the part ids name it (<c>base/case/at-desktop</c>).</summary>
    public const string KindId = "case";
}
