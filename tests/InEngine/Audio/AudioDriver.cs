using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using PcShop.Core;
using PcShop.Core.Audio;
using PcShop.Core.Jobs;
using PcShop.Game;
using PcShop.Game.Audio;
using PcShop.Tools;

namespace PcShop.Tests.Audio;

/// <summary>
/// Added to the tree by <see cref="AudioPathTest"/> under the real PulseAudio driver (<c>make audio</c>): plays the fixed test
/// sequence (tests/InEngine/Audio/audio_sequence.json: a beep code, then the click) through <see cref="SoundPlayer"/> and says when it
/// is done. Each step waits on the audio, not only the game's clock (0010-flaky-tone-check): the lead counts only while the sound
/// server is taking the game's audio, and each sound's quiet starts when the player reports it has finished, so a sound the server
/// starts late is still played whole, with its quiet after it, before the next one. Each of those waits has a limit: past it,
/// <see cref="Failure"/> says what was waited for and how long. It has no bench, job or power-on. The fan's whirr plays from before
/// the lead to the end, under the sequence; with <see cref="WhirrOnly"/> it plays only the whirr, for <see cref="WhirrCheck.Loops"/>
/// loops, to check it is steady; with <see cref="Silent"/> it plays nothing in either mode, for the check's own self-test.
/// </summary>
public partial class AudioDriver : Node
{
    private const string SequencePath = "res://Audio/audio_sequence.json";

    // Chosen, not derived: quiet kept after each sound has finished, so the recording ends after the last of it has been played out.
    private const double TailSeconds = 0.5;

    // Chosen, not derived: a mix this overdue means the sound server has stopped taking the game's audio (at start-up it was
    // over a second, 0010-flaky-tone-check); a mix on time is at most a few milliseconds late.
    private const double StalledMixSeconds = 0.1;

    // Chosen, not derived: how much longer than its own length a wait on the sound server may take before the driver gives up. The
    // latest start measured was about 2 s (0010-flaky-tone-check), so this is more than twice that.
    private const double LateStartMarginSeconds = 5;

    private enum Step
    {
        Lead,
        Whirr,
        Beep,
        Click,
        Quiet,
        Done,
    }

    private SoundPlayer? _sound;
    private AudioSequence? _sequence;
    private ShopData? _data;
    private Step _step = Step.Lead;
    private double _waitSeconds;
    private AudioStreamWav? _beep;
    private bool _playing;
    private string _waitedFor = "";
    private double _limitSeconds;
    private ulong _waitStartMillis;

    /// <summary>Raised as the beep code starts to play.</summary>
    public event Action? BeepStarted;

    /// <summary>Plays nothing.</summary>
    public bool Silent { get; init; }

    /// <summary>Plays only the whirr.</summary>
    public bool WhirrOnly { get; init; }

    /// <summary>True once the sequence has been played, or given up on.</summary>
    public bool Done => _step == Step.Done;

    /// <summary>Why the driver gave up, or null.</summary>
    public string? Failure { get; private set; }

    /// <summary>The sound log's lines, as the game writes them.</summary>
    public IReadOnlyList<string> LogLines => _sound!.Log.Entries.Select(entry => SoundLog.Line(entry.Cue)).ToList();

    /// <summary>The sequence being played.</summary>
    public AudioSequence Sequence => _sequence!;

    /// <summary>Reads the sequence and sets the sound player up.</summary>
    public override void _Ready()
    {
        var parsed = AudioSequence.Parse(Godot.FileAccess.GetFileAsString(SequencePath));
        _sequence = parsed.IsValid ? parsed.Value : throw new InvalidOperationException($"{SequencePath}: {parsed.Error}");
        _data = ShopLoader.Load();
        _sound = new SoundPlayer { Name = "SoundPlayer" };
        AddChild(_sound);
        _sound.Setup(_data, null);
        _sound.Player.Finished += OnSoundFinished;
        _beep = SoundPlayer.RenderBeep(_sequence.Pattern, _sequence.Timings);
        _waitSeconds = _sequence.LeadSeconds;
        if (!Silent && !WhirrOnly)
        {
            _sound.SetFan(true);
        }

        StartLimit("the sound server to take the game's audio without a stall", _sequence.LeadSeconds);
    }

    /// <summary>Plays the sequence a step at a time, each after the last sound has finished and its quiet has passed, then quits.</summary>
    public override void _Process(double delta)
    {
        if (_sequence is null || _step == Step.Done)
        {
            return;
        }

        if ((_playing || _step == Step.Lead) && WaitedSeconds > _limitSeconds)
        {
            _step = Step.Done;
            Failure = string.Create(CultureInfo.InvariantCulture, $"gave up after {WaitedSeconds:0.0} s waiting for {_waitedFor} (limit {_limitSeconds:0.0} s)");
            return;
        }

        if (_playing)
        {
            return;
        }

        if (_step == Step.Lead && AudioServer.GetTimeToNextMix() < -StalledMixSeconds)
        {
            // The sound server is not taking the game's audio yet: the lead starts again once it is.
            _waitSeconds = _sequence.LeadSeconds;
            return;
        }

        _waitSeconds -= delta;
        if (_waitSeconds > 0)
        {
            return;
        }

        switch (_step)
        {
            case Step.Lead when WhirrOnly:
                _step = Step.Whirr;
                _waitSeconds = WhirrCheck.Loops * _sound!.Fan.Stream.GetLength();
                _sound.SetFan(!Silent);
                break;
            case Step.Whirr:
                _step = Step.Quiet;
                _sound!.SetFan(false);
                _waitSeconds = TailSeconds + AudioServer.GetOutputLatency();
                break;
            case Step.Lead:
                _step = Step.Beep;
                _waitSeconds = _beep!.GetLength() + TailSeconds;
                if (!Silent)
                {
                    _playing = true;
                    StartLimit($"the sound '{_sequence.BeepSound}' to finish", _beep.GetLength());
                    _sound!.Play(_data!.CueFor(_sequence.BeepSound), _beep);
                    BeepStarted?.Invoke();
                }

                break;
            case Step.Beep:
                _step = Step.Click;
                var click = GD.Load<AudioStream>(SoundPlayer.ClickPath);
                _waitSeconds = click.GetLength() + TailSeconds;
                if (!Silent)
                {
                    _playing = true;
                    StartLimit($"the sound '{_sequence.ClickSound}' to finish", click.GetLength());
                    _sound!.PlayClick();
                }

                break;
            default:
                _step = Step.Done;
                break;
        }
    }

    // The player has played the sound out: its quiet starts now, and lasts until what the game has handed the sound server has been
    // heard too (the server's latency), so the recording holds all of it.
    private void OnSoundFinished()
    {
        _playing = false;
        _waitSeconds = TailSeconds + AudioServer.GetOutputLatency();
    }

    // Real time, not the sum of the frames' deltas: Godot caps a slow frame's delta, so the sum falls behind the clock.
    private double WaitedSeconds => (Time.GetTicksMsec() - _waitStartMillis) / FrameStats.MillisPerSecond;

    private void StartLimit(string waitedFor, double ownSeconds)
    {
        _waitedFor = waitedFor;
        _limitSeconds = ownSeconds + LateStartMarginSeconds;
        _waitStartMillis = Time.GetTicksMsec();
    }
}
