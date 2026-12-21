using System;
using System.Collections.Generic;
using System.Linq;

using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using PcShop.Domain.Parts;

namespace PcShop.Tools;

/// <summary>Whether a checkable item of the report passes, fails or has a note; from the machine check's findings and nothing else.</summary>
public enum PartMark
{
    /// <summary>The machine check found nothing for the item.</summary>
    Pass,

    /// <summary>The machine check found an error for the item.</summary>
    Fail,

    /// <summary>The machine check found a note for the item, which never fails.</summary>
    Note,
}

/// <summary>One mark of the report: the item the machine check's finding belongs to, the mark, and the finding itself (null for a pass).</summary>
/// <param name="Item">What was checked, in words.</param>
/// <param name="Mark">Pass, fail or note.</param>
/// <param name="Problem">The machine check's finding, with its own message; null for a pass.</param>
public sealed record ReportMark(string Item, PartMark Mark, MachineProblem? Problem);

/// <summary>One measurement of the part's model (metres) and, when the slot it is fitted in fixes it, the slot's opening in the same measurement.</summary>
/// <param name="Measurement">What the slot's type calls the measurement (<c>width</c>, <c>depth</c>, <c>height</c>).</param>
/// <param name="Found">The model's size.</param>
/// <param name="Opening">The slot's opening; null where the slot leaves the measurement free.</param>
public sealed record SizeFigure(string Measurement, double Found, double? Opening);

/// <summary>Where the part is fitted: which slot, in which part, and what kind of part the slot takes.</summary>
/// <param name="Slot">The slot's name.</param>
/// <param name="Holder">The id of the part with the slot.</param>
/// <param name="Takes">The kind of slot it is, from the holder's data; null when the holder does not have it.</param>
public sealed record FittedIn(string Slot, string Holder, string? Takes);

/// <summary>A slot the part has, what it takes, and the part in it.</summary>
/// <param name="Point">The slot's name.</param>
/// <param name="Takes">The kind of part it takes.</param>
/// <param name="Holds">The id of the part in it; null when it is empty.</param>
public sealed record SlotFact(string Point, string Takes, string? Holds);

/// <summary>A current on a rail, with the source of the figure, as the part's data gives it.</summary>
/// <param name="Rail">The rail (<c>+12V</c>).</param>
/// <param name="Amps">The current in amperes.</param>
/// <param name="Source">Where the figure comes from.</param>
public sealed record PowerFact(string Rail, double Amps, string Source);

/// <summary>How the pretend PC answers one stage of the start-up checks, and whether this part is the one that answers it.</summary>
/// <param name="Stage">The stage.</param>
/// <param name="Passes">True when the checks go on after the stage.</param>
/// <param name="ShowsPicture">True when the monitor gets a picture (read at the video stage).</param>
/// <param name="AnsweredByPart">True when the part is the one that answers the stage; false when the pretend PC's own part does.</param>
public sealed record StageFact(PostStage Stage, bool Passes, bool ShowsPicture, bool AnsweredByPart);

/// <summary>
/// The test bench's report for one part (change 0028): the facts about it (its size against its slot, its slots, what it plugs into, the power it draws, how it
/// answers each stage of the start-up checks) and the marks of the checkable items. The bench has no rules of its own: each mark comes from the findings of
/// <see cref="FittedPart.Problems"/> for the part, and nothing else. The pretend PC is the first job's machine; a part it does not hold is fitted into it by
/// <see cref="PartReportFit"/>.
/// </summary>
/// <param name="PartId">The part's id.</param>
/// <param name="Name">The part's name.</param>
/// <param name="Kind">The part's kind.</param>
/// <param name="PretendPc">The name of the pretend PC.</param>
/// <param name="In">Where the part is fitted; null when no slot of the pretend PC takes it.</param>
/// <param name="HasModel">False when the part has no model to measure.</param>
/// <param name="Sizes">The part's three measurements, each with the slot's opening where it fixes one.</param>
/// <param name="Slots">The part's own slots.</param>
/// <param name="Draws">What the part draws, per rail; empty when it draws nothing.</param>
/// <param name="Supplies">What the part supplies, per rail; empty for most parts.</param>
/// <param name="Stages">One answer per stage of the start-up checks, in the order they run.</param>
/// <param name="Marks">The marks; a part that is not fitted has only the notes on its own power figures, because the other checks ask about a part in its slot.</param>
public sealed record PartReport(
    string PartId,
    string Name,
    string Kind,
    string PretendPc,
    FittedIn? In,
    bool HasModel,
    IReadOnlyList<SizeFigure> Sizes,
    IReadOnlyList<SlotFact> Slots,
    IReadOnlyList<PowerFact> Draws,
    IReadOnlyList<PowerFact> Supplies,
    IReadOnlyList<StageFact> Stages,
    IReadOnlyList<ReportMark> Marks)
{
    private const string TypicalPowerItem = "Power figures against the typical range for its kind";

    // The items marked, by the kind of finding the machine check names them: each with no finding passes, each finding of it is a fail or a note.
    private static readonly (string Kind, string Item)[] Items =
    [
        (OpeningRule.Kind, "Size against its slot, and its own slots against the parts they take"),
        (SlotLayoutRule.Kind, "Layout of its own slots"),
        (CollisionRule.Kind, "Parts that run into each other"),
        (SizeNoteRule.Kind, "Size against the standard size of its slot"),
        (RoomNoteRule.Kind, "Room around it"),
        (PowerRule.Kind, "Power drawn against the power supply's"),
        (TypicalPowerRule.Kind, TypicalPowerItem),
    ];

    /// <summary>
    /// The report of the part with the id <paramref name="id"/>, or the error that starts with the id when there is no such part.
    /// </summary>
    /// <param name="id">The part's id.</param>
    /// <param name="catalogue">Reads parts by id.</param>
    /// <param name="conditions">What the machine check asks by.</param>
    /// <param name="pretend">The pretend PC: the first job's machine.</param>
    /// <param name="pretendName">The pretend PC's name, for the report.</param>
    public static ModelDataResult<PartReport> Of(string id, PartCatalogue catalogue, MachineConditions conditions, MachineParts pretend, string pretendName)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(pretend);
        ArgumentNullException.ThrowIfNull(pretendName);
        if (PartReportFit.Find(pretend.Build, id) is not { } held)
        {
            var found = catalogue.Find(id);
            if (!found.IsValid)
            {
                return ModelDataResult<PartReport>.Fail(found.Error!);
            }

            var fit = PartReportFit.Into(pretend.Build, found.Value);
            return ModelDataResult<PartReport>.Ok(Build(fit?.Node ?? new FittedPart(found.Value, string.Empty, [], []), fit?.Holder, fit is not null, conditions, pretend, pretendName));
        }

        return ModelDataResult<PartReport>.Ok(Build(held.Node, held.Holder, true, conditions, pretend, pretendName));
    }

    private static PartReport Build(FittedPart node, FittedPart? holder, bool fitted, MachineConditions conditions, MachineParts pretend, string pretendName)
    {
        var part = node.Part;
        var inside = holder is null ? conditions : conditions.Within(holder);
        var model = conditions.ModelOf(part);
        var takes = holder is null ? null : inside.SlotTakes(node);
        var type = takes is null ? null : conditions.Rules.SlotType(takes);
        var sizes = model is null ? [] : MeasureAgainst(model.Size, type);
        var slots = part.Slots.Select(slot => new SlotFact(slot.Point, slot.Takes, HeldIn(node, slot.Point))).ToList();
        var draws = Facts(part.Power?.Draws);
        var supplies = Facts(part.Power?.Supplies);
        var marks = MarksFor(node, inside, fitted);
        var where = holder is null || !fitted ? null : new FittedIn(node.Slot, holder.Part.Id, takes);
        return new PartReport(part.Id, part.Name, part.Kind, pretendName, where, model is not null, sizes, slots, draws, supplies, AnswersOf(node, pretend), marks);
    }

    // The id of the part fitted at the point of the part's own slots, or null when the slot is empty.
    private static string? HeldIn(FittedPart node, string point) => node.Parts.FirstOrDefault(child => child.Slot == point)?.Part.Id;

    private static List<SizeFigure> MeasureAgainst(Godot.Vector3 size, SlotTypeRules? type) =>
        new[] { Measurements.Width, Measurements.Reach, Measurements.Length }
            .Select(name => new SizeFigure(type?.Label(name) ?? Measurements.Label(name), Measurements.Of(size, name), type is not null && type.Opening.TryGetValue(name, out var opening) ? opening : null))
            .ToList();

    private static List<PowerFact> Facts(IReadOnlyDictionary<string, PowerFigure>? rails) =>
        PartPower.Rails.Where(rail => rails is not null && rails.ContainsKey(rail)).Select(rail => new PowerFact(rail, rails![rail].Amps, rails[rail].Source)).ToList();

    // The machine check's findings for the part itself (not for the parts fitted in it), each under the item of its kind. A part in no slot is told only of its own
    // power figures, with no passes: the other checks would be asking about a slot it is not in.
    private static List<ReportMark> MarksFor(FittedPart node, MachineConditions inside, bool fitted)
    {
        var name = inside.NameOf(node);
        var own = node.Problems(inside).Where(problem => problem.Part == name).ToList();
        if (!fitted)
        {
            return own.Where(problem => problem.Kind == TypicalPowerRule.Kind).Select(problem => new ReportMark(TypicalPowerItem, ToMark(problem), problem)).ToList();
        }

        var marks = new List<ReportMark>();
        foreach (var (kind, item) in Items)
        {
            marks.AddRange(MarksOf(item, own.Where(problem => problem.Kind == kind).ToList()));
        }

        var known = Items.Select(entry => entry.Kind).ToList();
        marks.AddRange(own.Where(problem => !known.Contains(problem.Kind)).Select(problem => new ReportMark(problem.Kind, ToMark(problem), problem)));
        return marks;
    }

    private static IEnumerable<ReportMark> MarksOf(string item, List<MachineProblem> found) =>
        found.Count == 0 ? [new ReportMark(item, PartMark.Pass, null)] : found.Select(problem => new ReportMark(item, ToMark(problem), problem));

    private static PartMark ToMark(MachineProblem problem) => problem.Severity == Severity.Error ? PartMark.Fail : PartMark.Note;

    // The pretend machine with the part in it: the job's board with a card that has no fault unless the part is the card, so that the answers are the part's and not the job's dead card's; a graphics card replaces the job's card, with the faults the job gives it. The checks' answers look at no cover, screw, power or drive.
    private static List<StageFact> AnswersOf(FittedPart node, MachineParts pretend)
    {
        var ids = new UnitIds();
        var own = CardKinds.CardFrom(node.Part, node.Faults, ids.Next());
        var cards = new Dictionary<string, IIsaCard>();
        if (pretend.CardConnector is { } connector && (own ?? (pretend.Card is { } fitted ? new Card(fitted.Kind, []) { Unit = ids.Next() } : null)) is { } card)
        {
            cards[connector] = card;
        }

        var board = new Motherboard(pretend.CardConnector is { } point ? [point] : [], cards, new Dictionary<string, string?>(), 0) { Unit = ids.Next() };
        return PowerOnChecks.Stages.Select(stage =>
        {
            var answer = board.AnswerAt(stage);
            return new StageFact(stage, answer.Passes, answer.ShowsPicture, own is not null && stage == PostStage.Video);
        }).ToList();
    }
}
