using System;

namespace PcShop.Core.Audio;

/// <summary>One sound the game is about to play: its id and the caption to show, free text from the data, as written (R16).</summary>
public sealed record SoundCue
{
    /// <summary>A cue; the id and the caption must both say something.</summary>
    public SoundCue(string id, string caption)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(caption);
        Id = id;
        Caption = caption;
    }

    /// <summary>The sound's id (<see cref="SoundIds"/>).</summary>
    public string Id { get; }

    /// <summary>The caption, exactly as the data has it.</summary>
    public string Caption { get; }
}
