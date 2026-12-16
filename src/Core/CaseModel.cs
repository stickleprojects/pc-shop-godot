namespace PcShop.Core;

/// <summary>A kind of case, as the data describes it (<c>caseModels</c>).</summary>
/// <param name="NoiseReductionDecibels">How many decibels quieter the fan is with the cover on than with it off.</param>
public sealed record CaseModel(double NoiseReductionDecibels);
