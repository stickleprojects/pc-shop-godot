using System;
using System.Globalization;
using Godot;
using PcShop.Core;
using PcShop.Game;
using PcShop.Game.Audio;
using PcShop.Tools;

namespace PcShop.Tests.Support;

/// <summary>
/// Run by <c>make audio</c> (tools/tests/audio_test.sh) in its own Godot process with the real PulseAudio driver, never by a suite:
/// plays the fixed test sequence (tests/InEngine/Fixtures/audio_sequence.json: a beep code, then the click) through <see cref="SoundPlayer"/>
/// and quits. Each step waits on the audio, not only the game's clock (0010-flaky-tone-check): the lead counts only while the sound
/// server is taking the game's audio, and each sound's quiet starts when the player reports it has finished, so a sound the server
/// starts late is still played whole, with its quiet after it, before the next one. Each of those waits has a limit: past it, the driver
/// says what it waited for and how long, and exits non-zero. It has no bench, job or power-on. The fan's whirr plays from before the
/// lead to the end, under the sequence. With the user argument <c>--whirr</c> it plays only the whirr, for <see cref="WhirrCheck.Loops"/> loops, to
/// check it is steady. With <c>--silent</c> it plays nothing in either mode, for the self-test. It refuses
/// to run unless <c>PULSE_SERVER</c> names a private socket and the driver really is PulseAudio, so it cannot reach the default sink.
/// </summary>
public partial class AudioDriver : Node
{
    /// <summary>The user argument that makes the driver play nothing.</summary>
    public const string SilentArgument = "--silent";

    /// <summary>The user argument that makes the driver play only the whirr, for several loops.</summary>
    public const string WhirrArgument = "--whirr";

    private const string SequencePath = "res://Fixtures/audio_sequence.json";
    private const string PulseDriver = "PulseAudio";
    private const string PulseServerVariable = "PULSE_SERVER";
    private const string SocketPrefix = "unix:";
    private const int WrongSetupExitCode = 3;
    private const int BadSequenceExitCode = 4;
    private const int StalledExitCode = 5;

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
    private bool _silent;
    private bool _whirrOnly;
    private Step _step = Step.Lead;
    private double _waitSeconds;
    private AudioStreamWav? _beep;
    private bool _playing;
    private string _waitedFor = "";
    private double _limitSeconds;
    private ulong _waitStartMillis;

    /// <summary>Checks the setup is the private server's, reads the sequence and sets the sound player up.</summary>
    public override void _Ready()
    {
        var server = OS.GetEnvironment(PulseServerVariable);
        if (!server.StartsWith(SocketPrefix, StringComparison.Ordinal))
        {
            Refuse($"{PulseServerVariable} is '{server}': it must be the private server's socket, so nothing can reach the default sink", WrongSetupExitCode);
            return;
        }

        if (AudioServer.GetDriverName() != PulseDriver)
        {
            Refuse($"the audio driver is {AudioServer.GetDriverName()}, not {PulseDriver}: start Godot with --audio-driver {PulseDriver}", WrongSetupExitCode);
            return;
        }

        var parsed = AudioSequence.Parse(Godot.FileAccess.GetFileAsString(SequencePath));
        if (!parsed.IsValid)
        {
            Refuse($"{SequencePath}: {parsed.Error}", BadSequenceExitCode);
            return;
        }

        _sequence = parsed.Value;
        _silent = Array.IndexOf(OS.GetCmdlineUserArgs(), SilentArgument) >= 0;
        _whirrOnly = Array.IndexOf(OS.GetCmdlineUserArgs(), WhirrArgument) >= 0;
        _data = ShopLoader.Load();
        _sound = new SoundPlayer { Name = "SoundPlayer" };
        AddChild(_sound);
        _sound.Setup(_data, null);
        _sound.Player.Finished += OnSoundFinished;
        _beep = SoundPlayer.RenderBeep(_sequence.Pattern, _sequence.Timings);
        _waitSeconds = _sequence.LeadSeconds;
        if (!_silent && !_whirrOnly)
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
            Refuse(string.Create(CultureInfo.InvariantCulture, $"gave up after {WaitedSeconds:0.0} s waiting for {_waitedFor} (limit {_limitSeconds:0.0} s)"), StalledExitCode);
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
            case Step.Lead when _whirrOnly:
                _step = Step.Whirr;
                _waitSeconds = WhirrCheck.Loops * _sound!.Fan.Stream.GetLength();
                _sound.SetFan(!_silent);
                break;
            case Step.Whirr:
                _step = Step.Quiet;
                _sound!.SetFan(false);
                _waitSeconds = TailSeconds + AudioServer.GetOutputLatency();
                break;
            case Step.Lead:
                _step = Step.Beep;
                _waitSeconds = _beep!.GetLength() + TailSeconds;
                if (!_silent)
                {
                    _playing = true;
                    StartLimit($"the sound '{_sequence.BeepSound}' to finish", _beep.GetLength());
                    _sound!.Play(_data!.CueFor(_sequence.BeepSound), _beep);
                }

                break;
            case Step.Beep:
                _step = Step.Click;
                var click = GD.Load<AudioStream>(SoundPlayer.ClickPath);
                _waitSeconds = click.GetLength() + TailSeconds;
                if (!_silent)
                {
                    _playing = true;
                    StartLimit($"the sound '{_sequence.ClickSound}' to finish", click.GetLength());
                    _sound!.PlayClick();
                }

                break;
            default:
                _step = Step.Done;
                GetTree().Quit();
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

    private void Refuse(string why, int exitCode)
    {
        GD.PrintErr($"AudioDriver: {why}");
        GetTree().Quit(exitCode);
    }
}
