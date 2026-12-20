using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;

namespace PcShop.Tools;

/// <summary>
/// What the bench makes its report from (change 0034): the parts, the machine rules, the typical power ranges and the first job (the pretend PC). The command, the
/// window and the tests all read it here, so they cannot say different things about a part.
/// </summary>
public sealed class PartBenchData
{
    private readonly PartLibrary _library;
    private readonly MachineConditions _conditions;
    private readonly ShopData _job;

    private PartBenchData(PartLibrary library, MachineConditions conditions, ShopData job)
    {
        _library = library;
        _conditions = conditions;
        _job = job;
    }

    /// <summary>The pretend PC: the parts of the job's machine.</summary>
    public MachineParts Pretend => _job.Parts;

    /// <summary>Reads and checks the three data files; a file that is wrong is an <see cref="InvalidDataException"/> that names it.</summary>
    /// <param name="library">Reads the parts and their models.</param>
    /// <param name="rulesPath">The machine rules.</param>
    /// <param name="rangesPath">The typical power ranges.</param>
    /// <param name="jobPath">The job whose machine is the pretend PC.</param>
    /// <param name="read">Gives the text of one of the three files.</param>
    public static PartBenchData Read(PartLibrary library, string rulesPath, string rangesPath, string jobPath, Func<string, string> read)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(read);
        var rules = Checked(rulesPath, MachineRules.Parse(read(rulesPath)));
        var ranges = Checked(rangesPath, PowerRangesConfig.Parse(read(rangesPath)));
        var job = Checked(jobPath, ShopData.Parse(read(jobPath), library.Catalogue));
        return new PartBenchData(library, MachineConditions.Standard(rules, library.Model, ranges), job);
    }

    /// <summary>The report of the part with the id <paramref name="id"/>, or the error that starts with the id when there is no such part.</summary>
    public ModelDataResult<PartReport> Report(string id) => PartReport.Of(id, _library.Catalogue, _conditions, _job.Parts, _job.Machine.Name);

    /// <summary>The node name the picture script takes for the part (<see cref="InPlacePictures.NodeName"/>); null when there is none.</summary>
    public string? NodeName(string id, IEnumerable<string> viewNames) => InPlacePictures.NodeName(_job.Parts.Build, id, _library.Model(id), viewNames);

    /// <summary>
    /// The text of the report kept in <paramref name="folder"/>: the pictures of the part alone that are in the folder are linked, and with <paramref name="viewNames"/> the report
    /// also has the part-in-place section (the pictures in its in-place folder, or why there are none). The error when there is no such part.
    /// </summary>
    public ModelDataResult<string> Text(string id, string folder, IEnumerable<string>? viewNames)
    {
        ArgumentNullException.ThrowIfNull(folder);
        var report = Report(id);
        if (!report.IsValid)
        {
            return ModelDataResult<string>.Fail(report.Error!);
        }

        var pictures = Found(folder, PartReportText.AlonePictures);
        var inPlace = viewNames is null ? null : InPlaceOf(id, NodeName(id, viewNames), folder);
        return ModelDataResult<string>.Ok(PartReportText.Of(report.Value, pictures, inPlace));
    }

    private static T Checked<T>(string path, ModelDataResult<T> result) => result.IsValid ? result.Value : throw new InvalidDataException($"{path}: {result.Error}");

    private static ImmutableSortedSet<string> Found(string folder, IEnumerable<string> files) => UniqueNames.Of(files.Where(file => File.Exists(Path.Combine(folder, file))).ToArray());

    // The in-place section: the pictures part_pictures.sh left in the in-place folder beside the report, else the reason there are none.
    private InPlaceSection InPlaceOf(string id, string? node, string folder)
    {
        var files = Found(Path.Combine(folder, InPlacePictures.Folder), InPlacePictures.Files);
        var reason = InPlacePictures.IsFitted(_job.Parts.Build, id) ? InPlacePictures.NoViews : InPlacePictures.NotInTheJob;
        return new InPlaceSection(node is null ? [] : files, reason);
    }
}
