using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC4, AC5 and AC7 to AC10 of change 0034: the machine check run with its own <c>Run</c> over temporary libraries, with the shipped rules, ranges, parts and first job.
/// </summary>
public sealed class MachineCheckToolTests : IDisposable
{
    private const int Failed = 1;
    private const int Unreadable = 2;

    // Far above the shipped +5V range of a hard disk, and a typical figure inside it.
    private const string TooMuch = "9";
    private const string Typical = "0.2";

    // A model's size when no test cares, and a drive wider than the shipped cage's bay, with its other sizes the shipped drive's.
    private const double AnySize = 0.1;
    private const double TooWide = 0.17;
    private const double DriveDepth = 0.152;
    private const double DriveHeight = 0.035;

    private const string HighDisk = "other/hard-disk/high";
    private const string Gadget = "other/gadget/new";
    private const string BareBoard = "other/board/bare";

    private readonly string _temp = Path.Combine(Path.GetTempPath(), "pcshop-machinecheck-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_temp))
        {
            Directory.Delete(_temp, recursive: true);
        }
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    private static string Data(string file) => Path.Combine(Root(), "src", "Game", "data", file);

    private static string Rules => Data("machine_rules.json");

    private static string Shipped => Path.Combine(Root(), "src", "Game", "assets", "parts");

    private static string FirstJob => Data("first_job.json");

    private static (int Exit, string Out, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }

    // A library of its own, holding the part id drawing the given amps on +5V, with a box for its model.
    private string Library(string name, string id, string amps = TooMuch) => Library(name, id, Text(id, amps), BoxGlb.Box(AnySize, AnySize, AnySize));

    private string Library(string name, string id, string partJson, byte[]? model)
    {
        var root = Path.Combine(_temp, name);
        var folder = Path.Combine(root, id.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "part.json"), partJson);
        if (model is not null)
        {
            File.WriteAllBytes(Path.Combine(folder, "model.glb"), model);
        }

        return root;
    }

    // A hard disk states its size, and a kind the game does not know has no facts of its own.
    private static string Text(string id, string amps) =>
        $$"""{ "name": "Part", "fits": "drive-3.5", {{(id == Gadget ? string.Empty : "\"megabytes\": 40, ")}}"power": { "draws": { "+5V": { "amps": {{amps}}, "source": "a test book" } } } }""";

    private string BrokenBoard() =>
        Library("board", BareBoard, """{ "name": "Board", "fits": "motherboard", "slots": [ { "point": "slot.isa.1", "takes": "isa" } ] }""", null);

    [Fact]
    public void A_figure_outside_its_range_in_another_library_is_a_note_and_passes()
    {
        var (exit, output, _) = Run("--rules", Rules, "--parts", Library("other", HighDisk));
        Assert.Equal(0, exit);
        Assert.Contains($"note: {HighDisk} draws", output, StringComparison.Ordinal);
        Assert.DoesNotContain("error:", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HighDisk, TooMuch)]
    [InlineData(Gadget, Typical)]
    public void The_same_part_fails_as_a_shipped_part_only(string id, string amps)
    {
        var library = Library("other", id, amps);
        var shipped = Run("--rules", Rules, "--shipped-parts", library);
        Assert.Equal(Failed, shipped.Exit);
        Assert.Contains($"note: {id} draws", shipped.Out, StringComparison.Ordinal);

        var other = Run("--rules", Rules, "--parts", library);
        Assert.Equal(0, other.Exit);
        Assert.Equal(shipped.Out, other.Out);
    }

    [Fact]
    public void The_shipped_library_and_first_job_pass_as_shipped_parts()
    {
        var (exit, output, error) = Run("--rules", Rules, "--shipped-parts", Shipped, "--job", FirstJob);
        Assert.Equal(string.Empty, error);
        Assert.Equal(0, exit);
        Assert.DoesNotContain("typical", output, StringComparison.Ordinal);
    }

    [Fact]
    public void With_no_job_every_part_is_asked_for_its_errors_and_notes()
    {
        var (exit, output, _) = Run("--rules", Rules, "--parts", Library("other", HighDisk), "--parts", BrokenBoard());
        Assert.Equal(Failed, exit);
        Assert.Contains($"note: {HighDisk} draws", output, StringComparison.Ordinal);
        Assert.Contains($"error: {BareBoard} has no model", output, StringComparison.Ordinal);
    }

    [Fact]
    public void With_a_job_its_report_is_as_before_and_the_unused_parts_findings_follow()
    {
        var alone = Run("--rules", Rules, "--parts", Shipped, "--job", FirstJob);
        var both = Run("--rules", Rules, "--parts", Shipped, "--parts", BrokenBoard(), "--job", FirstJob);
        Assert.Equal(0, alone.Exit);
        Assert.Equal(Failed, both.Exit);
        Assert.StartsWith(alone.Out, both.Out, StringComparison.Ordinal);
        Assert.Contains($"error: {BareBoard} has no model", both.Out[alone.Out.Length..], StringComparison.Ordinal);
    }

    [Fact]
    public void A_job_with_a_real_error_still_exits_1()
    {
        var job = Path.Combine(_temp, "job.json");
        Directory.CreateDirectory(_temp);
        File.WriteAllText(job, File.ReadAllText(FirstJob).Replace("base/hard-disk/hd40", "other/hard-disk/wide", StringComparison.Ordinal));
        var wide = Library("wide", "other/hard-disk/wide", """{ "name": "Wide drive", "fits": "drive-3.5", "megabytes": 40 }""", BoxGlb.Box(TooWide, DriveDepth, DriveHeight));
        var (exit, output, _) = Run("--rules", Rules, "--parts", wide, "--parts", Shipped, "--job", job);
        Assert.Equal(Failed, exit);
        Assert.Contains("error: other/hard-disk/wide (in slot.drive_35", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_in_two_folders_is_unreadable_naming_both()
    {
        var first = Library("first", HighDisk);
        var second = Library("second", HighDisk);
        var (exit, _, error) = Run("--rules", Rules, "--parts", first, "--parts", second);
        Assert.Equal(Unreadable, exit);
        Assert.Contains(first, error, StringComparison.Ordinal);
        Assert.Contains(second, error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_broken_part_and_a_folder_that_is_not_there_are_unreadable()
    {
        var broken = Run("--rules", Rules, "--parts", Library("broken", HighDisk, "{", null));
        Assert.Equal(Unreadable, broken.Exit);
        Assert.Contains(HighDisk, broken.Error, StringComparison.Ordinal);

        var missing = Path.Combine(_temp, "nowhere");
        var absent = Run("--rules", Rules, "--shipped-parts", missing);
        Assert.Equal(Unreadable, absent.Exit);
        Assert.Contains(missing, absent.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("machine_rules.json", "{ \"slotTypes\": {} }", "'slotTypes' must hold at least one slot type")]
    [InlineData(PowerRangesConfig.FileName, "{}", "typical ranges")]
    public void A_bad_rules_or_ranges_file_is_unreadable(string broken, string text, string named)
    {
        Directory.CreateDirectory(_temp);
        foreach (var file in new[] { "machine_rules.json", PowerRangesConfig.FileName })
        {
            File.Copy(Data(file), Path.Combine(_temp, file));
        }

        File.WriteAllText(Path.Combine(_temp, broken), text);
        var (exit, _, error) = Run("--rules", Path.Combine(_temp, "machine_rules.json"), "--shipped-parts", Shipped);
        Assert.Equal(Unreadable, exit);
        Assert.Contains(named, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--parts", "somewhere")]
    [InlineData("--rules", "rules.json")]
    [InlineData("--rules", "rules.json", "--parts")]
    public void Arguments_without_rules_or_parts_exit_2_with_the_usage(params string[] args)
    {
        var (exit, _, error) = Run(args);
        Assert.Equal(Unreadable, exit);
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_usage_states_the_mode()
    {
        var (exit, output, _) = Run("--help");
        Assert.Equal(0, exit);
        Assert.Contains("Without --job only the parts are checked", output, StringComparison.Ordinal);
        Assert.Contains("--shipped-parts", output, StringComparison.Ordinal);
    }

    // Change 0038, R10 (Kieron, 22 Dec 2026: "m4 needs to report missing cable as an error").
    private string JobWithUnplugged(string cable)
    {
        Directory.CreateDirectory(_temp);
        var job = Path.Combine(_temp, "job.json");
        File.WriteAllText(job, File.ReadAllText(FirstJob).Replace("\"mainsPluggedIn\": true,", $"\"mainsPluggedIn\": true, \"unplugged\": [\"{cable}\"],", StringComparison.Ordinal));
        return job;
    }

    [Fact]
    public void An_unplugged_cable_is_an_error_at_a_cable_level_and_not_at_the_default_level()
    {
        var job = JobWithUnplugged("p9");

        var cables = Run("--rules", Rules, "--parts", Shipped, "--job", job, "--hint-level", "1");
        var without = Run("--rules", Rules, "--parts", Shipped, "--job", job);

        Assert.Equal(Failed, cables.Exit);
        Assert.Contains("error: p9 (P9 board power lead) is unplugged", cables.Out, StringComparison.Ordinal);
        Assert.Equal(0, without.Exit);
        Assert.DoesNotContain("unplugged", without.Out, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shipped_first_job_wired_whole_passes_at_a_cable_level() =>
        Assert.Equal(0, Run("--rules", Rules, "--shipped-parts", Shipped, "--job", FirstJob, "--hint-level", "1").Exit);

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    public void A_hint_level_outside_the_range_is_unreadable(string level) =>
        Assert.Equal(Unreadable, Run("--rules", Rules, "--parts", Shipped, "--hint-level", level).Exit);

    [Fact]
    public void A_job_that_unplugs_a_cable_the_machine_does_not_have_is_unreadable()
    {
        var (exit, _, error) = Run("--rules", Rules, "--parts", Shipped, "--job", JobWithUnplugged("sound"), "--hint-level", "1");

        Assert.Equal(Unreadable, exit);
        Assert.Contains("'sound'", error, StringComparison.Ordinal);
    }
}
