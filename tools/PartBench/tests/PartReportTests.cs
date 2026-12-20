using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Bios;
using PcShop.Core.Boot;
using PcShop.Core.Checks;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;


namespace PcShop.Tools.Tests;

/// <summary>AC5 to AC9 (change 0028, R3 to R7): the report's figures are the model's and the slot's, its marks are the machine check's findings and nothing else, and its facts carry no mark.</summary>
public class PartReportTests
{
    private const string SpareId = "test/drive/spare";
    private const string SpareData = "{ \"name\": \"Spare drive\", \"fits\": \"" + DriveSlotType + "\" }";
    private const string LonelyData = "{ \"name\": \"Lonely\", \"fits\": \"no-such-slot\" }";
    private const string LonelyId = "test/lonely/one";
    private const string PretendName = "Test PC";
    private const string FactsEnd = "## Checks";
    private const double DrawAmps = 0.7;
    private const string Rail = "+12V";
    private const string CardPartId = "test/graphics-card/vga";
    private const int DiskMegabytes = 40;
    private const int FigurePrecision = 4;

    private static PartCatalogue Catalogue() => new(id => id switch { SpareId => SpareData, LonelyId => LonelyData, _ => null });

    private static MachineParts Pretend(FittedPart? machine = null) => new(new PowerSupply("fan"), [new HardDisk(DiskMegabytes)], Card.WorkingVga, machine ?? Machine(), Plain(CardId, CardSlotType));

    private static ModelDataResult<PartReport> Report(string id, Dictionary<string, byte[]> models, FittedPart? machine = null) =>
        PartReport.Of(id, Catalogue(), Conditions(models), Pretend(machine), PretendName);

    private static List<MachineProblem> Problems(Dictionary<string, byte[]> models, string id) =>
        Machine().Problems(Conditions(models)).Where(problem => problem.Part.StartsWith(id, StringComparison.Ordinal)).ToList();

    [Fact]
    public void The_size_figures_are_the_model_and_the_slot_opening_for_a_part_that_fits()
    {
        var report = Report(DriveId, GoodModels()).Value;
        var width = report.Sizes.Single(figure => figure.Measurement == "width");
        Assert.Equal(DriveWidth, width.Found, FigurePrecision);
        Assert.Equal(BayWidth, width.Opening);
        var reach = report.Sizes.Single(figure => figure.Measurement == "depth");
        Assert.Equal(StandardReach, reach.Found, FigurePrecision);
        Assert.Null(reach.Opening);
        Assert.True(report.HasModel);
    }

    [Fact]
    public void The_size_figures_are_the_model_and_the_slot_opening_for_a_part_that_is_too_wide()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        var width = Report(DriveId, models).Value.Sizes.Single(figure => figure.Measurement == "width");
        Assert.Equal(BayWidth + Margin, width.Found, FigurePrecision);
        Assert.Equal(BayWidth, width.Opening);
    }

    [Fact]
    public void A_part_with_a_problem_is_marked_fail_with_the_machine_checks_own_message()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        var expected = Problems(models, DriveId);
        var fail = Assert.Single(Report(DriveId, models).Value.Marks, mark => mark.Mark == PartMark.Fail);
        Assert.Equal(Assert.Single(expected, problem => problem.Severity == Severity.Error), fail.Problem);
    }

    [Fact]
    public void The_marks_are_the_machine_checks_findings_for_the_part_and_nothing_more()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach + Margin, AnySize);
        var marks = Report(DriveId, models).Value.Marks;
        var findings = marks.Select(mark => mark.Problem).OfType<MachineProblem>().ToList();
        Assert.Equal(Problems(models, DriveId), findings);
        Assert.All(marks.Where(mark => mark.Problem is null), mark => Assert.Equal(PartMark.Pass, mark.Mark));
    }

    [Fact]
    public void A_part_with_no_problem_has_only_passes()
    {
        var marks = Report(DriveId, GoodModels()).Value.Marks;
        Assert.NotEmpty(marks);
        Assert.All(marks, mark => Assert.Equal(PartMark.Pass, mark.Mark));
    }

    [Fact]
    public void A_note_of_the_machine_check_is_shown_as_a_note_and_never_as_a_fail()
    {
        var models = GoodModels();
        models[DriveId] = Model(StandardWidth, StandardReach + Margin, AnySize);
        var note = Assert.Single(Report(DriveId, models).Value.Marks, mark => mark.Problem is not null);
        Assert.Equal(PartMark.Note, note.Mark);
        Assert.Equal(Severity.Note, note.Problem!.Severity);
    }

    [Fact]
    public void The_facts_carry_no_mark()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        var text = PartReportText.Of(Report(DriveId, models).Value);
        var facts = text[..text.IndexOf(FactsEnd, StringComparison.Ordinal)];
        Assert.DoesNotContain(PartReportText.PassWord, facts, StringComparison.Ordinal);
        Assert.DoesNotContain(PartReportText.FailWord, facts, StringComparison.Ordinal);
        Assert.DoesNotContain(PartReportText.NoteWord, facts, StringComparison.Ordinal);
        Assert.Contains(PartReportText.FailWord, text[text.IndexOf(FactsEnd, StringComparison.Ordinal)..], StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_says_what_it_plugs_into()
    {
        var plugs = Report(DriveId, GoodModels()).Value.In;
        Assert.Equal(new FittedIn(BaySlot, CaseId, DriveSlotType), plugs);
    }

    [Fact]
    public void A_part_with_fitted_parts_lists_its_slots_with_what_each_takes_and_holds()
    {
        var slots = Report(BoardId, GoodModels()).Value.Slots;
        Assert.Equal(new SlotFact(CardSlot, CardSlotType, CardId), Assert.Single(slots));
        var inCase = Report(CaseId, GoodModels()).Value;
        Assert.Equal([new SlotFact(BoardSlot, BoardSlotType, BoardId), new SlotFact(BaySlot, DriveSlotType, DriveId)], inCase.Slots);
        Assert.Null(inCase.In);
    }

    [Fact]
    public void The_power_draw_is_the_figure_in_the_part_data()
    {
        var drive = Plain(DriveId, DriveSlotType) with { Power = new PartPower(new Dictionary<string, PowerFigure> { [Rail] = new(DrawAmps, "Test book") }, new Dictionary<string, PowerFigure>()) };
        var draw = Assert.Single(Report(DriveId, GoodModels(), Machine(drive)).Value.Draws);
        Assert.Equal(new PowerFact(Rail, DrawAmps, "Test book"), draw);
        Assert.Contains("0.70 A on +12V", PartReportText.Of(Report(DriveId, GoodModels(), Machine(drive)).Value), StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_that_draws_nothing_shows_zero()
    {
        var report = Report(DriveId, GoodModels()).Value;
        Assert.Empty(report.Draws);
        Assert.Contains("Draws: 0.00 A", PartReportText.Of(report), StringComparison.Ordinal);
    }

    [Fact]
    public void There_is_one_answer_per_start_up_stage_in_the_order_the_checks_run()
    {
        var report = Report(DriveId, GoodModels()).Value;
        Assert.Equal(PowerOnChecks.Stages, report.Stages.Select(stage => stage.Stage));
        Assert.All(report.Stages, stage => Assert.True(stage.Passes));
        Assert.DoesNotContain(report.Stages, stage => stage.AnsweredByPart);
    }

    [Fact]
    public void A_graphics_card_with_a_fault_answers_the_video_stage_with_the_fault()
    {
        var card = Plain(CardPartId, CardSlotType) with { Words = new Dictionary<string, string> { [PartKinds.CardKindFact] = CardKinds.VgaId } };
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)), BoardSlot, new FittedPart(card, CardSlot, [], [new DeadCardFault()]));
        var machine = Fitted(WithSlots(CaseId, null, (BoardSlot, BoardSlotType)), string.Empty, board);
        var models = GoodModels();
        models[CardPartId] = models[CardId];
        var report = Report(CardPartId, models, machine).Value;
        Assert.Equal(PowerOnChecks.Stages, report.Stages.Select(stage => stage.Stage));
        var video = report.Stages.Single(stage => stage.Stage == PostStage.Video);
        Assert.False(video.Passes);
        Assert.True(video.AnsweredByPart);
        Assert.Contains("the checks stop here", PartReportText.Of(report), StringComparison.Ordinal);
        Assert.Contains("not reached", PartReportText.Of(report), StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_the_pretend_pc_does_not_hold_is_fitted_into_the_first_slot_that_takes_it()
    {
        var report = Report(SpareId, GoodModels()).Value;
        Assert.Equal(new FittedIn(BaySlot, CaseId, DriveSlotType), report.In);
        Assert.False(report.HasModel);
        Assert.Contains(report.Marks, mark => mark.Mark == PartMark.Fail);
    }

    [Fact]
    public void A_part_no_slot_takes_says_so_and_has_no_marks()
    {
        var report = Report(LonelyId, GoodModels()).Value;
        Assert.Null(report.In);
        Assert.Empty(report.Marks);
        Assert.Contains("Not fitted", PartReportText.Of(report), StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_with_no_model_says_so()
    {
        var models = GoodModels();
        models.Remove(DriveId);
        var report = Report(DriveId, models).Value;
        Assert.False(report.HasModel);
        Assert.Empty(report.Sizes);
        Assert.Contains("no model", PartReportText.Of(report), StringComparison.Ordinal);
    }

    [Fact]
    public void An_unknown_part_is_an_error_that_starts_with_its_id()
    {
        var result = Report("test/drive/missing", GoodModels());
        Assert.False(result.IsValid);
        Assert.StartsWith("test/drive/missing", result.Error, StringComparison.Ordinal);
    }

    private const string ReportsFolder = "changes";
    private const string TitleStart = "# Part report: ";
    private const double RangeMax = DrawAmps / 2;

    // The range for the kind of the part with the id, which is the drive fitted in the bay or the lonely part.
    private static TypicalPower Ranges(string id, double max) =>
        new(new Dictionary<PowerRangeKey, PowerRange> { [new PowerRangeKey(PartId.KindOf(id), PowerDirection.Draws, Rail)] = new(0, max, "Test book") });

    private static Part Drawing(string id, string? fits) =>
        Plain(id, fits) with { Power = new PartPower(new Dictionary<string, PowerFigure> { [Rail] = new(DrawAmps, "Test book") }, new Dictionary<string, PowerFigure>()) };

    // The report of a part that draws DrawAmps, in the pretend PC's bay or, with no slot taking it, in no slot.
    private static PartReport DrawingReport(bool fitted, double? max)
    {
        const string Unfitted = "{ \"name\": \"Lonely\", \"fits\": \"no-such-slot\", \"power\": { \"draws\": { \"+12V\": { \"amps\": 0.7, \"source\": \"Test book\" } } } }";
        var id = fitted ? DriveId : LonelyId;
        var ranges = max is { } most ? Ranges(id, most) : new TypicalPower(new Dictionary<PowerRangeKey, PowerRange>());
        var catalogue = new PartCatalogue(asked => asked == LonelyId ? Unfitted : null);
        var machine = Machine(Drawing(DriveId, DriveSlotType));
        return PartReport.Of(id, catalogue, Conditions(GoodModels(), ranges: ranges), Pretend(machine), PretendName).Value;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_figure_outside_its_typical_range_is_a_note_fitted_or_not(bool fitted)
    {
        var report = DrawingReport(fitted, RangeMax);
        var mark = Assert.Single(report.Marks, found => found.Problem is not null);
        Assert.Equal(PartMark.Note, mark.Mark);
        Assert.Equal(TypicalPowerRule.Kind, mark.Problem!.Kind);
        Assert.Contains($"**{PartReportText.NoteWord}** Power figures against the typical range", PartReportText.Of(report), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_figure_with_no_typical_range_is_a_note_fitted_or_not(bool fitted)
    {
        var report = DrawingReport(fitted, null);
        var mark = Assert.Single(report.Marks, found => found.Problem is not null);
        Assert.Equal(PartMark.Note, mark.Mark);
        Assert.Contains("no typical range", mark.Problem!.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_figure_in_its_typical_range_gets_no_note(bool fitted)
    {
        var report = DrawingReport(fitted, DrawAmps);
        Assert.DoesNotContain(report.Marks, mark => mark.Problem is not null);
    }

    [Fact]
    public void A_part_no_slot_takes_says_only_its_own_figures_are_checked_when_it_has_a_note()
    {
        var text = PartReportText.Of(DrawingReport(false, RangeMax));
        Assert.Contains("Only the part's own power figures are checked", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Only the part's own", PartReportText.Of(DrawingReport(true, RangeMax)), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_committed_report_says_what_the_bench_says_now()
    {
        var root = PartBenchRepo.Root();
        var reports = Directory.GetDirectories(Path.Combine(root, ReportsFolder))
            .Select(change => Path.Combine(change, "reports"))
            .Where(Directory.Exists)
            .SelectMany(Directory.GetDirectories)
            .Where(folder => File.Exists(Path.Combine(folder, "report.md")))
            .ToList();
        Assert.NotEmpty(reports);
        var views = InPlacePictures.ViewNames(File.ReadAllText(Path.Combine(root, PartBenchRepo.ViewsFile)));
        var data = PartBenchRepo.Data();
        foreach (var folder in reports)
        {
            var committed = File.ReadAllText(Path.Combine(folder, "report.md")).ReplaceLineEndings();
            var id = committed.Split(Environment.NewLine)[0][TitleStart.Length..];
            Assert.Equal(data.Text(id, folder, views).Value, committed);
        }
    }

    [Fact]
    public void The_fit_replaces_what_is_in_the_slot_and_finds_a_slot_inside_a_part()
    {
        var machine = Machine();
        var board = machine.Parts[0];
        var spare = new Part(SpareId, "Spare", CardSlotType, new Dictionary<string, double>(), []);
        var fit = PartReportFit.Into(machine, spare)!;
        Assert.Equal(CardSlot, fit.Node.Slot);
        Assert.Equal(BoardId, fit.Holder.Part.Id);
        Assert.Equal(SpareId, Assert.Single(fit.Holder.Parts).Part.Id);
        Assert.Contains(fit.Root.Parts, part => part.Part.Id == BoardId && part.Parts.Any(inner => inner.Part.Id == SpareId));
        Assert.Equal(CardId, Assert.Single(board.Parts).Part.Id);
        Assert.Null(PartReportFit.Into(machine, spare with { Fits = null }));
    }
}
