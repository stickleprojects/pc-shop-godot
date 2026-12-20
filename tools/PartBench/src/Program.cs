using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// <c>PartBench --rules RULES.json [--parts FOLDER]... --job JOB.json --out FOLDER [--views part_views.json] PART_ID</c>: writes <c>FOLDER/report.md</c>, the test bench's report for the part
/// <c>PART_ID</c>, with the machine of the job as the pretend PC, and the typical power ranges of <c>typical_power.json</c> beside the rules. Pictures of the part alone (<c>alone_front.png</c> and the others of <see cref="PartReportText.AlonePictures"/>) found beside it are linked; with <c>--views</c> the report also has the part-in-place section (the pictures of <c>tools/part_pictures.sh</c> in <c>FOLDER/in_place</c>, or why there are none). With <c>--node-only</c> (and no <c>--out</c>) it prints the part's node name in the machine for that script, empty when there is none. Each <c>--parts</c> folder holds parts as <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;/part.json</c> and
/// <c>model.glb</c>; a part is read from the first folder that has it, and only read. Exits 0 whenever the report was written, whatever its marks; 1, naming the id,
/// when there is no such part; 2 for arguments or files it cannot read.
/// </summary>
internal static class Program
{
    private const int Unreadable = 2;
    private const int NoSuchPart = 1;
    private const string PartFile = "part.json";
    private const string ModelFile = "model.glb";
    private const string ReportFile = "report.md";

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>The command with the arguments <paramref name="args"/>, printing to <paramref name="output"/> and <paramref name="error"/>; returns the exit code.</summary>
    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        var rulesOption = new Option<string>("--rules") { Required = true, Description = "The machine rules file; typical_power.json is read beside it", HelpName = "RULES.json" };
        var partsOption = new Option<string[]>("--parts") { Required = true, Description = "A folder of parts; repeatable", HelpName = "FOLDER" };
        var jobOption = new Option<string>("--job") { Required = true, Description = "The job whose machine is the pretend PC", HelpName = "JOB.json" };
        var outOption = new Option<string>("--out") { Description = "The folder the report is written to", HelpName = "FOLDER" };
        var viewsOption = new Option<string>("--views") { Description = "The views of the part-in-place pictures", HelpName = "part_views.json" };
        var nodeOption = new Option<bool>("--node-only") { Description = "Only print the part's node name in the machine; needs --views and no --out" };
        var partArgument = new Argument<string>("PART_ID") { Description = "The part to report on" };
        var command = new RootCommand("PartBench: writes the test bench's report for one part") { rulesOption, partsOption, jobOption, outOption, viewsOption, nodeOption, partArgument };
        command.Validators.Add(result =>
        {
            var nodeOnly = result.GetValue(nodeOption);
            if (nodeOnly && result.GetValue(viewsOption) is null)
            {
                result.AddError($"Option '{viewsOption.Name}' is required with '{nodeOption.Name}'.");
            }

            if (!nodeOnly && result.GetValue(outOption) is null)
            {
                result.AddError($"Option '{outOption.Name}' is required.");
            }
        });
        var parsed = command.Parse(args);
        if (parsed.Action is not null)
        {
            // Bad arguments print the errors and the usage and are unreadable; --help and --version print and succeed.
            var bad = parsed.Errors.Count > 0;
            var code = parsed.Invoke(new InvocationConfiguration { Output = bad ? error : output, Error = error });
            return bad ? Unreadable : code;
        }

        try
        {
            var arguments = new Arguments(
                parsed.GetRequiredValue(rulesOption),
                [.. parsed.GetRequiredValue(partsOption)],
                parsed.GetRequiredValue(jobOption),
                parsed.GetValue(outOption),
                parsed.GetValue(viewsOption),
                parsed.GetValue(nodeOption),
                parsed.GetRequiredValue(partArgument));
            return Report(arguments, output, error);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            error.WriteLine($"PartBench: {e.Message}");
            return Unreadable;
        }
    }

    private static int Report(Arguments arguments, TextWriter output, TextWriter error)
    {
        var (rulesPath, folders, jobPath, outFolder, viewsPath, nodeOnly, partId) = arguments;
        var rules = MachineRules.Parse(File.ReadAllText(rulesPath));
        if (!rules.IsValid)
        {
            throw new InvalidDataException($"{rulesPath}: {rules.Error}");
        }

        var catalogue = new PartCatalogue(id => ReadFirst(folders, id, PartFile), id => ReadModel(folders, id));
        var rangesPath = Path.Combine(Path.GetDirectoryName(rulesPath) ?? string.Empty, PowerRangesConfig.FileName);
        var ranges = PowerRangesConfig.Parse(File.ReadAllText(rangesPath));
        if (!ranges.IsValid)
        {
            throw new InvalidDataException($"{rangesPath}: {ranges.Error}");
        }

        var conditions = MachineConditions.Standard(rules.Value, id => ReadModel(folders, id), ranges.Value);
        var job = ShopData.Parse(File.ReadAllText(jobPath), catalogue);
        if (!job.IsValid)
        {
            throw new InvalidDataException($"{jobPath}: {job.Error}");
        }

        var viewNames = viewsPath is null ? null : InPlacePictures.ViewNames(File.ReadAllText(viewsPath));
        var node = viewNames is null ? null : InPlacePictures.NodeName(job.Value.Parts.Build, partId, ReadModel(folders, partId), viewNames);
        if (nodeOnly)
        {
            output.WriteLine(node ?? string.Empty);
            return 0;
        }

        // The validator has refused a report with no folder.
        ArgumentNullException.ThrowIfNull(outFolder);

        var report = PartReport.Of(partId, catalogue, conditions, job.Value.Parts, job.Value.Machine.Name);
        if (!report.IsValid)
        {
            error.WriteLine($"PartBench: {report.Error}");
            return NoSuchPart;
        }

        Directory.CreateDirectory(outFolder);
        var path = Path.Combine(outFolder, ReportFile);
        var pictures = UniqueNames.Of(PartReportText.AlonePictures.Where(file => File.Exists(Path.Combine(outFolder, file))).ToArray());
        var inPlace = viewNames is null ? null : InPlaceOf(job.Value.Parts.Build, partId, node, outFolder);
        File.WriteAllText(path, PartReportText.Of(report.Value, pictures, inPlace));
        output.WriteLine($"PartBench: wrote {path}");
        return 0;
    }

    // The in-place section: the pictures part_pictures.sh left in the in-place folder beside the report, else the reason there are none.
    private static InPlaceSection InPlaceOf(FittedPart build, string partId, string? node, string outFolder)
    {
        var files = UniqueNames.Of(InPlacePictures.Files.Where(file => File.Exists(Path.Combine(outFolder, InPlacePictures.Folder, file))).ToArray());
        var reason = InPlacePictures.IsFitted(build, partId) ? InPlacePictures.NoViews : InPlacePictures.NotInTheJob;
        return new InPlaceSection(node is null ? [] : files, reason);
    }

    private static string? ReadFirst(List<string> folders, string id, string file)
    {
        var path = FindFirst(folders, id, file);
        return path is null ? null : File.ReadAllText(path);
    }

    private static GlbBounds? ReadModel(List<string> folders, string id)
    {
        var path = FindFirst(folders, id, ModelFile);
        if (path is null)
        {
            return null;
        }

        var bounds = GlbBounds.Read(File.ReadAllBytes(path), id);
        return bounds.IsValid ? bounds.Value : throw new InvalidDataException(bounds.Error);
    }

    // The part's file in the first folder that has it, or null when none does.
    private static string? FindFirst(List<string> folders, string id, string file)
    {
        foreach (var folder in folders)
        {
            var path = Path.Combine(folder, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), file);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private sealed record Arguments(string RulesPath, List<string> Folders, string JobPath, string? OutFolder, string? ViewsPath, bool NodeOnly, string PartId);
}
