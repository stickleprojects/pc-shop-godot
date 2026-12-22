using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// <c>MachineCheck --rules RULES.json [--parts FOLDER]... [--shipped-parts FOLDER]... [--job JOB.json]... [--hint-level LEVEL]</c>: asks the machine of each job for its problems and notes and
/// prints them, then asks every part in the parts folders for its own (<see cref="PartSweep"/>), so a part no job uses is checked too; with no <c>--job</c> only the
/// parts are checked. The typical power ranges are read from <c>typical_power.json</c> beside the rules. A parts folder holds parts as
/// <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;/part.json</c> and <c>model.glb</c>; a part in two of them is an error that names both (<see cref="PartLibrary"/>).
/// With <c>--hint-level</c> below the threshold of <c>cable_settings.json</c>, each job's machine has its cables (<c>cables.json</c>, both beside the rules) and an unplugged one is an error.
/// <c>--shipped-parts</c> is a parts folder whose figures must be typical. Exits 0 when nothing has an error (notes are printed and never fail), 1 when a machine or
/// a part has one, or a shipped part a note on its figures, and 2 for arguments, folders or files it cannot read.
/// </summary>
internal static class Program
{
    private const int Unreadable = 2;

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>The command with the arguments <paramref name="args"/>, printing to <paramref name="output"/> and <paramref name="error"/>; returns the exit code.</summary>
    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        var rulesOption = new Option<string>("--rules") { Required = true, Description = "The machine rules file; typical_power.json is read beside it", HelpName = "RULES.json" };
        var partsOption = new Option<string[]>("--parts") { Description = "A folder of parts; repeatable", HelpName = "FOLDER" };
        var shippedOption = new Option<string[]>("--shipped-parts") { Description = "A folder of parts whose power figures must be typical, else the check fails; repeatable", HelpName = "FOLDER" };
        var jobOption = new Option<string[]>("--job") { Description = "A job whose machine is checked; repeatable", HelpName = "JOB.json" };
        var levelOption = new Option<int>("--hint-level") { Description = "The hint level the jobs are checked at; below the cable threshold an unplugged cable is an error. The highest (no cables) when left out", HelpName = "LEVEL", DefaultValueFactory = _ => CableSettings.HighestLevel };
        var command = new RootCommand("MachineCheck: asks the machine of each job, and every part in the parts folders, for its errors and notes. Without --job only the parts are checked.")
        {
            rulesOption, partsOption, shippedOption, jobOption, levelOption,
        };
        command.Validators.Add(result =>
        {
            if (result.GetResult(partsOption) is null && result.GetResult(shippedOption) is null)
            {
                result.AddError($"Option '{partsOption.Name}' or '{shippedOption.Name}' is required.");
            }
        });
        command.Validators.Add(result =>
        {
            if (result.GetResult(levelOption) is not null && result.GetValue(levelOption) is < CableSettings.LowestLevel or > CableSettings.HighestLevel)
            {
                result.AddError($"Option '{levelOption.Name}' must be from {CableSettings.LowestLevel} to {CableSettings.HighestLevel}.");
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
            return Check(parsed.GetRequiredValue(rulesOption), parsed.GetValue(partsOption) ?? [], parsed.GetValue(shippedOption) ?? [], parsed.GetValue(jobOption) ?? [], parsed.GetValue(levelOption), output);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or InvalidOperationException)
        {
            error.WriteLine($"MachineCheck: {e.Message}");
            return Unreadable;
        }
    }

    private static int Check(string rulesPath, string[] parts, string[] shipped, string[] jobs, int hintLevel, TextWriter output)
    {
        string[] folders = [.. parts, .. shipped];

        // A folder that is not there would be swept as an empty one and pass.
        if (folders.FirstOrDefault(folder => !Directory.Exists(folder)) is { } missing)
        {
            throw new DirectoryNotFoundException($"{missing}: there is no such folder");
        }

        var rules = MachineRules.Parse(File.ReadAllText(rulesPath));
        if (!rules.IsValid)
        {
            throw new InvalidDataException($"{rulesPath}: {rules.Error}");
        }

        var library = PartLibrary.FromFolders(folders);
        var catalogue = library.Catalogue;
        var rangesPath = Path.Combine(Path.GetDirectoryName(rulesPath) ?? string.Empty, PowerRangesConfig.FileName);
        var ranges = PowerRangesConfig.Parse(File.ReadAllText(rangesPath));
        if (!ranges.IsValid)
        {
            throw new InvalidDataException($"{rangesPath}: {ranges.Error}");
        }

        var cabling = CablingAt(Path.GetDirectoryName(rulesPath) ?? string.Empty, hintLevel);
        var conditions = MachineConditions.Standard(rules.Value, library.Model, ranges.Value);
        var exitCode = MachineReport.Valid;
        foreach (var job in jobs)
        {
            var data = ShopData.Parse(File.ReadAllText(job), catalogue);
            if (!data.IsValid)
            {
                throw new InvalidDataException($"{job}: {data.Error}");
            }

            var report = MachineReport.Of(job, [.. data.Value.Parts.Build.Problems(conditions), .. UnpluggedCables.Problems(data.Value, cabling)]);
            output.WriteLine(report.Text);
            exitCode = Math.Max(exitCode, report.ExitCode);
        }

        var strict = PartLibrary.FromFolders(shipped).Ids.ToHashSet(StringComparer.Ordinal);
        var sweep = PartSweep.Of(library.Ids, catalogue, MachineConditions.PerPart(rules.Value, library.Model, ranges.Value), strict);
        if (!sweep.IsValid)
        {
            throw new InvalidDataException(sweep.Error);
        }

        if (sweep.Value.Text.Length > 0)
        {
            output.WriteLine(sweep.Value.Text);
        }

        return Math.Max(exitCode, sweep.Value.ExitCode);
    }

    // The cables the machines have at the level: the settings and the types are read from the folder of the rules, and only when the level may have cables (the highest never does).
    private static Cabling CablingAt(string folder, int hintLevel)
    {
        if (hintLevel == CableSettings.HighestLevel)
        {
            return Cabling.None;
        }

        var settingsPath = Path.Combine(folder, CableSettings.FileName);
        var settings = CableSettings.Parse(File.ReadAllText(settingsPath));
        var typesPath = Path.Combine(folder, CablesConfig.FileName);
        var types = CablesConfig.Parse(File.ReadAllText(typesPath));
        if (!settings.IsValid || !types.IsValid)
        {
            throw new InvalidDataException(settings.IsValid ? $"{typesPath}: {types.Error}" : $"{settingsPath}: {settings.Error}");
        }

        return new Cabling(settings.Value, types.Value, hintLevel);
    }
}
