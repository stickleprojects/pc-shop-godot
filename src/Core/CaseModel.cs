using System.Collections.Generic;

namespace PcShop.Core;

/// <summary>A kind of case, as the data describes it (<c>caseModels</c>).</summary>
/// <param name="NoiseReductionDecibels">How many decibels quieter the fan is with the cover on than with it off.</param>
/// <param name="Slots">The case's slots by name (<c>slot.bay_525_upper</c>), each with the kind of slot it takes (<c>drive-5.25</c>), so a part fits when its own <c>fits</c> says the same. It lives here, in the job's data, until the case is a part of its own with a <c>part.json</c>.</param>
public sealed record CaseModel(double NoiseReductionDecibels, IReadOnlyDictionary<string, string> Slots);
