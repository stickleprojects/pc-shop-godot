using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC4 (R4): a part that cannot physically go in its slot is an error; a part that merely differs in a measurement the slot type leaves free is not.</summary>
public class OpeningRuleTests
{
    private const string Drive = $"{DriveId} (in {BaySlot} of {CaseId})";
    private const string CageId = "test/cage/small";
    private const string DriveSlot = "slot.drive";
    private const double SmallerCage = BayWidth - Margin;
    private const double LongerThanTheCase = CaseSize + CaseSize; // a card with more length than the whole case: its length is free
    private const double RoomierBay = BayWidth + Margin + Margin; // wider than the drive that is too wide for the usual bay

    private static List<MachineProblem> Opening(FittedPart machine, MachineConditions conditions) =>
        machine.Problems(conditions).Where(problem => problem.Kind == OpeningRule.Kind).ToList();

    private static List<MachineProblem> Opening(Dictionary<string, byte[]> models, FittedPart? machine = null, MachineRules? rules = null) =>
        Opening(machine ?? Machine(), Conditions(models, rules));

    // A cage fitted in the bay, with a slot of its own for a drive, placed as the case places its bays.
    private static (FittedPart Machine, Dictionary<string, byte[]> Models) CageIn(byte[] cage)
    {
        var models = GoodModels();
        models[CageId] = cage;
        var fitted = Fitted(WithSlots(CageId, DriveSlotType, (DriveSlot, DriveSlotType)), BaySlot);
        return (Fitted(WithSlots(CaseId, null, (BoardSlot, BoardSlotType), (BaySlot, DriveSlotType)), string.Empty, fitted), models);
    }

    [Fact]
    public void A_drive_wider_than_the_opening_is_an_error_with_the_width_found_and_the_width_allowed()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        var problem = Assert.Single(Opening(models));
        Assert.Equal(new MachineProblem(Drive, OpeningRule.Kind, "is too big for 'slot.bay': its width is 0.170 m, and the opening of a 'drive-test' slot allows 0.150 m", Severity.Error), problem);
    }

    [Fact]
    public void A_drive_exactly_as_wide_as_the_opening_is_not_reported()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth, StandardReach, AnySize);
        Assert.Empty(Opening(models));
    }

    [Fact]
    public void A_drive_taller_or_deeper_than_the_bay_and_a_double_length_card_are_not_reported_because_those_are_free()
    {
        var models = GoodModels();
        models[DriveId] = Model(DriveWidth, CaseSize, CaseSize);
        models[CardId] = Model(AnySize, AnySize, LongerThanTheCase);
        Assert.Empty(Opening(models));
    }

    [Fact]
    public void A_part_of_the_wrong_type_for_its_slot_is_an_error_naming_what_the_slot_takes()
    {
        var problem = Assert.Single(Opening(GoodModels(), Machine(Plain(DriveId, CardSlotType))));
        Assert.Equal("cannot go in 'slot.bay': the slot takes 'drive-test' and test/drive/disk fits 'card-test'", problem.Message);
        Assert.Equal(Severity.Error, problem.Severity);
    }

    [Fact]
    public void A_cage_smaller_than_the_opening_of_the_drives_it_takes_is_an_error()
    {
        var (machine, models) = CageIn(BoxGlb.Box(SmallerCage, AnySize, AnySize, (DriveSlot, QuarterTurnAboutX)));
        var problem = Assert.Single(Opening(models, machine));
        Assert.Equal($"{CageId} (in {BaySlot} of {CaseId})", problem.Part);
        Assert.Equal("is too small for its own slot 'slot.drive': its model is 0.130 m along the width of the 'drive-test' opening, which is 0.150 m", problem.Message);
    }

    [Fact]
    public void A_cage_as_wide_as_the_opening_of_its_drives_is_not_reported()
    {
        var (machine, models) = CageIn(BoxGlb.Box(BayWidth, AnySize, AnySize, (DriveSlot, QuarterTurnAboutX)));
        Assert.Empty(Opening(models, machine));
    }

    [Fact]
    public void A_cage_is_measured_along_the_axis_its_slot_turns_the_width_to()
    {
        var (about, aboutModels) = CageIn(BoxGlb.Box(AnySize, SmallerCage, AnySize, (DriveSlot, QuarterTurnAboutMinusZ)));
        Assert.Contains("0.130 m along the width", Assert.Single(Opening(aboutModels, about)).Message);
        var (other, otherModels) = CageIn(BoxGlb.Box(AnySize, AnySize, SmallerCage, (DriveSlot, QuarterTurnAboutY)));
        Assert.Contains("0.130 m along the width", Assert.Single(Opening(otherModels, other)).Message);
        var (roomy, roomyModels) = CageIn(BoxGlb.Box(AnySize, BayWidth, AnySize, (DriveSlot, QuarterTurnAboutMinusZ)));
        Assert.Empty(Opening(roomyModels, roomy));
    }

    [Fact]
    public void The_opening_comes_from_the_data_so_changing_the_data_changes_the_answer()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        Assert.Single(Opening(models));
        Assert.Empty(Opening(models, rules: Rules(bayWidth: RoomierBay)));
    }

    [Fact]
    public void A_part_fitted_in_a_slot_its_holder_does_not_have_is_an_error()
    {
        var machine = Fitted(WithSlots(CaseId, null), string.Empty, Fitted(Plain(DriveId, DriveSlotType), "slot.nowhere"));
        var problem = Assert.Single(Opening(GoodModels(), machine));
        Assert.Equal("is fitted in 'slot.nowhere', which test/case/tower does not have", problem.Message);
    }

    [Fact]
    public void A_slot_type_the_rules_have_no_data_for_is_an_error_for_the_slot_and_for_the_part_in_it()
    {
        var rules = MachineRules.Parse("""{ "touchAllowance": 0.001, "containers": [], "slotTypes": { "board-test": { "opening": {} }, "drive-test": { "opening": {} } } }""").Value;
        var messages = Opening(GoodModels(), rules: rules).Select(problem => problem.Message).ToList();
        Assert.Equal(
            [
                "has the slot 'slot.card' for 'card-test' parts, which the machine rules have no data for",
                "is fitted in a 'card-test' slot, which the machine rules have no data for",
            ],
            messages);
    }

    [Fact]
    public void A_part_with_no_model_cannot_be_measured_and_says_so()
    {
        var models = GoodModels();
        models.Remove(DriveId);
        var problem = Assert.Single(Opening(models));
        Assert.Equal(Drive, problem.Part);
        Assert.Equal("has no model (model.glb) to measure: its size cannot be checked", problem.Message);
        models.Remove(CaseId);
        Assert.Contains(Opening(models), found => found.Part == CaseId);
    }

    [Fact]
    public void A_case_with_no_slots_and_no_model_has_nothing_to_measure()
    {
        Assert.Empty(Opening(Fitted(Plain(CaseId, null), string.Empty), Conditions(new Dictionary<string, byte[]>())));
    }

    [Fact]
    public void A_slot_in_the_data_with_no_point_in_the_model_is_an_error()
    {
        var models = GoodModels();
        models[CaseId] = BoxGlb.Box(CaseSize, CaseSize, CaseSize, (BoardSlot, null));
        var problem = Assert.Single(Opening(models));
        Assert.Equal("has the slot 'slot.bay' in its data but its model has no such point", problem.Message);
    }

    [Fact]
    public void A_good_machine_has_no_opening_problem()
    {
        Assert.Empty(Opening(GoodModels()));
    }
}
