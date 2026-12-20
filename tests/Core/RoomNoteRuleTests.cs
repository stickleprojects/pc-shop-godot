using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC10 and AC4 (R10, R4): a part sticking out of the case's box, a slot with no room for a standard-size part, and a part larger than standard that fits are notes, never errors.</summary>
public class RoomNoteRuleTests
{
    private const string Bay = "slot.bay";
    private const string Other = "slot.other";
    private const string LongSlotType = "long-test";
    private const string LongSource = "Test book, page 2";
    private const double CaseEdge = 0.5;
    private const double Part = 0.2;
    private const double Inside = 0.1; // a slot point well inside the test case
    private const double Edge = 0.4; // a slot point near the far wall: a block of Part edge sticks out by Part - (CaseEdge - Edge)
    private const double Middle = 0.25; // half the case
    private const double TooCloseToWall = 0.05; // less than half the opening (the larger of it and the standard) from the wall
    private const double WideStandard = 0.3; // a standard wider than the test bay
    private const double StandardLong = 0.2;
    private const double StandardHigh = 0.1;
    private const double CardLong = 0.3; // longer than standard
    private const double CardHigh = 0.15; // higher than standard
    private const double BoardEdge = 0.05;
    private const double Roomy = 2;

    private static readonly string LongType = $$"""
        "{{LongSlotType}}": {
          "opening": {},
          "labels": { "reach": "height", "length": "length" },
          "standard": { "sizes": { "reach": {{StandardHigh}}, "length": {{StandardLong}} }, "starts": { "reach": 0, "length": 0 }, "source": "{{LongSource}}" } },
        """;

    private static BoxNode Point(string name, double x, double y, double z) => new(name, Translation: [x, y, z]);

    private static byte[] Block(double edge, params BoxNode[] points) => BoxGlb.Make([new BoxNode("body", Min: [0, 0, 0], Max: [edge, edge, edge]), .. points]);

    private static List<MachineProblem> Notes(FittedPart machine, Dictionary<string, byte[]> models, MachineRules? rules = null) =>
        machine.Problems(Conditions(models, rules)).Where(problem => problem.Kind == RoomNoteRule.Kind).ToList();

    // An empty case with a drive bay at the given place.
    private static List<MachineProblem> EmptyBay(double x, MachineRules? rules = null)
    {
        var machine = Fitted(WithSlots(CaseId, null, (Bay, DriveSlotType)), string.Empty);
        return Notes(machine, new Dictionary<string, byte[]> { [CaseId] = Block(CaseEdge, Point(Bay, x, Middle, Middle)) }, rules);
    }

    [Fact]
    public void A_part_that_sticks_out_of_the_cases_box_is_a_note_saying_by_how_much()
    {
        var machine = Fitted(WithSlots(CaseId, null, (Bay, BoardSlotType)), string.Empty, Fitted(Plain(BoardId, BoardSlotType), Bay));
        var models = new Dictionary<string, byte[]> { [CaseId] = Block(CaseEdge, Point(Bay, Edge, Inside, Inside)), [BoardId] = Block(Part) };
        var note = Assert.Single(Notes(machine, models));
        Assert.Equal(new MachineProblem($"{BoardId} (in {Bay} of {CaseId})", RoomNoteRule.Kind, "sticks out of the case's box by 0.100 m", Severity.Note), note);
        models[CaseId] = Block(CaseEdge, Point(Bay, Inside, Inside, Inside));
        Assert.Empty(Notes(machine, models));
    }

    [Fact]
    public void A_case_too_tight_for_a_standard_size_part_in_a_slot_is_a_note_and_a_roomy_one_is_not()
    {
        var note = Assert.Single(EmptyBay(TooCloseToWall));
        Assert.Equal(
            new MachineProblem(CaseId, RoomNoteRule.Kind, $"has no room for a standard-size part in '{Bay}': it would stick out of the case's box by 0.025 m", Severity.Note),
            note);
        Assert.Empty(EmptyBay(Middle));
    }

    [Fact]
    public void The_standard_size_comes_from_the_data_so_a_bigger_standard_makes_the_same_case_too_tight()
    {
        Assert.Empty(EmptyBay(Inside));
        var note = Assert.Single(EmptyBay(Inside, Rules(standardWidth: WideStandard)));
        Assert.EndsWith("by 0.050 m", note.Message);
    }

    [Fact]
    public void A_slot_whose_standard_room_holds_another_part_is_a_note_naming_that_part_and_the_part_in_the_slot_is_not_counted()
    {
        var board = Fitted(Plain(BoardId, BoardSlotType), Other);
        var machine = Fitted(WithSlots(CaseId, null, (Bay, DriveSlotType), (Other, BoardSlotType)), string.Empty, board);
        var models = new Dictionary<string, byte[]> { [CaseId] = Block(CaseEdge, Point(Bay, Middle, Middle, Middle), Point(Other, Middle, Middle, Middle - Inside)), [BoardId] = Block(Part) };
        var note = Assert.Single(Notes(machine, models));
        Assert.Equal($"has no room for a standard-size part in '{Bay}': it would run into {BoardId} (in {Other} of {CaseId})", note.Message);

        var drive = Fitted(Plain(DriveId, DriveSlotType), Bay);
        var filled = Fitted(WithSlots(CaseId, null, (Bay, DriveSlotType)), string.Empty, drive);
        models[DriveId] = Block(Inside);
        models[CaseId] = Block(CaseEdge, Point(Bay, Middle, Middle, Middle));
        Assert.Empty(Notes(filled, models));
    }

    [Fact]
    public void A_card_larger_than_standard_that_fits_is_a_note_with_the_slot_types_own_words_and_the_machine_stays_valid()
    {
        var card = Fitted(Plain(CardId, LongSlotType), CardSlot);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, LongSlotType)), BoardSlot, card);
        var machine = Fitted(WithSlots(CaseId, null, (BoardSlot, BoardSlotType)), string.Empty, board);
        var models = new Dictionary<string, byte[]>
        {
            [CaseId] = Block(Roomy, Point(BoardSlot, Inside, Inside, Inside)),
            [BoardId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [BoardEdge, BoardEdge, BoardEdge]), Point(CardSlot, 0, 0, BoardEdge)),
            [CardId] = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [BoardEdge, CardHigh, CardLong])),
        };
        var problems = machine.Problems(Conditions(models, Rules(extraTypes: LongType)));
        var note = Assert.Single(problems);
        Assert.Equal(Severity.Note, note.Severity);
        Assert.Equal("is larger than the standard size for a 'long-test' slot: its height is 0.150 m against 0.100 m, its length is 0.300 m against 0.200 m", note.Message);
        var report = MachineReport.Of("job", problems);
        Assert.Equal(MachineReport.Valid, report.ExitCode);
        Assert.Contains("note: ", report.Text);
    }

    [Fact]
    public void A_room_starts_where_the_slot_type_says_so_a_card_stands_up_from_its_slot_and_a_centred_room_would_sink_below_it()
    {
        const string CentredType = "centred-test";
        var centred = LongType.Replace(LongSlotType, CentredType).Replace("\"starts\": { \"reach\": 0, \"length\": 0 }, ", string.Empty);
        var rules = Rules(extraTypes: LongType + centred);
        List<MachineProblem> AtTheFloor(string type)
        {
            var machine = Fitted(WithSlots(CaseId, null, (Bay, type)), string.Empty);
            return Notes(machine, new Dictionary<string, byte[]> { [CaseId] = Block(CaseEdge, Point(Bay, Inside, 0, Inside)) }, rules);
        }

        Assert.Empty(AtTheFloor(LongSlotType));
        var note = Assert.Single(AtTheFloor(CentredType));
        Assert.EndsWith("by 0.050 m", note.Message);
    }

    [Fact]
    public void The_rule_checks_arguments_and_leaves_a_machine_with_no_model_alone()
    {
        var rule = new RoomNoteRule();
        var machine = Machine();
        Assert.True(rule.Applies(machine));
        Assert.Throws<System.ArgumentNullException>(() => rule.Problems(null!, Conditions(GoodModels())));
        Assert.Throws<System.ArgumentNullException>(() => rule.Problems(machine, null!));
        Assert.Empty(Notes(machine, []));
    }
}
