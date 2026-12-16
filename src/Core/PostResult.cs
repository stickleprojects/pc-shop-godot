namespace PcShop.Core;

/// <summary>Which beep code POST sounds (R5, R9). The patterns and tone lengths are data (data/first_job.json).</summary>
public enum BeepKind
{
    /// <summary>The video fault: 1 long, 2 short in the shipped data.</summary>
    VideoFault,

    /// <summary>A good boot: 1 short in the shipped data.</summary>
    GoodBoot,
}

/// <summary>What POST made of the machine.</summary>
/// <param name="Boots">True when the power-on checks pass and the machine goes on to show the POST screen.</param>
/// <param name="ShowsPicture">True when the monitor gets a picture. Today every fault that stops the picture also stops the boot, so the two agree.</param>
/// <param name="Beep">The code sounded: <see cref="BeepKind.GoodBoot"/> when it boots, else the fault's.</param>
public sealed record PostResult(bool Boots, bool ShowsPicture, BeepKind Beep);
