using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Checks;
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

    /// <summary>The report folders committed under <c>changes/*/reports/</c> of the tree at <paramref name="root"/>: each folder with a <c>report.md</c>.</summary>
    public static IReadOnlyList<string> ReportFolders(string root) =>
        Directory.GetDirectories(Path.Combine(root, "changes"))
            .Select(change => Path.Combine(change, "reports"))
            .Where(Directory.Exists)
            .SelectMany(Directory.GetDirectories)
            .Where(folder => File.Exists(Path.Combine(folder, "report.md")))
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>The shipped parts, then the test library's, read as the command reads them.</summary>
    private static PartLibrary Library => PartLibrary.FromFolders([Path.Combine(Root(), PartsFolder), Path.Combine(Root(), "tests/InEngine/Fixtures/parts")]);

    /// <summary>The data the command makes its reports from, from the repository's own files, with the shipped parts.</summary>
    public static PartBenchData Data()
    {
        var root = Root();
        var library = PartLibrary.FromFolders([Path.Combine(root, PartsFolder)]);
        return PartBenchData.Read(library, Path.Combine(root, RulesFile), Path.Combine(root, RangesFile), Path.Combine(root, JobFile), File.ReadAllText);
    }

    /// <summary>The first job's machine: the root of its tree of fitted parts.</summary>
    public static FittedPart JobBuild() => Data().Pretend.Build;

    /// <summary>The model of the shipped part with the id <paramref name="id"/>, or of the test library's when it is not shipped; null when neither has it.</summary>
    public static GlbBounds? ModelOf(string id) => Library.Model(id);

    /// <summary>The report of the part with the id <paramref name="id"/> as the command writes it, from the repository's own files.</summary>
    public static string ReportText(string id, System.Collections.Immutable.ImmutableSortedSet<string>? pictures = null, InPlaceSection? inPlace = null) =>
        PartReportText.Of(Data().Report(id).Value, pictures, inPlace);
}
