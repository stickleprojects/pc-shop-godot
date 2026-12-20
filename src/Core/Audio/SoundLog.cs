using System;
using System.Collections.Generic;

namespace PcShop.Core.Audio;

/// <summary>One logged sound and when it would have played.</summary>
/// <param name="Cue">The sound.</param>
/// <param name="AtSeconds">Seconds on the game's clock.</param>
public sealed record SoundLogEntry(SoundCue Cue, double AtSeconds);

/// <summary>
/// The record of every sound the game would play (R17), written whatever the audio state, so tests of gameplay sounds
/// trust it instead of audio output. It holds an entry only for a sound that was asked for.
/// </summary>
public sealed class SoundLog
{
    private readonly List<SoundLogEntry> _entries = [];

    /// <summary>The prefix of every log line, which tests and tools look for.</summary>
    public const string LinePrefix = "[sound]";

    /// <summary>Every sound asked for so far, in order.</summary>
    public IReadOnlyList<SoundLogEntry> Entries => _entries;

    /// <summary>The line the game writes to the Godot log for a cue: <c>[sound] id: caption</c>.</summary>
    public static string Line(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        return $"{LinePrefix} {cue.Id}: {cue.Caption}";
    }

    /// <summary>Records that <paramref name="cue"/> was asked for at <paramref name="atSeconds"/>, and returns the log line to write.</summary>
    public string Record(SoundCue cue, double atSeconds)
    {
        var line = Line(cue);
        _entries.Add(new SoundLogEntry(cue, atSeconds));
        return line;
    }
}
