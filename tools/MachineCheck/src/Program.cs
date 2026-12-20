using System;
using System.Collections.Generic;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// <c>MachineCheck --rules RULES.json [--parts FOLDER]... --job JOB.json...</c>: asks the machine of each job for its problems and notes and prints them. The typical power ranges are read from
/// <c>typical_power.json</c> beside the rules. Each
/// <c>--parts</c> folder holds parts as <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;/part.json</c> and <c>model.glb</c>; a part is read from the first folder that has it.
/// Exits 0 when no machine has an error (notes are printed and never fail), 1 when one has, and 2 for arguments or files it cannot read.
/// </summary>
internal static class Program
{
    private const int Unreadable = 2;
    private const int FlagAndValue = 2;
    private const string RulesFlag = "--rules";
    private const string PartsFlag = "--parts";
    private const string JobFlag = "--job";
    private const string PartFile = "part.json";
    private const string ModelFile = "model.glb";

    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Console.Error.WriteLine($"MachineCheck: {e.Message}");
            return Unreadable;
        }
    }

    private static int Run(string[] args)
    {
        string? rulesPath = null;
        var folders = new List<string>();
        var jobs = new List<string>();
        for (var index = 0; index < args.Length; index += FlagAndValue)
        {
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
                    jobs.Add(args[index + 1]);
                    break;
                default:
                    return Usage();
            }
        }

        if (rulesPath is null || jobs.Count == 0 || folders.Count == 0)
        {
            return Usage();
        }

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
        var exitCode = MachineReport.Valid;
        foreach (var job in jobs)
        {
            var data = ShopData.Parse(File.ReadAllText(job), catalogue);
            if (!data.IsValid)
            {
                throw new InvalidDataException($"{job}: {data.Error}");
            }

            var report = MachineReport.Of(job, data.Value.Parts.Build.Problems(conditions));
            Console.WriteLine(report.Text);
            exitCode = Math.Max(exitCode, report.ExitCode);
        }

        return exitCode;
    }

    private static int Usage()
    {
        Console.Error.WriteLine($"usage: MachineCheck {RulesFlag} RULES.json {PartsFlag} FOLDER [{PartsFlag} FOLDER]... {JobFlag} JOB.json [{JobFlag} JOB.json]...");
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
