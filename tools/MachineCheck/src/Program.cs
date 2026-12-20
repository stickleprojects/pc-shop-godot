using System;
using System.CommandLine;
using System.IO;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// <c>MachineCheck --rules RULES.json [--parts FOLDER]... --job JOB.json...</c>: asks the machine of each job for its problems and notes and prints them. The typical power ranges are read from
/// <c>typical_power.json</c> beside the rules. Each
/// <c>--parts</c> folder holds parts as <c>&lt;library&gt;/&lt;kind&gt;/&lt;model&gt;/part.json</c> and <c>model.glb</c>; a part in two of them is an error that names both (<see cref="PartLibrary"/>).
/// Exits 0 when no machine has an error (notes are printed and never fail), 1 when one has, and 2 for arguments or files it cannot read.
/// </summary>
internal static class Program
{
    private const int Unreadable = 2;

    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>The command with the arguments <paramref name="args"/>, printing to <paramref name="output"/> and <paramref name="error"/>; returns the exit code.</summary>
    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        var rulesOption = new Option<string>("--rules") { Required = true, Description = "The machine rules file; typical_power.json is read beside it", HelpName = "RULES.json" };
        var partsOption = new Option<string[]>("--parts") { Required = true, Description = "A folder of parts; repeatable", HelpName = "FOLDER" };
        var jobOption = new Option<string[]>("--job") { Required = true, Description = "A job whose machine is checked; repeatable", HelpName = "JOB.json" };
        var command = new RootCommand("MachineCheck: asks the machine of each job for its errors and notes") { rulesOption, partsOption, jobOption };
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
            return Check(parsed.GetRequiredValue(rulesOption), parsed.GetRequiredValue(partsOption), parsed.GetRequiredValue(jobOption), output);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            error.WriteLine($"MachineCheck: {e.Message}");
            return Unreadable;
        }
    }

    private static int Check(string rulesPath, string[] folders, string[] jobs, TextWriter output)
    {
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

        var conditions = MachineConditions.Standard(rules.Value, library.Model, ranges.Value);
        var exitCode = MachineReport.Valid;
        foreach (var job in jobs)
        {
            var data = ShopData.Parse(File.ReadAllText(job), catalogue);
            if (!data.IsValid)
            {
                throw new InvalidDataException($"{job}: {data.Error}");
            }

            var report = MachineReport.Of(job, data.Value.Parts.Build.Problems(conditions));
            output.WriteLine(report.Text);
            exitCode = Math.Max(exitCode, report.ExitCode);
        }

        return exitCode;
    }
}
