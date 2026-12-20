using System;

namespace PcShop.Core.Audio;

/// <summary>The captions option (R16): whether the caption of a sound is shown. On in a fresh game, so R5 and R9 hold as written.</summary>
public sealed class Captions
{
    /// <summary>The project setting holding the option, switched in the pause menu.</summary>
    public const string Setting = "pc_shop/accessibility/captions";

    /// <summary>What a fresh game has.</summary>
    public const bool DefaultEnabled = true;

    /// <summary>Raised after <see cref="Enabled"/> changes.</summary>
    public event Action<bool>? Changed;

    /// <summary>True while captions are shown.</summary>
    public bool Enabled { get; private set; } = DefaultEnabled;

    /// <summary>Turns captions on or off.</summary>
    public void Set(bool enabled)
    {
        if (enabled == Enabled)
        {
            return;
        }

        Enabled = enabled;
        Changed?.Invoke(enabled);
    }

    /// <summary>What the caption strip shows for <paramref name="cue"/>: its caption as written, or null when captions are off. Logging is not affected.</summary>
    public string? Shown(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        return Enabled ? cue.Caption : null;
    }
}
