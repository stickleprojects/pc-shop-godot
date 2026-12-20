using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC5 (R5): slots of one part whose openings overlap, or that face each other, are errors; slots apart whose standard-size rooms overlap are a note; a good layout reports nothing.</summary>
public class SlotLayoutRuleTests
{
    private const string PartId = "test/case/slots";
    private const string First = "slot.first";
    private const string Second = "slot.second";
    private const double Across = BayWidth; // moving a slot across its own width: the mouths meet edge to edge
    private const double Along = StandardReach / 2; // half a standard depth: the mouths are apart and the standard rooms overlap
    private const double Inside = Across / 3; // a third of the opening: the mouths overlap
    private const double Far = 1.0; // clear of every room
    private const double NineSlots = 9;
    private const double PairsOfNine = NineSlots * (NineSlots - 1) / 2;
    private const int TurnEvery = 2; // every other slot of the nine is turned over
    private const double UnderTheAllowance = Touch / 2;
    private static readonly double[] TurnedOver = [1, 0, 0, 0]; // a half turn about x: the slot's up axis points the other way

    private static BoxNode Point(string name, double x = 0, double y = 0, double[]? rotation = null) => new(name, Translation: [x, y, 0], Rotation: rotation);

    private static List<MachineProblem> Layout(BoxNode[] points, MachineRules? rules = null)
    {
        var slots = points.Select(point => (point.Name, DriveSlotType)).ToArray();
        var part = Fitted(WithSlots(PartId, null, slots), string.Empty);
        var model = BoxGlb.Make([new BoxNode("body", Min: [0, 0, 0], Max: [AnySize, AnySize, AnySize]), .. points]);
        return part.Problems(Conditions(new Dictionary<string, byte[]> { [PartId] = model }, rules)).Where(problem => problem.Kind == SlotLayoutRule.Kind).ToList();
    }

    private static List<MachineProblem> Pair(double x, double y, double[]? rotation = null) => Layout([Point(First), Point(Second, x, y, rotation)]);

    [Fact]
    public void Slots_whose_openings_overlap_are_an_error_naming_the_part_and_both_slots()
    {
        var problem = Assert.Single(Pair(Inside, 0));
        Assert.Equal(new MachineProblem(PartId, SlotLayoutRule.Kind, "its slots 'slot.first' and 'slot.second' have openings that overlap, so a part in one runs into a part in the other", Severity.Error), problem);
    }

    [Fact]
    public void Slots_whose_openings_are_apart_but_whose_standard_size_rooms_overlap_are_a_note_and_no_error()
    {
        var problem = Assert.Single(Pair(0, Along));
        Assert.Equal(Severity.Note, problem.Severity);
        Assert.Equal("its slots 'slot.first' and 'slot.second' are apart, but a standard-size part in each would run into the other", problem.Message);
    }

    [Fact]
    public void Slots_that_face_each_other_with_the_other_slot_in_their_room_are_an_error()
    {
        var problem = Assert.Single(Pair(0, Along, TurnedOver));
        Assert.Equal(Severity.Error, problem.Severity);
        Assert.Equal("its slots 'slot.first' and 'slot.second' face each other, so a part in one runs into a part in the other", problem.Message);
    }

    [Fact]
    public void Slots_that_point_the_same_way_or_are_out_of_each_others_room_do_not_face()
    {
        Assert.DoesNotContain(Pair(0, Along), problem => problem.Message.Contains("face each other"));
        Assert.DoesNotContain(Pair(0, Far, TurnedOver), problem => problem.Message.Contains("face each other"));
    }

    [Fact]
    public void Nine_slots_that_all_overlap_give_each_of_the_thirty_six_pairs_once()
    {
        var points = Enumerable.Range(0, (int)NineSlots).Select(index => Point($"slot.s{index}", rotation: index % TurnEvery == 0 ? null : TurnedOver)).ToArray();
        var problems = Layout(points);
        Assert.Equal((int)PairsOfNine, problems.Count);
        Assert.All(problems, problem => Assert.Equal(Severity.Error, problem.Severity));
        Assert.Equal(problems.Count, problems.Select(problem => problem.Message).Distinct().Count());
    }

    [Fact]
    public void Slots_that_only_touch_or_overlap_by_no_more_than_the_allowance_are_not_reported()
    {
        Assert.Empty(Pair(Across, 0));
        Assert.Empty(Pair(Across - UnderTheAllowance, 0));
    }

    [Fact]
    public void A_good_layout_reports_nothing()
    {
        Assert.Empty(Pair(Far, 0));
        Assert.Empty(Layout([Point(First)]));
    }

    [Fact]
    public void The_standard_size_comes_from_the_data_so_changing_it_changes_the_note()
    {
        var noStandardDepth = MachineRules.Parse($$"""
            { "touchAllowance": {{Touch}}, "containers": [], "slotTypes": { "{{DriveSlotType}}": { "opening": { "width": {{BayWidth}} } } } }
            """).Value;
        Assert.Empty(Layout([Point(First), Point(Second, 0, Along)], noStandardDepth));
        Assert.Single(Layout([Point(First), Point(Second, 0, Along)]));
    }

    [Fact]
    public void A_part_with_no_model_or_a_slot_with_no_point_gives_nothing_here_because_the_opening_rule_reports_them()
    {
        var part = Fitted(WithSlots(PartId, null, (First, DriveSlotType), (Second, DriveSlotType)), string.Empty);
        var noModel = part.Problems(Conditions(new Dictionary<string, byte[]>())).Where(problem => problem.Kind == SlotLayoutRule.Kind).ToList();
        Assert.Empty(noModel);
        var model = BoxGlb.Make(new BoxNode("body", Min: [0, 0, 0], Max: [AnySize, AnySize, AnySize]), Point(First));
        var noPoint = part.Problems(Conditions(new Dictionary<string, byte[]> { [PartId] = model })).Where(problem => problem.Kind == SlotLayoutRule.Kind).ToList();
        Assert.Empty(noPoint);
    }
}
