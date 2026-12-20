using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using PcShop.Core;
using PcShop.Core.Audio;

namespace PcShop.Tools;

/// <summary>
/// <c>AudioJudge SEQUENCE.json RECORDING.wav CLICK.wav WHIRR.wav GODOT.log</c>: prints what is wrong with the recording of the audio test and
/// exits 1, or exits 0 when it holds the sequence's tones and the click over the whirr and the log says the same. <c>AudioJudge --whirr WHIRR.wav
/// RECORDING.wav</c> judges a recording of the whirr alone: unbroken, as long as its loops, and steady. Exits 2 for files it cannot read.
/// </summary>
internal static class Program
{
    private const int Passed = 0;
    private const int Failed = 1;
    private const int Unreadable = 2;
    private const string WhirrFlag = "--whirr";

    private static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                [WhirrFlag, var whirrPath, var recordingPath] => CheckWhirr(whirrPath, recordingPath),
                [var sequencePath, var recordingPath, var clickPath, var whirrPath, var logPath] => CheckTones(sequencePath, recordingPath, clickPath, whirrPath, logPath),
                _ => Usage(),
            };
        }
        catch (IOException e)
        {
            Console.Error.WriteLine($"AudioJudge: {e.Message}");
            return Unreadable;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: AudioJudge SEQUENCE.json RECORDING.wav CLICK.wav WHIRR.wav GODOT.log\n       AudioJudge --whirr WHIRR.wav RECORDING.wav");
        return Unreadable;
    }

    private static int CheckTones(string sequencePath, string recordingPath, string clickPath, string whirrPath, string logPath)
    {
        var sequence = AudioSequence.Parse(File.ReadAllText(sequencePath));
        var recording = WavFile.Parse(File.ReadAllBytes(recordingPath));
        var click = WavFile.Parse(File.ReadAllBytes(clickPath));
        var whirr = WavFile.Parse(File.ReadAllBytes(whirrPath));
        if (Array.Find(new[] { sequence.Error, recording.Error, click.Error, whirr.Error }, error => error is not null) is { } error)
        {
            Console.Error.WriteLine($"AudioJudge: {error}");
            return Unreadable;
        }

        var result = ToneCheck.Check(sequence.Value, recording.Value, click.Value, whirr.Value, File.ReadAllLines(logPath));
        if (result.Measured is { } levels)
        {
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"AudioJudge: whirr RMS {levels.WhirrRms:0.0}, beep RMS {levels.BeepRms:0.0}, beep over whirr {levels.BeepOverWhirrDecibels:0.0} dB (at least {ToneCheck.BeepOverWhirrDecibels:0.0} dB)"));
        }

        return Report(result.Problems, "the recording holds the sequence over the whirr");
    }

    private static int CheckWhirr(string whirrPath, string recordingPath)
    {
        var whirr = WavFile.Parse(File.ReadAllBytes(whirrPath));
        var recording = WavFile.Parse(File.ReadAllBytes(recordingPath));
        if (Array.Find(new[] { whirr.Error, recording.Error }, error => error is not null) is { } error)
        {
            Console.Error.WriteLine($"AudioJudge: {error}");
            return Unreadable;
        }

        var result = WhirrCheck.Check(recording.Value, whirr.Value);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"AudioJudge: whirr lasted {result.RunSeconds:0.000} s, {result.Windows} windows, the furthest {result.MaxDeviationDecibels:0.00} dB from its level (within {WhirrCheck.SteadyToleranceDecibels:0.0} dB)"));
        return Report(result.Problems, "the whirr is unbroken and steady");
    }

    private static int Report(IReadOnlyList<string> problems, string passed)
    {
        foreach (var problem in problems)
        {
            Console.WriteLine($"AudioJudge: {problem}");
        }

        Console.WriteLine(problems.Count == 0 ? $"AudioJudge: {passed}" : "AudioJudge: FAILED");
        return problems.Count == 0 ? Passed : Failed;
    }
}
