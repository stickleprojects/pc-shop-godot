using System;
using Godot;
using PcShop.Core;
using PcShop.Game;

namespace PcShop.Tests;

/// <summary>
/// Run by <c>make audio</c> (tools/tests/audio_test.sh) in its own Godot process with the real PulseAudio driver, never by a suite:
/// plays the fixed test sequence (tests/Game/Fixtures/audio_sequence.json: a beep code, then the click) through <see cref="SoundPlayer"/>
/// and quits. It has no bench, job or power-on. With the user argument <c>--silent</c> it plays nothing, for the self-test. It refuses
/// to run unless <c>PULSE_SERVER</c> names a private socket and the driver really is PulseAudio, so it cannot reach the default sink.
/// </summary>
public partial class AudioDriver : Node
{
    /// <summary>The user argument that makes the driver play nothing.</summary>
    public const string SilentArgument = "--silent";

    private const string SequencePath = "res://tests/Game/Fixtures/audio_sequence.json";
    private const string PulseDriver = "PulseAudio";
    private const string PulseServerVariable = "PULSE_SERVER";
    private const string SocketPrefix = "unix:";
    private const int WrongSetupExitCode = 3;
    private const int BadSequenceExitCode = 4;

    // Chosen, not derived: quiet kept after each sound, so the recording ends after the last of it has been played out.
    private const double TailSeconds = 0.5;

    private enum Step
    {
        Lead,
        Beep,
        Click,
        Done,
    }

    private SoundPlayer? _sound;
    private AudioSequence? _sequence;
    private ShopData? _data;
    private bool _silent;
    private Step _step = Step.Lead;
    private double _waitSeconds;
    private AudioStreamWav? _beep;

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
        _data = ShopLoader.Load();
        _sound = new SoundPlayer { Name = "SoundPlayer" };
        AddChild(_sound);
        _sound.Setup(_data, null);
        _beep = SoundPlayer.RenderBeep(_sequence.Pattern, _sequence.Timings);
        _waitSeconds = _sequence.LeadSeconds;
    }

    /// <summary>Plays the sequence a step at a time on the game's clock, then quits.</summary>
    public override void _Process(double delta)
    {
        if (_sequence is null || _step == Step.Done)
        {
            return;
        }

        _waitSeconds -= delta;
        if (_waitSeconds > 0)
        {
            return;
        }

        switch (_step)
        {
            case Step.Lead:
                _step = Step.Beep;
                _waitSeconds = _beep!.GetLength() + TailSeconds;
                if (!_silent)
                {
                    _sound!.Play(_data!.CueFor(_sequence.BeepSound), _beep);
                }

                break;
            case Step.Beep:
                _step = Step.Click;
                var click = GD.Load<AudioStream>(SoundPlayer.ClickPath);
                _waitSeconds = click.GetLength() + TailSeconds;
                if (!_silent)
                {
                    _sound!.PlayClick();
                }

                break;
            default:
                _step = Step.Done;
                GetTree().Quit();
                break;
        }
    }

    private void Refuse(string why, int exitCode)
    {
        GD.PrintErr($"AudioDriver: {why}");
        GetTree().Quit(exitCode);
    }
}
