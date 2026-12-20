using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Audio;
using PcShop.Core;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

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
    private const int Alternation = 2; // the whirr alternates up and down every sample
    private const int Halves = 2;
    private const short WhirrAmplitude = 200; // below the tones' and the click's levels, above silence: its RMS and its peak are both this
    private const short LoudWhirrAmplitude = 6000; // too close to the tones' level for them to be counted over it
    private const int LoudBlipMs = 100;
    private const int ShortQuietMs = 20; // too short to hold the whirr once the guard is taken off each side
    private const short LoudBlip = 2000; // louder than the whirr, quieter than the click
    private const short QuietWhirrAmplitude = 100; // half the file's: 6 dB under it, beyond the level tolerance
    private static short[] WhirrFile(short amplitude = WhirrAmplitude) => [.. Enumerable.Range(0, Rate).Select(i => (short)(i % Alternation == 0 ? amplitude : -amplitude))];

    private static short[] Silence(int milliseconds) => new short[milliseconds * Rate / MillisPerSecond];

    private static short[] Sound(int milliseconds) => [.. Enumerable.Repeat(Loud, milliseconds * Rate / MillisPerSecond)];

    private static short[] Recording(int clickMs, string? pattern = null)
    {
        var beep = BeepCode.Render(Tone, pattern ?? Fixture.Pattern, Rate, Fixture.Timings);
        return [.. Silence(LeadMs), .. beep, .. Silence(LeadMs), .. Sound(clickMs), .. Silence(TailMs)];
    }

    private static readonly string[] GoodLog = ["engine banner", "[sound] beep.video: Beep: 1 long, 1 short", "[sound] click: Click"];

    // The recording with the whirr under all of it, as the game plays it.
    private static short[] Whirred(short[] recording, short amplitude = WhirrAmplitude) =>
        [.. recording.Select((sample, i) => (short)Math.Clamp(sample + (i % Alternation == 0 ? amplitude : -amplitude), short.MinValue, short.MaxValue))];

    private static ToneCheck.Result Check(short[] recording, IReadOnlyList<string>? log = null, short[]? click = null, short whirr = WhirrAmplitude) =>
        ToneCheck.Check(Fixture, new WavAudio(Rate, recording), new WavAudio(Rate, click ?? ClickSamples), new WavAudio(Rate, WhirrFile(whirr)), log ?? GoodLog);

    private static IReadOnlyList<string> Verify(short[] recording, IReadOnlyList<string>? log = null, short[]? click = null, short whirr = WhirrAmplitude) =>
        Check(recording, log, click, whirr).Problems;

    [Fact]
    public void A_recording_of_the_sequence_with_its_log_passes()
    {
        Assert.Empty(Verify(Whirred(Recording(ClickMs))));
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
        Assert.Contains(Verify(Whirred(beepOnly)), p => p.Contains("heard 2 sound", StringComparison.Ordinal));
    }

    [Fact]
    public void A_tone_of_the_wrong_length_names_which()
    {
        var wrong = Recording(ClickMs, pattern: "..");
        Assert.Contains(Verify(Whirred(wrong)), p => p.StartsWith("tone 1 lasted", StringComparison.Ordinal));
    }

    [Fact]
    public void A_click_of_the_wrong_length_fails()
    {
        Assert.Contains(Verify(Whirred(Recording(LongerClickMs))), p => p.StartsWith("the click lasted", StringComparison.Ordinal));
    }

    [Fact]
    public void A_click_file_with_no_sound_fails()
    {
        Assert.Contains(Verify(Whirred(Recording(ClickMs)), click: Silence(TailMs)), p => p.Contains("click file holds no sound", StringComparison.Ordinal));
    }

    [Fact]
    public void A_log_that_does_not_say_what_was_heard_fails()
    {
        Assert.Contains(Verify(Whirred(Recording(ClickMs)), ["[sound] click: Click"]), p => p.Contains("1 '[sound]' line", StringComparison.Ordinal));
        Assert.Contains(
            Verify(Whirred(Recording(ClickMs)), ["[sound] click: Click", "[sound] beep.video: Beep"]),
            p => p.StartsWith("log line 1 is", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_arguments_are_programming_errors()
    {
        var audio = new WavAudio(Rate, []);
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(null!, audio, audio, audio, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, null!, audio, audio, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, audio, null!, audio, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, audio, audio, null!, []));
        Assert.Throws<ArgumentNullException>(() => ToneCheck.Verify(Fixture, audio, audio, audio, null!));
    }

    [Fact]
    public void The_levels_are_reported_for_a_passing_recording()
    {
        var levels = Check(Whirred(Recording(ClickMs))).Measured!;
        Assert.Equal(WhirrAmplitude, levels.WhirrRms, TestValues.Precision);
        Assert.True(levels.BeepOverWhirrDecibels > ToneCheck.BeepOverWhirrDecibels);
        Assert.Equal(Loudness.Decibels(levels.BeepRms, levels.WhirrRms), levels.BeepOverWhirrDecibels, TestValues.Precision);
    }

    [Fact]
    public void A_recording_without_the_whirr_fails()
    {
        Assert.Contains(Verify(Recording(ClickMs)), p => p.Contains("the whirr is missing", StringComparison.Ordinal));
    }

    [Fact]
    public void Something_louder_than_the_whirr_between_the_sounds_fails()
    {
        var blip = Whirred(Recording(ClickMs)).ToList();
        var between = (LeadMs + Fixture.Timings.LongMs + Fixture.Timings.GapMs + Fixture.Timings.ShortMs + (LeadMs / Halves)) * Rate / MillisPerSecond;
        for (var i = 0; i < LoudBlipMs * Rate / MillisPerSecond; i++)
        {
            blip[between + i] = LoudBlip;
        }

        Assert.NotEmpty(Verify([.. blip]));
    }

    [Fact]
    public void A_whirr_quieter_than_its_file_fails_the_level_check_on_its_own()
    {
        var recording = Whirred(Recording(ClickMs), QuietWhirrAmplitude);
        Assert.Contains(Verify(recording), p => p.Contains("from the whirr's", StringComparison.Ordinal));
    }

    [Fact]
    public void A_whirr_too_close_to_the_beeps_level_fails()
    {
        var problems = Verify(Whirred(Recording(ClickMs), LoudWhirrAmplitude), whirr: LoudWhirrAmplitude);
        Assert.Contains(problems, p => p.Contains("dB over the whirr", StringComparison.Ordinal));
    }

    [Fact]
    public void A_recording_with_a_missing_tone_fails_with_the_whirr_under_it()
    {
        Assert.NotEmpty(Verify(Whirred([.. Silence(LeadMs), .. BeepCode.Render(Tone, ".", Rate, Fixture.Timings), .. Silence(LeadMs), .. Sound(ClickMs), .. Silence(TailMs)])));
    }

    [Fact]
    public void A_recording_with_no_quiet_between_the_sounds_cannot_show_the_whirr()
    {
        var beep = BeepCode.Render(Tone, Fixture.Pattern, Rate, Fixture.Timings);
        var packed = Whirred([.. beep, .. Silence(ShortQuietMs), .. Sound(ClickMs)]);
        Assert.Contains(Verify(packed), p => p.Contains("no quiet between the sounds", StringComparison.Ordinal));
    }
}
