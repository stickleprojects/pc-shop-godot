namespace PcShop.Domain.Bios;

/// <summary>All that the power-on checks see of a part at one stage: the part answers, and the machine only orders the stages.</summary>
/// <param name="Passes">True when the checks may go on to the next stage.</param>
/// <param name="ShowsPicture">True when the monitor gets a picture. It is read at the video stage.</param>
public sealed record StageAnswer(bool Passes, bool ShowsPicture)
{
    /// <summary>A part with nothing wrong: the checks go on and the picture shows.</summary>
    public static StageAnswer Healthy { get; } = new(true, true);

    /// <summary>A part that is missing or dead: the checks stop and there is no picture.</summary>
    public static StageAnswer Dead { get; } = new(false, false);
}
