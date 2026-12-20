namespace PcShop.Core.Parts;

/// <summary>A fan, as its part's data describes it (<c>volumeDb</c>).</summary>
/// <param name="VolumeDecibels">How loud the fan is with the case's cover off, in decibels relative to the fan's sound file as it is.</param>
public sealed record FanModel(double VolumeDecibels)
{
    /// <summary>The kind of part that is a fan, as the part ids name it (<c>base/fan/f80</c>).</summary>
    public const string KindId = "fan";

    /// <summary>How loud no fan is, in decibels: Godot's floor for an audio bus, below which a sound cannot be heard.</summary>
    public const double SilentDecibels = -80;

    /// <summary>The fan a machine has when it has none (no power supply, or a supply with no fan): it makes no sound, with the cover off or on.</summary>
    public static FanModel None { get; } = new(SilentDecibels);
}
