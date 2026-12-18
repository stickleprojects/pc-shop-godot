using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core;

namespace PcShop.Tools;

/// <summary>
/// <c>PartBench --rules RULES.json [--parts FOLDER]... --job JOB.json --out FOLDER PART_ID</c>: writes <c>FOLDER/report.md</c>, the test bench's report for the part
/// <c>PART_ID</c>, with the machine of the job as the pretend PC. Pictures of the part alone (<c>alone_front.png</c> and the others of <see cref="PartReportText.AlonePictures"/>) found beside it are linked. Each <c>--parts</c> folder holds parts as <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;/part.json</c> and
/// <c>model.glb</c>; a part is read from the first folder that has it, and only read. Exits 0 whenever the report was written, whatever its marks; 1, naming the id,
/// when there is no such part; 2 for arguments or files it cannot read.
/// </summary>
internal static class Program
{
    private const int Unreadable = 2;
    private const int NoSuchPart = 1;
    private const int FlagAndValue = 2;
    private const string RulesFlag = "--rules";
    private const string PartsFlag = "--parts";
    private const string JobFlag = "--job";
    private const string OutFlag = "--out";
    private const string PartFile = "part.json";
    private const string ModelFile = "model.glb";
    private const string ReportFile = "report.md";

    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Console.Error.WriteLine($"PartBench: {e.Message}");
            return Unreadable;
        }
    }

    private static int Run(string[] args)
    {
        string? rulesPath = null;
        string? jobPath = null;
        string? outFolder = null;
        string? partId = null;
        var folders = new List<string>();
        var index = 0;
        while (index < args.Length)
        {
            if (!args[index].StartsWith("--", StringComparison.Ordinal))
            {
                if (partId is not null)
                {
                    return Usage();
                }

                partId = args[index];
                index++;
                continue;
            }

            if (index + 1 >= args.Length)
            {
                return Usage();
            }

            switch (args[index])
            {
                case RulesFlag:
                    rulesPath = args[index + 1];
                    break;
                case PartsFlag:
                    folders.Add(args[index + 1]);
                    break;
                case JobFlag:
                    jobPath = args[index + 1];
                    break;
                case OutFlag:
                    outFolder = args[index + 1];
                    break;
                default:
                    return Usage();
            }

            index += FlagAndValue;
        }

        if (rulesPath is null || jobPath is null || outFolder is null || partId is null || folders.Count == 0)
        {
            return Usage();
        }

        var rules = MachineRules.Parse(File.ReadAllText(rulesPath));
        if (!rules.IsValid)
        {
            throw new InvalidDataException($"{rulesPath}: {rules.Error}");
        }

        var catalogue = new PartCatalogue(id => ReadFirst(folders, id, PartFile), id => ReadModel(folders, id));
        var conditions = MachineConditions.Standard(rules.Value, id => ReadModel(folders, id));
        var job = ShopData.Parse(File.ReadAllText(jobPath), catalogue);
        if (!job.IsValid)
        {
            throw new InvalidDataException($"{jobPath}: {job.Error}");
        }

        var report = PartReport.Of(partId, catalogue, conditions, job.Value.Parts, job.Value.Machine.Name);
        if (!report.IsValid)
        {
            Console.Error.WriteLine($"PartBench: {report.Error}");
            return NoSuchPart;
        }

        Directory.CreateDirectory(outFolder);
        var path = Path.Combine(outFolder, ReportFile);
        var pictures = PartReportText.AlonePictures.Where(file => File.Exists(Path.Combine(outFolder, file))).ToList();
        File.WriteAllText(path, PartReportText.Of(report.Value, pictures));
        Console.WriteLine($"PartBench: wrote {path}");
        return 0;
    }

    private static int Usage()
    {
        Console.Error.WriteLine($"usage: PartBench {RulesFlag} RULES.json {PartsFlag} FOLDER [{PartsFlag} FOLDER]... {JobFlag} JOB.json {OutFlag} FOLDER PART_ID");
        return Unreadable;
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
}
