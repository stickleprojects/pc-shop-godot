namespace PcShop.Core.Parts;

/// <summary>A fan, as its part's data describes it (<c>volumeDb</c>).</summary>
/// <param name="VolumeDecibels">How loud the fan is with the case's cover off, in decibels relative to the fan's sound file as it is.</param>
public sealed record FanModel(double VolumeDecibels)
{
    /// <summary>The kind of part that is a fan, as the part ids name it (<c>base/fan/f80</c>).</summary>
    public const string KindId = "fan";
}
