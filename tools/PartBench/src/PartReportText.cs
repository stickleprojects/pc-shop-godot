using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;

using PcShop.Core.Bios;
using PcShop.Core.Checks;
using PcShop.Domain.Bios;

namespace PcShop.Tools;

/// <summary>
/// The test bench's report as markdown (change 0028): the facts unmarked, then each checkable item marked PASS, FAIL or NOTE with the machine check's own message.
/// It never says the part, or the machine, is in good or bad health as a whole: the reader looks at the marks and the answers.
/// </summary>
public static class PartReportText
{
    /// <summary>The mark of a pass, as the report writes it.</summary>
    public const string PassWord = "PASS";

    /// <summary>The mark of a fail, as the report writes it.</summary>
    public const string FailWord = "FAIL";

    /// <summary>The mark of a note, as the report writes it.</summary>
    public const string NoteWord = "NOTE";

    private const string NoneText = "none";
    private const string NoFigure = "free";

    /// <summary>The pictures of the part alone, as files beside the report, the report shows them in name order.</summary>
    public static readonly ImmutableSortedSet<string> AlonePictures = UniqueNames.Of("alone_front.png", "alone_left.png", "alone_right.png", "alone_above.png");

    /// <summary>The report as markdown, with a line break after each line.</summary>
    /// <param name="report">What the report says.</param>
    /// <param name="pictures">The files of the part's pictures beside the report, each linked as a picture; none for no pictures section.</param>
    /// <param name="inPlace">The in-place section: the files of the part in place (each under <see cref="InPlacePictures.Folder"/>) and, when there are none, why; null for no such section.</param>
    public static string Of(PartReport report, ImmutableSortedSet<string>? pictures = null, InPlaceSection? inPlace = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        var lines = new List<string>
        {
            $"# Part report: {report.PartId}",
            string.Empty,
            $"- Name: {report.Name}",
            $"- Kind: {report.Kind}",
            $"- Pretend machine: {report.PretendPc} (the first job's machine)",
            string.Empty,
        };
        lines.AddRange(Pictures(pictures));
        lines.AddRange(InPlace(inPlace));
        lines.AddRange(Placement(report));
        lines.AddRange(Size(report));
        lines.AddRange(Slots(report));
        lines.AddRange(Power(report));
        lines.AddRange(Stages(report));
        lines.AddRange(Marks(report));
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    private static List<string> Pictures(ImmutableSortedSet<string>? pictures)
    {
        if (pictures is null || pictures.Count == 0)
        {
            return [];
        }

        var lines = new List<string> { "## The part alone", string.Empty };
        lines.AddRange(pictures.Select(file => $"![{Path.GetFileNameWithoutExtension(file)}]({file})"));
        lines.Add(string.Empty);
        return lines;
    }

    private static List<string> InPlace(InPlaceSection? inPlace)
    {
        if (inPlace is null)
        {
            return [];
        }

        var lines = new List<string> { "## The part in place", string.Empty };
        if (inPlace.Files.Count == 0)
        {
            lines.Add(inPlace.Reason);
        }
        else
        {
            lines.AddRange(inPlace.Files.Select(file => $"![{Path.GetFileNameWithoutExtension(file)}]({InPlacePictures.Folder}/{file})"));
        }

        lines.Add(string.Empty);
        return lines;
    }

    private static List<string> Placement(PartReport report) =>
    [
        "## What it plugs into",
        string.Empty,
        report.In is { } where
            ? $"- Fitted in `{where.Slot}` of `{where.Holder}`, a slot that takes `{where.Takes ?? "(the holder has no such slot)"}`"
            : "- Not fitted: no slot of the pretend PC takes this part, so there is no slot to measure it against",
        string.Empty,
    ];

    private static List<string> Size(PartReport report)
    {
        var lines = new List<string> { "## Size against its slot", string.Empty };
        if (!report.HasModel)
        {
            lines.AddRange(["- The part has no model (`model.glb`) to measure.", string.Empty]);
            return lines;
        }

        lines.AddRange(["| Measurement | Part | Slot opening |", "|---|---|---|"]);
        lines.AddRange(report.Sizes.Select(figure => $"| {figure.Measurement} | {MachineText.Metres(figure.Found)} | {(figure.Opening is { } opening ? MachineText.Metres(opening) : NoFigure)} |"));
        lines.Add(string.Empty);
        return lines;
    }

    private static List<string> Slots(PartReport report)
    {
        var lines = new List<string> { "## Slots it has", string.Empty };
        lines.AddRange(report.Slots.Count == 0
            ? [$"- {NoneText}"]
            : report.Slots.Select(slot => $"- `{slot.Point}` takes `{slot.Takes}`: {(slot.Holds is { } held ? $"holds `{held}`" : "empty")}"));
        lines.Add(string.Empty);
        return lines;
    }

    private static List<string> Power(PartReport report)
    {
        var lines = new List<string> { "## Power", string.Empty };
        lines.AddRange(!report.Draws.Any() ? [$"- Draws: {MachineText.Amps(0)} (nothing)"] : report.Draws.Select(draw => $"- Draws {MachineText.Amps(draw.Amps)} on {draw.Rail}. Source: {draw.Source}"));
        lines.AddRange(report.Supplies.Select(supply => $"- Supplies up to {MachineText.Amps(supply.Amps)} on {supply.Rail}. Source: {supply.Source}"));
        lines.Add(string.Empty);
        return lines;
    }

    private static List<string> Stages(PartReport report)
    {
        var lines = new List<string> { "## Start-up checks", string.Empty, "The pretend PC's answer at each stage, in the order the checks run:", string.Empty };
        for (var index = 0; index < report.Stages.Count; index++)
        {
            lines.Add($"{(index + 1).ToString(CultureInfo.InvariantCulture)}. {StageLine(report.Stages, index)}");
        }

        lines.Add(string.Empty);
        return lines;
    }

    /// <summary>
    /// The answer of the stage at <paramref name="index"/> as one line: the stage, what the pretend PC answers, and whether this part is the one that answers. A stage after one
    /// that stopped the checks is not reached. The report and the bench window both read it, so they say the same.
    /// </summary>
    /// <param name="stages">The stages in the order they run.</param>
    /// <param name="index">Which stage, counting from 0.</param>
    public static string StageLine(IReadOnlyList<StageFact> stages, int index)
    {
        ArgumentNullException.ThrowIfNull(stages);
        var stopped = stages.Take(index).Any(earlier => !earlier.Passes);
        var stage = stages[index];
        var answer = stopped ? "not reached, an earlier stage stopped the checks" : StageAnswerText(stage);
        var who = stage.AnsweredByPart ? "answered by this part" : "not answered by this part";
        return $"{stage.Stage}: {answer} ({who})";
    }

    private static string StageAnswerText(StageFact stage) => (stage.Passes, stage.Stage == PostStage.Video, stage.ShowsPicture) switch
    {
        (false, _, _) => "the checks stop here",
        (true, true, true) => "passes, the monitor shows a picture",
        (true, true, false) => "passes, but the monitor shows no picture",
        _ => "passes",
    };

    private static List<string> Marks(PartReport report)
    {
        var lines = new List<string> { "## Checks (the machine check's findings for this part)", string.Empty };
        if (report.Marks.Count == 0)
        {
            lines.AddRange(["- Not marked: the machine check asks about a part in its slot, and this part is in none.", string.Empty]);
            return lines;
        }

        // A part in no slot has only the notes on its own figures, which the report says before it lists them.
        if (report.In is null && report.Marks.All(mark => mark.Problem?.Kind == TypicalPowerRule.Kind))
        {
            lines.Add("- Only the part's own power figures are checked: the machine check asks about the rest in its slot, and this part is in none.");
        }

        lines.AddRange(report.Marks.Select(mark => mark.Problem is { } problem
            ? $"- **{Word(mark.Mark)}** {mark.Item}: {problem.Part} {problem.Message}"
            : $"- **{Word(mark.Mark)}** {mark.Item}"));
        lines.Add(string.Empty);
        return lines;
    }

    private static string Word(PartMark mark) => mark switch
    {
        PartMark.Pass => PassWord,
        PartMark.Fail => FailWord,
        PartMark.Note => NoteWord,
        _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "a mark the report does not know"),
    };
}
