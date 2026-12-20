using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Audio;
using PcShop.Tests.Support;
using PcShop.Tools;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Audio;

/// <summary>
/// The real audio path (AC22, R17): SoundPlayer, then Godot's PulseAudio driver, then a sound server, recorded and judged by the audio
/// judge. Run by <c>make audio</c> (tools/tests/audio_test.sh) only, which starts a private PulseAudio with one null sink and names it
/// in <c>PULSE_SERVER</c> and <c>AUDIO_TEST_SINK</c>; <c>make test</c> leaves the category out. Nothing is played unless the server is that
/// one, with that sink and no other, so nothing can reach the speakers.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Audio")]
public class AudioPathTest
{
    private const string PulseDriver = "PulseAudio";
    private const string ReportsFolder = "reports/audio";
    private const string ClickFile = "src/Game/assets/sounds/click.wav";
    private const string FanFile = "src/Game/assets/sounds/fan.wav";
    private const string StalledAtStart = "waiting for the sound server to take the game's audio";
    private const string StalledInBeep = "waiting for the sound 'beep.video' to finish";

    // parec asks for a short record latency. With PulseAudio's default record buffering the null sink runs at its 2 s maximum latency
    // and renders up to 2 s ahead; Godot's stream, joining part-way through, then waited for the sink's next wake-up before any of
    // its audio was played, and the game stopped mixing for over a second (0010-flaky-tone-check). Chosen, not derived: short enough
    // that the sink wakes often, long enough that parec, on a busy machine, keeps up.
    private const int RecordLatencyMillis = 20;

    // Chosen, not derived: how long parec or pactl may take, on a busy machine.
    private const int ToolLimitMillis = 10_000;

    // Chosen, not derived: the quiet waited before a recording starts. The tests share one Godot, so the end of the one before is still
    // in the sink's buffer, which holds up to 2 s; on CI's runner 10 ms of it reached the next recording.
    private const int DrainMillis = 2_500;

    private static string Sink => System.Environment.GetEnvironmentVariable("AUDIO_TEST_SINK") ?? string.Empty;

    [TestCase]
    public async Task The_sequence_is_heard_over_the_whirr_as_the_log_says()
    {
        TestClock.AssertNormal();
        var (driver, recording) = await Record("sequence", new AudioDriver());
        var result = ToneCheck.Check(driver.Sequence, recording, Wav(ClickFile), Wav(FanFile), driver.LogLines);
        if (result.Measured is { } levels)
        {
            GD.Print($"audio: whirr RMS {levels.WhirrRms:0.0}, beep RMS {levels.BeepRms:0.0}, beep over whirr {levels.BeepOverWhirrDecibels:0.0} dB");
        }

        AssertThat(string.Join('\n', result.Problems)).IsEqual(string.Empty);
        driver.Free();
    }

    [TestCase]
    public async Task The_whirr_alone_is_unbroken_and_steady()
    {
        TestClock.AssertNormal();
        var (driver, recording) = await Record("whirr", new AudioDriver { WhirrOnly = true });
        AssertThat(string.Join('\n', WhirrCheck.Check(recording, Wav(FanFile)).Problems)).IsEqual(string.Empty);
        driver.Free();
    }

    [TestCase]
    public async Task A_run_that_plays_nothing_fails_the_tone_check()
    {
        TestClock.AssertNormal();
        var (driver, recording) = await Record("silent", new AudioDriver { Silent = true });
        AssertThat(ToneCheck.Check(driver.Sequence, recording, Wav(ClickFile), Wav(FanFile), driver.LogLines).Problems.Count).IsGreater(0);
        driver.Free();
    }

    [TestCase]
    public async Task A_run_that_plays_nothing_fails_the_whirr_check()
    {
        TestClock.AssertNormal();
        var (driver, recording) = await Record("silent_whirr", new AudioDriver { Silent = true, WhirrOnly = true });
        AssertThat(WhirrCheck.Check(recording, Wav(FanFile)).Problems.Count).IsGreater(0);
        driver.Free();
    }

    [TestCase]
    public async Task A_sound_server_that_takes_no_audio_is_given_up_on_before_the_first_sound()
    {
        TestClock.AssertNormal();
        RequirePrivateServer();
        try
        {
            Run("pactl", "suspend-sink", Sink, "1");
            var driver = new AudioDriver();
            await Play(driver);
            AssertThat(driver.Failure ?? string.Empty).Contains(StalledAtStart);
            driver.Free();
        }
        finally
        {
            Run("pactl", "suspend-sink", Sink, "0");
        }
    }

    [TestCase]
    public async Task A_sound_server_that_stops_during_the_beep_is_given_up_on()
    {
        TestClock.AssertNormal();
        RequirePrivateServer();
        try
        {
            var driver = new AudioDriver();
            driver.BeepStarted += () => Run("pactl", "suspend-sink", Sink, "1");
            await Play(driver);
            AssertThat(driver.Failure ?? string.Empty).Contains(StalledInBeep);
            driver.Free();
        }
        finally
        {
            Run("pactl", "suspend-sink", Sink, "0");
        }
    }

    private static void RequirePrivateServer()
    {
        AssertThat(AudioServer.GetDriverName()).OverrideFailureMessage("run this suite with make audio").IsEqual(PulseDriver);
        AssertThat(System.Environment.GetEnvironmentVariable("PULSE_SERVER") ?? string.Empty)
            .OverrideFailureMessage("PULSE_SERVER must name the private server's socket").StartsWith("unix:");
        var sinks = Run("pactl", "list", "short", "sinks").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        AssertThat(sinks.Length).OverrideFailureMessage("the server must have the null sink and no other").IsEqual(1);
        AssertThat(sinks[0].Split('\t')[1]).IsEqual(Sink);
    }

    // Records the null sink's monitor while the driver plays. The driver is left in the caller's hands, off the tree.
    private static async Task<(AudioDriver Driver, WavAudio Recording)> Record(string name, AudioDriver driver)
    {
        RequirePrivateServer();
        Directory.CreateDirectory(RepoFiles.At(ReportsFolder));
        var path = RepoFiles.At($"{ReportsFolder}/{name}.wav");
        await Task.Delay(DrainMillis);
        using var parec = Process.Start("parec", ["-d", Sink + ".monitor", $"--latency-msec={RecordLatencyMillis}", "--file-format=wav", "--format=s16le", "--rate=44100", "--channels=1", path]);
        try
        {
            var clock = Stopwatch.StartNew();
            while (Run("pactl", "list", "short", "source-outputs").Length == 0)
            {
                AssertThat(clock.ElapsedMilliseconds < ToolLimitMillis && !parec.HasExited).OverrideFailureMessage("parec did not start recording").IsTrue();
                await Task.Delay((int)Wait.PollMillis);
            }

            await Play(driver);
            AssertThat(driver.Failure ?? string.Empty).IsEqual(string.Empty);
        }
        finally
        {
            // An interrupt, not a kill: parec then writes the recording's length into its header.
            Run("kill", "-INT", parec.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!parec.WaitForExit(ToolLimitMillis))
            {
                parec.Kill();
            }
        }

        var recording = WavFile.Parse(File.ReadAllBytes(path));
        AssertThat(recording.Error ?? string.Empty).IsEqual(string.Empty);
        return (driver, recording.Value);
    }

    // Puts the driver in the tree, lets it play to its end, and takes it out again.
    private static async Task Play(AudioDriver driver)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Root.AddChild(driver);
        while (!driver.Done)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        tree.Root.RemoveChild(driver);
    }

    private static WavAudio Wav(string file) => WavFile.Parse(File.ReadAllBytes(RepoFiles.At(file))).Value;

    private static string Run(string tool, params string[] arguments)
    {
        var start = new ProcessStartInfo(tool, arguments) { RedirectStandardOutput = true };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(ToolLimitMillis);
        AssertThat(process.ExitCode).OverrideFailureMessage($"{tool} {string.Join(' ', arguments)} failed").IsEqual(0);
        return output;
    }
}
