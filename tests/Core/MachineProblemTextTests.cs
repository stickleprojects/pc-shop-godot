using System;
using System.Collections.Generic;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC3 (R3): each kind of finding names the part, the slot, and the size found against the size allowed, in the exact words the command prints.</summary>
public class MachineProblemTextTests
{
    private const string Drive = $"{DriveId} (in {BaySlot} of {CaseId})";

    private static string Printed(Dictionary<string, byte[]> models, FittedPart machine) =>
        MachineReport.Of("machine", machine.Problems(Conditions(models))).Text;

    [Fact]
    public void A_drive_too_wide_is_printed_with_the_part_the_slot_and_both_widths()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        Assert.Equal(
            string.Join(Environment.NewLine, "machine: 1 error, 0 notes", $"error: {Drive} is too big for 'slot.bay': its width is 0.170 m, and the opening of a 'drive-test' slot allows 0.150 m"),
            Printed(models, Machine()));
    }

    [Fact]
    public void A_drive_larger_than_standard_is_printed_as_a_note_with_each_size_against_the_standard()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth, DeepReach, AnySize);
        Assert.Equal(
            string.Join(Environment.NewLine, "machine: 0 errors, 1 note", $"note: {Drive} is larger than the standard size for a 'drive-test' slot: its width is 0.150 m against 0.140 m, its reach is 0.220 m against 0.200 m"),
            Printed(models, Machine()));
    }

    [Fact]
    public void A_part_of_the_wrong_type_is_printed_with_what_the_slot_takes_and_what_the_part_fits()
    {
        Assert.Contains($"error: {Drive} cannot go in 'slot.bay': the slot takes 'drive-test' and test/drive/disk fits 'card-test'", Printed(GoodModels(), Machine(Plain(DriveId, CardSlotType))));
    }

    [Fact]
    public void A_missing_model_is_printed_naming_the_part_and_the_file_to_add()
    {
        var models = GoodModels();
        models.Remove(DriveId);
        Assert.Contains($"error: {Drive} has no model (model.glb) to measure", Printed(models, Machine()));
    }
}
