using System;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools.Tests;

/// <summary>Where the repository's own files are, and the bench's report made from them, for the suites that read the shipped parts, rules and first job (change 0028).</summary>
internal static class PartBenchRepo
{
    /// <summary>The first job's machine is the pretend PC.</summary>
    public const string JobFile = "src/Game/data/first_job.json";

    /// <summary>The numbers the machine check works from.</summary>
    public const string RulesFile = "src/Game/data/machine_rules.json";

    /// <summary>The typical ranges of the parts' power figures.</summary>
    public const string RangesFile = "src/Game/data/typical_power.json";

    /// <summary>The shipped parts' folder.</summary>
    public const string PartsFolder = "src/Game/assets/parts";

    /// <summary>The hard disk the first report is for.</summary>
    public const string HardDiskId = "base/hard-disk/hd40";

    /// <summary>The graphics card of the first job, which the job gives a dead chip.</summary>
    public const string FaultyCardId = "base/graphics-card/vga16";

    /// <summary>The repository's folder: the one above the test's output with <c>project.godot</c> in it.</summary>
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    /// <summary>The views file of the part pictures (change 0030), whose keys are the node names the in-place pictures take.</summary>
    public const string ViewsFile = "tools/part_views.json";

    /// <summary>The first job's machine: the root of its tree of fitted parts.</summary>
    public static FittedPart JobBuild()
    {
        var root = Root();
        var catalogue = ShippedCatalogue(root);
        return ShopData.Parse(File.ReadAllText(Path.Combine(root, JobFile)), catalogue).Value.Parts.Build;
    }

    /// <summary>The model of the shipped part with the id <paramref name="id"/>, or of the test library's when it is not shipped; null when neither has it.</summary>
    public static GlbBounds? ModelOf(string id)
    {
        var root = Root();
        foreach (var folder in new[] { PartsFolder, "tests/InEngine/Fixtures/parts" })
        {
            var path = Path.Combine(root, folder, id, "model.glb");
            if (File.Exists(path))
            {
                return GlbBounds.Read(File.ReadAllBytes(path), id).Value;
            }
        }

        return null;
    }

    private static PartCatalogue ShippedCatalogue(string root)
    {
        var parts = Path.Combine(root, PartsFolder);
        string? Read(string part) => File.Exists(Path.Combine(parts, part, "part.json")) ? File.ReadAllText(Path.Combine(parts, part, "part.json")) : null;
        GlbBounds? Model(string part) => File.Exists(Path.Combine(parts, part, "model.glb")) ? GlbBounds.Read(File.ReadAllBytes(Path.Combine(parts, part, "model.glb")), part).Value : null;
        return new PartCatalogue(Read, Model);
    }

    /// <summary>The report of the part with the id <paramref name="id"/> as the command writes it, from the repository's own files.</summary>
    public static string ReportText(string id, System.Collections.Immutable.ImmutableSortedSet<string>? pictures = null, InPlaceSection? inPlace = null)
    {
        var root = Root();
        var parts = Path.Combine(root, PartsFolder);
        string? Read(string part) => File.Exists(Path.Combine(parts, part, "part.json")) ? File.ReadAllText(Path.Combine(parts, part, "part.json")) : null;
        GlbBounds? Model(string part) => File.Exists(Path.Combine(parts, part, "model.glb")) ? GlbBounds.Read(File.ReadAllBytes(Path.Combine(parts, part, "model.glb")), part).Value : null;
        var catalogue = new PartCatalogue(Read, Model);
        var rules = MachineRules.Parse(File.ReadAllText(Path.Combine(root, RulesFile))).Value;
        var ranges = PowerRangesConfig.Parse(File.ReadAllText(Path.Combine(root, RangesFile))).Value;
        var job = ShopData.Parse(File.ReadAllText(Path.Combine(root, JobFile)), catalogue).Value;
        var report = PartReport.Of(id, catalogue, MachineConditions.Standard(rules, Model, ranges), job.Parts, job.Machine.Name);
        return PartReportText.Of(report.Value, pictures, inPlace);
    }
}
