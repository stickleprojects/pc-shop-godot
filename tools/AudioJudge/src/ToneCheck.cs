using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PcShop.Core;
using PcShop.Core.Audio;

namespace PcShop.Tools;

/// <summary>
/// What the audio check decides (AC22): whether a recording of the audio test holds the fixture's tones, in order and with their lengths, then the click,
/// and whether the game's <c>[sound]</c> log lines say the same. The tool only reads the files and prints these findings.
/// </summary>
public static class ToneCheck
{
    /// <summary>What <see cref="ToneCheck.Check"/> measured, for the report: how loud the whirr and the beep were in the recording.</summary>
    /// <param name="WhirrRms">The RMS of the quiet between the sounds, which holds only the whirr.</param>
    /// <param name="BeepRms">The RMS of the beep's tones (the whirr under them included).</param>
    /// <param name="BeepOverWhirrDecibels">How far the beep's RMS is above the whirr's.</param>
    public sealed record Levels(double WhirrRms, double BeepRms, double BeepOverWhirrDecibels);

    /// <summary>What <see cref="Check"/> found.</summary>
    /// <param name="Problems">What is wrong, none when the recording passes.</param>
    /// <param name="Measured">The levels, or null when the recording held too little to measure them.</param>
    public sealed record Result(IReadOnlyList<string> Problems, Levels? Measured);

    /// <summary>
    /// How much louder than the whirr the beep must be, in decibels, so that its long and short tones can be heard and counted over it.
    /// Chosen, not derived: the whirr is made about 15 dB under the beep (tools/make_fan.py; Kieron chose a whirr he can hear at ordinary volume), so this leaves about 3 dB for a recording that is a little off,
    /// and a whirr that grows 3 dB too loud fails.
    /// </summary>
    public const double BeepOverWhirrDecibels = 12;

    /// <summary>
    /// How far above the whirr's own peak a sound must reach to be counted as a tone or the click, in decibels: the whirr itself is never
    /// taken for a sound. Chosen, not derived: under the 15 dB the beep clears the whirr by, and enough to keep the whirr's peaks out after the mixing.
    /// </summary>
    public const double WhirrHeadroomDecibels = 3;

    /// <summary>
    /// How far the quiet between the sounds may be from the whirr's own level, in decibels: a recording with no whirr (minus infinity), or with
    /// something louder than the whirr between the sounds, is further. Chosen, not derived: the whirr's loudness in a short window varies by about a decibel.
    /// </summary>
    public const double WhirrLevelToleranceDecibels = 3;

    // Chosen, not derived: kept off each side of a sound when listening to the quiet between sounds, so a tone's tail or a latency edge is not counted as quiet.
    private const double QuietGuardSeconds = 0.05;

    /// <summary>The problems found, none when the recording passes; <see cref="Check"/> gives the levels as well.</summary>
    public static IReadOnlyList<string> Verify(AudioSequence sequence, WavAudio recording, WavAudio click, WavAudio whirr, IReadOnlyList<string> logLines) =>
        Check(sequence, recording, click, whirr, logLines).Problems;

    /// <summary>
    /// The problems found and the levels measured. The sounds are looked for above the whirr's own peak (plus <see cref="WhirrHeadroomDecibels"/>):
    /// the first tones of <paramref name="recording"/> must be the sequence's pattern (each within its tolerance of the length the fixture gives it),
    /// what follows must be the click, as long as <paramref name="click"/> is at that level (within the same tolerance), and <paramref name="logLines"/>
    /// must hold exactly the beep's <c>[sound]</c> line and then the click's. The quiet between the sounds must be the whirr, at the level of the
    /// <paramref name="whirr"/> file (within <see cref="WhirrLevelToleranceDecibels"/>), and the beep must be at least
    /// <see cref="BeepOverWhirrDecibels"/> louder than it.
    /// </summary>
    public static Result Check(AudioSequence sequence, WavAudio recording, WavAudio click, WavAudio whirr, IReadOnlyList<string> logLines)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(recording);
        ArgumentNullException.ThrowIfNull(click);
        ArgumentNullException.ThrowIfNull(whirr);
        ArgumentNullException.ThrowIfNull(logLines);
        var problems = new List<string>();
        var silence = Math.Max(ToneEnvelope.DefaultSilenceLevel, (int)Math.Min(short.MaxValue, Math.Ceiling(Loudness.Peak(whirr.Samples) * Loudness.Ratio(WhirrHeadroomDecibels))));
        var runs = ToneEnvelope.Measure(recording.Samples, recording.SampleRate, silence);
        CheckTones(sequence, runs, Span(ToneEnvelope.Measure(click.Samples, click.SampleRate, silence)), problems);
        var measured = runs.Count > sequence.Pattern.Length ? CheckWhirr(sequence, runs, recording, Loudness.Rms(whirr.Samples), problems) : null;
        CheckLog(sequence, logLines, problems);
        return new Result(problems, measured);
    }

    // The whole of a sound that may fall apart into several runs, as one: from its first start to its last end.
    private static ToneRun? Span(IReadOnlyList<ToneRun> runs) =>
        runs.Count == 0 ? null : new ToneRun(runs[0].StartSeconds, runs[^1].StartSeconds + runs[^1].Seconds - runs[0].StartSeconds);

    private static void CheckTones(AudioSequence sequence, IReadOnlyList<ToneRun> runs, ToneRun? clickSpan, List<string> problems)
    {
        var tolerance = sequence.ToleranceMs / FrameStats.MillisPerSecond;
        var tones = sequence.Pattern.Length;
        if (runs.Count <= tones)
        {
            problems.Add($"heard {runs.Count} sound(s), wanted the beep's {tones} tone(s) and then the click");
            return;
        }

        for (var i = 0; i < tones; i++)
        {
            var wanted = (sequence.Pattern[i] == BeepCode.LongSymbol ? sequence.Timings.LongMs : sequence.Timings.ShortMs) / FrameStats.MillisPerSecond;
            if (Math.Abs(runs[i].Seconds - wanted) > tolerance)
            {
                problems.Add(string.Create(CultureInfo.InvariantCulture, $"tone {i + 1} lasted {runs[i].Seconds:0.000} s, wanted {wanted:0.000} s (within {tolerance:0.000} s)"));
            }
        }

        var heard = Span(runs.Skip(tones).ToList())!;
        if (clickSpan is null)
        {
            problems.Add("the click file holds no sound to look for");
        }
        else if (Math.Abs(heard.Seconds - clickSpan.Seconds) > tolerance)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"the click lasted {heard.Seconds:0.000} s, wanted {clickSpan.Seconds:0.000} s (within {tolerance:0.000} s)"));
        }
    }

    // The quiet between the tones, and between the last tone and the click, holds only the whirr: its level must be the whirr file's, and the beep clear of it.
    private static Levels? CheckWhirr(AudioSequence sequence, IReadOnlyList<ToneRun> runs, WavAudio recording, double whirrRms, List<string> problems)
    {
        var rate = recording.SampleRate;
        var guard = (int)(QuietGuardSeconds * rate);
        double quietSquares = 0;
        var quietCount = 0;
        double beepSquares = 0;
        var beepCount = 0;
        for (var i = 0; i < sequence.Pattern.Length; i++)
        {
            var (first, last) = (Sample(runs[i].StartSeconds, rate), Sample(runs[i].StartSeconds + runs[i].Seconds, rate));
            beepSquares += Squares(recording.Samples, first, last - first);
            beepCount += last - first;
            var (from, to) = (last + guard, Sample(runs[i + 1].StartSeconds, rate) - guard);
            if (to > from)
            {
                quietSquares += Squares(recording.Samples, from, to - from);
                quietCount += to - from;
            }
        }

        if (quietCount == 0)
        {
            problems.Add("there is no quiet between the sounds to hear the whirr in");
            return null;
        }

        var heard = Math.Sqrt(quietSquares / quietCount);
        var beep = Math.Sqrt(beepSquares / beepCount);
        var off = Loudness.Decibels(heard, whirrRms);
        if (Math.Abs(off) > WhirrLevelToleranceDecibels)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"between the sounds the recording has RMS {heard:0.0}, {off:+0.0;-0.0} dB from the whirr's {whirrRms:0.0} (within {WhirrLevelToleranceDecibels:0.0} dB): the whirr is missing, or something louder plays"));
        }

        var margin = Loudness.Decibels(beep, heard);
        if (margin < BeepOverWhirrDecibels)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"the beep is {margin:0.0} dB over the whirr, wanted at least {BeepOverWhirrDecibels:0.0} dB"));
        }

        return new Levels(heard, beep, margin);
    }

    private static int Sample(double seconds, int rate) => (int)Math.Round(seconds * rate);

    private static double Squares(short[] samples, int start, int count)
    {
        var sum = 0.0;
        for (var i = start; i < start + count; i++)
        {
            sum += (double)samples[i] * samples[i];
        }

        return sum;
    }

    private static void CheckLog(AudioSequence sequence, IReadOnlyList<string> logLines, List<string> problems)
    {
        var sounds = logLines.Where(line => line.StartsWith(SoundLog.LinePrefix, StringComparison.Ordinal)).ToList();
        var wanted = new[] { sequence.BeepSound, sequence.ClickSound };
        if (sounds.Count != wanted.Length)
        {
            problems.Add($"the log has {sounds.Count} '{SoundLog.LinePrefix}' line(s), wanted {wanted.Length}");
            return;
        }

        for (var i = 0; i < wanted.Length; i++)
        {
            var prefix = $"{SoundLog.LinePrefix} {wanted[i]}:";
            if (!sounds[i].StartsWith(prefix, StringComparison.Ordinal))
            {
                problems.Add($"log line {i + 1} is '{sounds[i]}', wanted one starting '{prefix}'");
            }
        }
    }
}
