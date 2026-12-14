using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PcShop.Core;

/// <summary>
/// What tools/tone_check decides (AC22): whether a recording of the audio test holds the fixture's tones, in order and with their lengths, then the click,
/// and whether the game's <c>[sound]</c> log lines say the same. The tool only reads the files and prints these findings.
/// </summary>
public static class ToneCheck
{
    /// <summary>
    /// The problems found, none when the recording passes. The first tones of <paramref name="recording"/> must be the sequence's pattern
    /// (each within its tolerance of the length the fixture gives it), what follows must be the click, as long as <paramref name="click"/>
    /// is (within the same tolerance), and <paramref name="logLines"/> must hold exactly the beep's <c>[sound]</c> line and then the click's.
    /// </summary>
    public static IReadOnlyList<string> Verify(AudioSequence sequence, WavAudio recording, WavAudio click, IReadOnlyList<string> logLines)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(recording);
        ArgumentNullException.ThrowIfNull(click);
        ArgumentNullException.ThrowIfNull(logLines);
        var problems = new List<string>();
        CheckTones(sequence, ToneEnvelope.Measure(recording.Samples, recording.SampleRate), Span(ToneEnvelope.Measure(click.Samples, click.SampleRate)), problems);
        CheckLog(sequence, logLines, problems);
        return problems;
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
