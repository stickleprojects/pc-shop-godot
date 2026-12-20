using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC4 and AC10 (R4, R10): a part larger than the standard size for its slot that still fits is a note and never an error.</summary>
public class SizeNoteRuleTests
{
    private const string Drive = $"{DriveId} (in {BaySlot} of {CaseId})";
    private const double HigherStandard = StandardWidth + Margin + Margin; // a standard wider than the test drive

    private static List<MachineProblem> Notes(Dictionary<string, byte[]> models, FittedPart? machine = null, MachineRules? rules = null) =>
        (machine ?? Machine()).Problems(Conditions(models, rules)).Where(problem => problem.Kind == SizeNoteRule.Kind).ToList();

    [Fact]
    public void A_drive_larger_than_standard_that_fits_is_a_note_with_each_size_found_against_the_standard()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth, DeepReach, AnySize);
        var note = Assert.Single(Notes(models));
        Assert.Equal(
            new MachineProblem(Drive, SizeNoteRule.Kind, "is larger than the standard size for a 'drive-test' slot: its width is 0.150 m against 0.140 m, its depth is 0.220 m against 0.200 m", Severity.Note),
            note);
    }

    [Fact]
    public void A_drive_of_standard_size_has_no_note()
    {
        Assert.Empty(Notes(GoodModels()));
    }

    [Fact]
    public void A_drive_too_wide_for_the_opening_is_the_openings_error_and_is_not_noted_for_that_width()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        Assert.Empty(Notes(models));
        models[DriveId] = Model(BayWidth + Margin, DeepReach, AnySize);
        Assert.Contains("its depth is 0.220 m against 0.200 m", Assert.Single(Notes(models)).Message);
        Assert.DoesNotContain("width", Assert.Single(Notes(models)).Message);
    }

    [Fact]
    public void A_double_length_card_in_a_slot_with_no_standard_size_has_no_note()
    {
        var models = GoodModels();
        models[CardId] = Model(AnySize, AnySize, CaseSize + CaseSize);
        Assert.Empty(Notes(models));
    }

    [Fact]
    public void The_standard_size_comes_from_the_data_so_changing_the_data_changes_which_parts_get_a_note()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth, StandardReach, AnySize);
        Assert.Single(Notes(models));
        Assert.Empty(Notes(models, rules: Rules(standardWidth: HigherStandard)));
    }

    [Fact]
    public void A_part_with_no_model_a_root_and_a_slot_type_without_data_have_no_note_here()
    {
        var models = GoodModels();
        models.Remove(DriveId);
        Assert.Empty(Notes(models));
        Assert.Empty(Notes(GoodModels(), Fitted(Plain(CaseId, null), string.Empty)));
        var unknown = MachineRules.Parse("""{ "touchAllowance": 0.001, "containers": [], "slotTypes": { "other": { "opening": {} } } }""").Value;
        Assert.Empty(Notes(GoodModels(), rules: unknown));
        Assert.Empty(Notes(GoodModels(), Fitted(WithSlots(CaseId, null), string.Empty, Fitted(Plain(DriveId, DriveSlotType), "slot.nowhere"))));
    }

    [Fact]
    public void A_note_never_makes_a_machine_invalid()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth, DeepReach, AnySize);
        var problems = Machine().Problems(Conditions(models));
        Assert.All(problems, problem => Assert.Equal(Severity.Note, problem.Severity));
        Assert.Equal(MachineReport.Valid, MachineReport.Of("machine", problems).ExitCode);
    }
}
