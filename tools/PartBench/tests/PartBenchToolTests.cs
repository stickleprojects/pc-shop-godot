using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Xunit;
using PcShop.Tools;

using PcShop.Core.Tests;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC1, AC2, AC10, AC14 (change 0028): the bench's command run as a user would run it. It exits 0 whenever the report was written, whatever its marks; 1 naming the id for a part
/// that does not exist; 2 for arguments or files it cannot read; and it leaves the part's folder byte for byte as it was.
/// </summary>
public class PartBenchToolTests : IDisposable
{
    private const int Unreadable = 2;
    private const int TimeoutMilliseconds = 60_000;
    private const double TooWide = 0.17;
    private const double AnyDepth = 0.152;
    private const double AnyHeight = 0.035;
    private const string WideId = "test/hard-disk/wide";
    private const string ReportFile = "report.md";

    private readonly string _temp = Path.Combine(Path.GetTempPath(), "pcshop-partbench-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_temp))
        {
            Directory.Delete(_temp, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    private static string ToolDll()
    {
        var folder = Path.Combine(PartBenchRepo.Root(), "tools", "PartBench", "src", "bin");
        return Directory.GetFiles(folder, "PartBenchTool.dll", SearchOption.AllDirectories).First();
    }

    private (int Exit, string Out, string Error) Run(string id, string outFolder, string? rules = null, params string[] parts)
    {
        var root = PartBenchRepo.Root();
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = root };
        start.ArgumentList.Add(ToolDll());
        start.ArgumentList.Add("--rules");
        start.ArgumentList.Add(rules ?? Path.Combine(root, PartBenchRepo.RulesFile));
        foreach (var folder in parts.Length == 0 ? [Path.Combine(root, PartBenchRepo.PartsFolder)] : parts)
        {
            start.ArgumentList.Add("--parts");
            start.ArgumentList.Add(folder);
        }

        start.ArgumentList.Add("--job");
        start.ArgumentList.Add(Path.Combine(root, PartBenchRepo.JobFile));
        start.ArgumentList.Add("--out");
        start.ArgumentList.Add(outFolder);
        start.ArgumentList.Add(id);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(TimeoutMilliseconds), "the command did not finish");
        return (process.ExitCode, output, error);
    }

    private static Dictionary<string, string> Hashes(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(path => Path.GetRelativePath(folder, path), path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))));

    [Fact]
    public void The_hard_disk_gets_its_report_and_exit_0_and_its_folder_is_not_touched()
    {
        var folder = Path.Combine(PartBenchRepo.Root(), PartBenchRepo.PartsFolder, PartBenchRepo.HardDiskId);
        var before = Hashes(folder);
        var result = Run(PartBenchRepo.HardDiskId, Path.Combine(_temp, "out"));
        Assert.Equal(0, result.Exit);
        Assert.Equal(PartBenchRepo.ReportText(PartBenchRepo.HardDiskId), File.ReadAllText(Path.Combine(_temp, "out", ReportFile)));
        Assert.Equal(before, Hashes(folder));
    }

    [Fact]
    public void A_part_that_does_not_exist_exits_1_and_names_the_id()
    {
        var result = Run("base/hard-disk/nope", Path.Combine(_temp, "out"));
        Assert.Equal(1, result.Exit);
        Assert.Contains("base/hard-disk/nope", result.Error, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(_temp, "out", ReportFile)));
    }

    [Fact]
    public void A_part_with_a_fail_still_exits_0_and_the_report_shows_the_fail()
    {
        var parts = Path.Combine(_temp, "parts");
        var folder = Path.Combine(parts, WideId.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "part.json"), "{ \"name\": \"Wide drive\", \"fits\": \"drive-3.5\", \"megabytes\": 40 }");
        File.WriteAllBytes(Path.Combine(folder, "model.glb"), BoxGlb.Box(TooWide, AnyDepth, AnyHeight));
        var before = Hashes(parts);
        var result = Run(WideId, Path.Combine(_temp, "out"), null, parts, Path.Combine(PartBenchRepo.Root(), PartBenchRepo.PartsFolder));
        Assert.Equal(0, result.Exit);
        Assert.Contains($"**{PartReportText.FailWord}**", File.ReadAllText(Path.Combine(_temp, "out", ReportFile)), StringComparison.Ordinal);
        Assert.Equal(before, Hashes(parts));
    }

    [Fact]
    public void A_rules_file_that_is_not_there_exits_2()
    {
        var result = Run(PartBenchRepo.HardDiskId, Path.Combine(_temp, "out"), Path.Combine(_temp, "missing.json"));
        Assert.Equal(Unreadable, result.Exit);
    }

    [Fact]
    public void Wrong_arguments_exit_2_with_the_usage()
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardError = true };
        start.ArgumentList.Add(ToolDll());
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(TimeoutMilliseconds));
        Assert.Equal(Unreadable, process.ExitCode);
        Assert.StartsWith("usage:", error, StringComparison.Ordinal);
    }
}
