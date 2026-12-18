using System;
using System.IO;

namespace PcShop.Core.Tests;

/// <summary>Where the repository's own files are, and the bench's report made from them, for the suites that read the shipped parts, rules and first job (change 0028).</summary>
internal static class PartBenchRepo
{
    /// <summary>The first job's machine is the pretend PC.</summary>
    public const string JobFile = "data/first_job.json";

    /// <summary>The numbers the machine check works from.</summary>
    public const string RulesFile = "data/machine_rules.json";

    /// <summary>The shipped parts' folder.</summary>
    public const string PartsFolder = "assets/parts";

    /// <summary>The hard disk the first report is for.</summary>
    public const string HardDiskId = "base/hard-disk/hd40";

    /// <summary>The graphics card of the first job, which the job gives a dead chip.</summary>
    public const string FaultyCardId = "base/graphics-card/vga16";

    /// <summary>The repository's folder: the one above the test's output with <c>project.godot</c> in it.</summary>
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
    }

    /// <summary>The report of the part with the id <paramref name="id"/> as the command writes it, from the repository's own files.</summary>
    public static string ReportText(string id, System.Collections.Generic.IReadOnlyList<string>? pictures = null)
    {
        var root = Root();
        var parts = Path.Combine(root, PartsFolder);
        string? Read(string part) => File.Exists(Path.Combine(parts, part, "part.json")) ? File.ReadAllText(Path.Combine(parts, part, "part.json")) : null;
        GlbBounds? Model(string part) => File.Exists(Path.Combine(parts, part, "model.glb")) ? GlbBounds.Read(File.ReadAllBytes(Path.Combine(parts, part, "model.glb")), part).Value : null;
        var catalogue = new PartCatalogue(Read, Model);
        var rules = MachineRules.Parse(File.ReadAllText(Path.Combine(root, RulesFile))).Value;
        var job = ShopData.Parse(File.ReadAllText(Path.Combine(root, JobFile)), catalogue).Value;
        var report = PartReport.Of(id, catalogue, MachineConditions.Standard(rules, Model), job.Parts, job.Machine.Name);
        return PartReportText.Of(report.Value, pictures);
    }
}
