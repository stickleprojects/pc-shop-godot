using System;
using System.Collections.Generic;
using Godot;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Jobs;
using PcShop.Game.Display;

namespace PcShop.Game.Audio;

/// <summary>
/// Plays every sound the game makes (R16, R17): the POST beep codes and the cover's click. Whenever a cue would play it first writes
/// <c>[sound] id: caption</c> to the Godot log and records it in <see cref="Log"/>, whatever the audio state (no device, a muted
/// bus, zero volume), then shows the caption if the option is on, then hands the stream to the player. A test, or the audio check,
/// can therefore trust the log for what was played. The fan's whirr is not a cue: it is ambience that loops while the machine runs
/// (<see cref="SetFan"/>), on a player of its own so that a beep or the click never cuts it off, and it has no id, caption or log line.
/// </summary>
public partial class SoundPlayer : Node
{
    /// <summary>The click the locked cover makes.</summary>
    public const string ClickPath = "res://assets/sounds/click.wav";

    /// <summary>The tone the beep codes are made of.</summary>
    public const string BeepTonePath = "res://assets/sounds/beep_tone.wav";

    /// <summary>The fan's looping whirr.</summary>
    public const string FanPath = "res://assets/sounds/fan.wav";

    private readonly Dictionary<BeepKind, AudioStreamWav> _beeps = [];
    private AudioStream? _click;
    private ShopData? _data;
    private CaptionStrip? _strip;

    /// <summary>Every sound asked for so far.</summary>
    public SoundLog Log { get; } = new();

    /// <summary>The captions option; on in a fresh game, or as the project setting <see cref="Core.Audio.Captions.Setting"/> has it.</summary>
    public Captions Captions { get; } = new();

    /// <summary>The player the streams go to; a test lowers its volume to check the log does not depend on it.</summary>
    public AudioStreamPlayer Player { get; } = new() { Name = "Player" };

    /// <summary>
    /// The player of the fan's whirr, apart from <see cref="Player"/>. The sound player is pausable, so Godot pauses this player with the game: its
    /// <see cref="AudioStreamPlayer.Playing"/> is false while the game is paused (Esc) and true again when it resumes, with the power still on.
    /// </summary>
    public AudioStreamPlayer Fan { get; } = new() { Name = "Fan" };

    /// <summary>
    /// Makes the players its children from the start, so that they are freed with this node even if <see cref="Setup"/> never ran
    /// (a scene instantiated but never put in the tree): created but never parented, they were left behind as orphan nodes.
    /// </summary>
    public SoundPlayer()
    {
        AddChild(Player);
        AddChild(Fan);
    }

    /// <summary>The line last written to the log (<c>[sound] id: caption</c>), or empty before the first sound.</summary>
    public string LastLine { get; private set; } = string.Empty;

    /// <summary>The stream last handed to the player, or null before the first sound.</summary>
    public AudioStream? LastStream { get; private set; }

    /// <summary>Gives the player what it works with: the data (captions, beep codes) and where captions show; a null strip shows none.</summary>
    public void Setup(ShopData data, CaptionStrip? strip)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
        _strip = strip;
        if (ProjectSettings.HasSetting(Core.Audio.Captions.Setting))
        {
            Captions.Set((bool)ProjectSettings.GetSetting(Core.Audio.Captions.Setting));
        }

        _click = GD.Load<AudioStream>(ClickPath);
        Fan.Stream = FanStream();
        foreach (var kind in Enum.GetValues<BeepKind>())
        {
            _beeps[kind] = RenderBeep(data.Beeps.PatternFor(kind), data.Beeps.Timings);
        }
    }

    /// <summary>The stream of a beep code: <paramref name="pattern"/>'s long and short tones made of the beep tone, with the gaps of <paramref name="timings"/>.</summary>
    public static AudioStreamWav RenderBeep(string pattern, BeepTimings timings)
    {
        var tone = ToneStream();
        return Mono(BeepCode.Render(Pcm16.ToSamples(tone.Data), pattern, tone.MixRate, timings), tone.MixRate);
    }

    /// <summary>Starts the fan's whirr, or stops it. Asking for what it already does changes nothing, so the loop is never restarted. No caption, no log line.</summary>
    public void SetFan(bool whirring)
    {
        if (whirring == Fan.Playing)
        {
            return;
        }

        if (whirring)
        {
            Fan.Play();
        }
        else
        {
            Fan.Stop();
        }
    }

    /// <summary>
    /// Sets how loud the fan plays, in decibels relative to its sound file (<see cref="FanLevel"/>). Only the player's volume changes, so a playing
    /// whirr is never restarted.
    /// </summary>
    public void SetFanLevel(double decibels) => Fan.VolumeDb = (float)decibels;

    /// <summary>Plays the POST beep code <paramref name="kind"/>.</summary>
    public void PlayBeep(BeepKind kind) => Play(Data.CueFor(kind), _beeps[kind]);

    /// <summary>Plays the click.</summary>
    public void PlayClick() => Play(Data.CueFor(SoundIds.Click), _click!);

    /// <summary>Plays <paramref name="stream"/> as <paramref name="cue"/>: logged, captioned, then played.</summary>
    public void Play(SoundCue cue, AudioStream stream)
    {
        ArgumentNullException.ThrowIfNull(cue);
        ArgumentNullException.ThrowIfNull(stream);
        LastLine = Log.Record(cue, Time.GetTicksMsec() / FrameStats.MillisPerSecond);
        GD.Print(LastLine);
        if (Captions.Shown(cue) is { } caption)
        {
            _strip?.ShowCaption(caption);
        }

        LastStream = stream;
        Player.Stream = stream;
        Player.Play();
    }

    /// <summary>The samples of a beep stream, as they were handed to the player.</summary>
    public static short[] SamplesOf(AudioStreamWav stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return Pcm16.ToSamples(stream.Data);
    }

    private ShopData Data => _data ?? throw new InvalidOperationException("the sound player has not been set up");

    private static AudioStreamWav ToneStream()
    {
        var tone = GD.Load<AudioStreamWav>(BeepTonePath);
        return tone is { Format: AudioStreamWav.FormatEnum.Format16Bits, Stereo: false }
            ? tone
            : throw new InvalidOperationException($"'{BeepTonePath}' must import as mono 16-bit PCM (compress mode: disabled), not {tone.Format}, stereo {tone.Stereo}");
    }

    private static AudioStreamWav FanStream()
    {
        var whirr = GD.Load<AudioStreamWav>(FanPath);
        return whirr is { Format: AudioStreamWav.FormatEnum.Format16Bits, Stereo: false, LoopMode: AudioStreamWav.LoopModeEnum.Forward }
            ? whirr
            : throw new InvalidOperationException($"'{FanPath}' must import as mono 16-bit PCM (compress mode: disabled) with a forward loop, not {whirr.Format}, stereo {whirr.Stereo}, loop {whirr.LoopMode}");
    }

    private static AudioStreamWav Mono(short[] samples, int rate) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = rate,
        Stereo = false,
        Data = Pcm16.ToBytes(samples),
    };
}
