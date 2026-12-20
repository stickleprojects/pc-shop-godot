using PcShop.Core.Parts;
using PcShop.Domain.Bios;

namespace PcShop.Core.Bios;

/// <summary>Which beep code POST sounds (R5, R9). The patterns and tone lengths are data (data/first_job.json).</summary>
public enum BeepKind
{
    /// <summary>The video fault: 1 long, 2 short in the shipped data.</summary>
    VideoFault,

    /// <summary>A good boot: 1 short in the shipped data.</summary>
    GoodBoot,
}

/// <summary>What the power-on checks made of the machine.</summary>
/// <param name="StoppedAt">The stage a fatal fault stopped the checks at, or null after a full run.</param>
/// <param name="ShowsPicture">True when the monitor gets a picture: the video stage passed and its answer shows one.</param>
/// <param name="Beep">The code sounded: <see cref="BeepKind.GoodBoot"/> after a full run, the video fault's when the checks stop at video, else null: no earlier fault has a code yet.</param>
/// <param name="StartsFrom">The disk the machine starts from after a full run, else null.</param>
public sealed record PostResult(PostStage? StoppedAt, bool ShowsPicture, BeepKind? Beep, HardDisk? StartsFrom)
{
    /// <summary>True when the power-on checks pass and the machine goes on to show the POST screen.</summary>
    public bool Boots => StoppedAt is null;
}
