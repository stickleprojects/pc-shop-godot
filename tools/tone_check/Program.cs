using System;
using System.IO;
using PcShop.Core;

namespace PcShop.Tools;

/// <summary>
/// <c>tone_check SEQUENCE.json RECORDING.wav CLICK.wav GODOT.log</c>: prints what is wrong with the recording of the audio test and
/// exits 1, or exits 0 when it holds the sequence's tones and the click and the log says the same. Exits 2 for files it cannot read.
/// </summary>
internal static class Program
{
    private const int Passed = 0;
    private const int Failed = 1;
    private const int Unreadable = 2;

    private static int Main(string[] args)
    {
        if (args is not [var sequencePath, var recordingPath, var clickPath, var logPath])
        {
            Console.Error.WriteLine("usage: tone_check SEQUENCE.json RECORDING.wav CLICK.wav GODOT.log");
            return Unreadable;
        }

        try
        {
            var sequence = AudioSequence.Parse(File.ReadAllText(sequencePath));
            var recording = WavFile.Parse(File.ReadAllBytes(recordingPath));
            var click = WavFile.Parse(File.ReadAllBytes(clickPath));
            var unreadable = new[] { sequence.Error, recording.Error, click.Error };
            if (Array.Find(unreadable, error => error is not null) is { } error)
            {
                Console.Error.WriteLine($"tone_check: {error}");
                return Unreadable;
            }

            var problems = ToneCheck.Verify(sequence.Value, recording.Value, click.Value, File.ReadAllLines(logPath));
            foreach (var problem in problems)
            {
                Console.WriteLine($"tone_check: {problem}");
            }

            Console.WriteLine(problems.Count == 0 ? "tone_check: the recording holds the sequence" : "tone_check: FAILED");
            return problems.Count == 0 ? Passed : Failed;
        }
        catch (IOException e)
        {
            Console.Error.WriteLine($"tone_check: {e.Message}");
            return Unreadable;
        }
    }
}
