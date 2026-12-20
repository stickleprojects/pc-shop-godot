using System;
using System.Collections.Generic;
using PcShop.Core.Bios;

namespace PcShop.Core.Audio;

/// <summary>
/// Every sound the game can ask for, by id (R16). The ids are the keys of <c>sounds</c> in data/first_job.json, whose captions
/// <see cref="ShopData"/> requires for each; a sound added here without a caption in the data makes parsing fail.
/// </summary>
public static class SoundIds
{
    /// <summary>The cover's click when a drag is refused because a screw is in.</summary>
    public const string Click = "click";

    /// <summary>The video fault's beep code.</summary>
    public const string BeepVideo = "beep.video";

    /// <summary>The good boot's beep.</summary>
    public const string BeepGood = "beep.ok";

    /// <summary>Every id above, for tests and the data check to walk.</summary>
    public static IReadOnlyList<string> All { get; } = [Click, BeepVideo, BeepGood];

    /// <summary>The sound id of a POST beep code.</summary>
    public static string For(BeepKind kind) => kind switch
    {
        BeepKind.VideoFault => BeepVideo,
        BeepKind.GoodBoot => BeepGood,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "a beep code without a sound id"),
    };
}
