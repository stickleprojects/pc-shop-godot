using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace PcShop.Core.Tests;

public class ToneCheckTests
{
    private const int Rate = 8000;
    private const string Sequence =
        """{ "pattern": "-.", "timings": { "longMs": 400, "shortMs": 120, "gapMs": 80 }, "beepSound": "beep.video", "clickSound": "click", "leadSeconds": 0.5, "toleranceMs": 30 }""";
    private const int MillisPerSecond = 1000;
    private const int LeadMs = 200; // quiet before the beep, and between it and the click, as a recording has
    private const int TailMs = 100;
    private const short Loud = 9000;
    private const int ClickMs = 50; // the click file's own length
    private const int LongerClickMs = ClickMs * 3; // well beyond the tolerance
    private const int SilentMs = 2000;
    private const int ToneAmplitude = 20000;
    private static readonly short[] Tone = [ToneAmplitude, ToneAmplitude, -ToneAmplitude, -ToneAmplitude];
    private static readonly AudioSequence Fixture = AudioSequence.Parse(Sequence).Value;
    private static readonly short[] ClickSamples = Sound(ClickMs);

    private static short[] Silence(int milliseconds) => new short[milliseconds * Rate / MillisPerSecond];

    private static short[] Sound(int milliseconds) => [.. Enumerable.Repeat(Loud, milliseconds * Rate / MillisPerSecond)];

    private static short[] Recording(int clickMs, string? pattern = null)
    {
        var beep = BeepCode.Render(Tone, pattern ?? Fixture.Pattern, Rate, Fixture.Timings);
        return [.. Silence(LeadMs), .. beep, .. Silence(LeadMs), .. Sound(clickMs), .. Silence(TailMs)];
    }

    private static readonly string[] GoodLog = ["engine banner", "[sound] beep.video: Beep: 1 long, 1 short", "[sound] click: Click"];

    private static IReadOnlyList<string> Verify(short[] recording, IReadOnlyList<string>? log = null, short[]? click = null) =>
        ToneCheck.Verify(Fixture, new WavAudio(Rate, recording), new WavAudio(Rate, click ?? ClickSamples), log ?? GoodLog);

    [Fact]
    public void A_recording_of_the_sequence_with_its_log_passes()
    {
        Assert.Empty(Verify(Recording(ClickMs)));
    }

    [Fact]
    public void A_silent_recording_fails()
    {
        var problems = Verify(Silence(SilentMs));
        Assert.Contains(problems, p => p.Contains("heard 0 sound", StringComparison.Ordinal));
    }

    [Fact]
    public void A_missing_click_fails()
    {
        var beepOnly = Recording(0);
        Assert.Contains(Verify(beepOnly), p => p.Contains("heard 2 sound", StringComparison.Ordinal));
    }

    [Fact]
    public void A_tone_of_the_wrong_length_names_which()
    {
        var wrong = Recording(ClickMs, pattern: "..");
        Assert.Contains(Verify(wrong), p => p.StartsWith("tone 1 lasted", StringComparison.Ordinal));
    }

    [Fact]
    public void A_click_of_the_wrong_length_fails()
    {
        Assert.Contains(Verify(Recording(LongerClickMs)), p => p.StartsWith("the click lasted", StringComparison.Ordinal));
    }

    [Fact]
    public void A_click_file_with_no_sound_fails()
    {
        Assert.Contains(Verify(Recording(ClickMs), click: Silence(TailMs)), p => p.Contains("click file holds no sound", StringComparison.Ordinal));
    }

    [Fact]
    public void A_log_that_does_not_say_what_was_heard_fails()
    {
        Assert.Contains(Verify(Recording(ClickMs), ["[sound] click: Click"]), p => p.Contains("1 '[sound]' line", StringComparison.Ordinal));
        Assert.Contains(
            Verify(Recording(ClickMs), ["[sound] click: Click", "[sound] beep.video: Beep"]),
            p => p.StartsWith("log line 1 is", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_arguments_are_programming_errors()
    {
        var audio = new WavAudio(Rate, []);
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(null!, audio, audio, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, null!, audio, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, audio, null!, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, audio, audio, null!));
    }
}
