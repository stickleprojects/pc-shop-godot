namespace PcShop.Core;

/// <summary>A kind of fan, as the data describes it (<c>fanModels</c>).</summary>
/// <param name="VolumeDecibels">How loud the fan is with the case's cover off, in decibels relative to the fan's sound file as it is.</param>
public sealed record FanModel(double VolumeDecibels);
