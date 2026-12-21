using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;

namespace PcShop.Core.Bios;

/// <summary>The power-on checks: the stages run in order, each asking its part, and a stage that does not pass stops the rest.</summary>
public static class PowerOnChecks
{
    /// <summary>The stages in the order they run.</summary>
    public static IReadOnlyList<PostStage> Stages { get; } = Enum.GetValues<PostStage>();

    /// <summary>
    /// Runs the stages in order. <paramref name="ask"/> gives each stage's answer (<see cref="Motherboard.AnswerAt"/> is the real one; a test gives
    /// its own to record the stages or fail one). The first stage that does not pass stops the run, and later stages are not asked.
    /// <paramref name="drives"/> are the chassis's hard disks: after a full run it starts from the first one it finds (a disk whose power lead or ribbon is off is not found, and the machine still
    /// starts, from the next disk or from none).
    /// </summary>
    public static PostResult Run(Func<PostStage, StageAnswer> ask, IReadOnlyList<HardDisk> drives)
    {
        ArgumentNullException.ThrowIfNull(ask);
        ArgumentNullException.ThrowIfNull(drives);
        var shows = false;
        foreach (var stage in Stages)
        {
            var answer = ask(stage);
            if (!answer.Passes)
            {
                return new PostResult(stage, false, stage == PostStage.Video ? BeepKind.VideoFault : null, null);
            }

            if (stage == PostStage.Video)
            {
                shows = answer.ShowsPicture;
            }
        }

        return new PostResult(null, shows, BeepKind.GoodBoot, drives.FirstOrDefault(drive => drive.IsFound));
    }
}
