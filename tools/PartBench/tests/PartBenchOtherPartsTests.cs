using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC11 (change 0028, R9): the command, unchanged, makes a report for the test library's second part and for the graphics card with a fault; the card's report shows the fault in its
/// video start-up answer, the command still exits 0, and the text gives no verdict on the part as a whole.
/// </summary>
public class PartBenchOtherPartsTests : IDisposable
{
    private const string SecondPartId = "test/hard-disk/hd-120";
    private const string ReportFile = "report.md";
    private const string VideoLine = "4. Video: ";
    private const string StopsAtVideo = "the checks stop here";
    private const string AnsweredByThePart = "(answered by this part)";
    private const int TimeoutMilliseconds = 60_000;

    private readonly string _temp = Path.Combine(Path.GetTempPath(), "pcshop-partbench-other-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_temp))
        {
            Directory.Delete(_temp, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    private string Report(string id)
    {
        var root = PartBenchRepo.Root();
        var dll = Directory.GetFiles(Path.Combine(root, "tools", "PartBench", "src", "bin"), "PartBenchTool.dll", SearchOption.AllDirectories).First();
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = root };
        var arguments = new[]
        {
            dll, "--rules", PartBenchRepo.RulesFile, "--parts", PartBenchRepo.PartsFolder, "--parts", "tests/InEngine/Fixtures/parts", "--job", PartBenchRepo.JobFile, "--out", _temp, id,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(TimeoutMilliseconds), "the command did not finish");
        Assert.True(process.ExitCode == 0, error);
        return File.ReadAllText(Path.Combine(_temp, ReportFile));
    }

    [Fact]
    public void The_test_librarys_second_part_gets_a_report_with_exit_0()
    {
        var text = Report(SecondPartId);
        Assert.StartsWith($"# Part report: {SecondPartId}", text, StringComparison.Ordinal);
        Assert.Contains("## Start-up checks", text, StringComparison.Ordinal);
        Assert.Contains("## Checks", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_faulty_card_report_shows_its_fault_in_the_video_answer_and_exits_0()
    {
        var text = Report(PartBenchRepo.FaultyCardId);
        var video = text.Split('\n').Single(line => line.StartsWith(VideoLine, StringComparison.Ordinal));
        Assert.Contains(StopsAtVideo, video, StringComparison.Ordinal);
        Assert.Contains(AnsweredByThePart, video, StringComparison.Ordinal);
    }

    [Fact]
    public void The_faulty_card_report_is_the_one_the_core_makes_and_gives_no_verdict()
    {
        var text = Report(PartBenchRepo.FaultyCardId);
        Assert.Equal(PartBenchRepo.ReportText(PartBenchRepo.FaultyCardId), text);
        Assert.DoesNotContain("healthy", text, StringComparison.OrdinalIgnoreCase);
    }
}
