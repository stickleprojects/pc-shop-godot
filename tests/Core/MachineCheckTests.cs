using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

/// <summary>AC1, AC2, AC13 (R1, R2, R8, R13): a machine is asked for its problems, each part asks the parts in it, and a new rule is added without changing any existing one.</summary>
public class MachineCheckTests
{
    private const string Mark = "test-rule";

    // A rule that exists only in the tests: it finds fault with any part whose kind is "card".
    private sealed class NoCardsRule : IMachineRule
    {
        public bool Applies(FittedPart part) => part.Part.Kind == "card";

        public IEnumerable<MachineProblem> Problems(FittedPart part, MachineConditions conditions) =>
            [new MachineProblem(conditions.NameOf(part), Mark, "is a card, which the test does not want", Severity.Error)];
    }

    [Fact]
    public void A_well_formed_machine_has_no_problems()
    {
        Assert.Empty(Machine().Problems(Conditions(GoodModels())));
    }

    [Fact]
    public void A_machine_with_one_deliberate_fault_has_that_one_problem()
    {
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        var problem = Assert.Single(Machine().Problems(Conditions(models)));
        Assert.Equal(Severity.Error, problem.Severity);
        Assert.StartsWith(DriveId, problem.Part, StringComparison.Ordinal);
    }

    [Fact]
    public void A_problem_three_levels_down_is_found_when_the_case_is_asked()
    {
        var card = Fitted(Plain(CardId, DriveSlotType), CardSlot);
        var board = Fitted(WithSlots(BoardId, BoardSlotType, (CardSlot, CardSlotType)), BoardSlot, card);
        var machine = Fitted(WithSlots(CaseId, null, (BoardSlot, BoardSlotType)), string.Empty, board);
        var problem = Assert.Single(machine.Problems(Conditions(GoodModels())));
        Assert.Equal($"{CardId} (in {CardSlot} of {BoardId})", problem.Part);
    }

    [Fact]
    public void A_machine_with_a_dead_graphics_card_but_put_together_properly_has_no_problems()
    {
        var machine = Machine();
        var dead = machine.Parts[0].Parts[0] with { Faults = [new DeadCardFault()] };
        var board = machine.Parts[0] with { Parts = [dead] };
        var broken = machine with { Parts = [board, machine.Parts[1]] };
        Assert.IsType<DeadCardFault>(Assert.Single(broken.Parts[0].Parts[0].Faults));
        Assert.Empty(broken.Problems(Conditions(GoodModels())));
    }

    [Fact]
    public void A_part_in_no_machine_is_not_reported()
    {
        var loose = Fitted(Plain(CardId, DriveSlotType), CardSlot);
        Assert.Empty(loose.Problems(Conditions(GoodModels())));
        Assert.Empty(Machine().Problems(Conditions(GoodModels())));
    }

    [Fact]
    public void A_new_kind_of_problem_is_a_new_rule_in_the_list_and_nothing_else_changes()
    {
        var conditions = Conditions(GoodModels()).With(new NoCardsRule());
        var problem = Assert.Single(Machine().Problems(conditions));
        Assert.Equal(Mark, problem.Kind);
        Assert.Equal($"{CardId} (in {CardSlot} of {BoardId})", problem.Part);
        Assert.Empty(Machine().Problems(Conditions(GoodModels())));
        Assert.Throws<ArgumentNullException>(() => conditions.With(null!));
    }

    [Fact]
    public void Nothing_is_stored_so_a_part_fixed_and_asked_again_has_no_problem()
    {
        var machine = Machine();
        var models = GoodModels();
        models[DriveId] = Model(BayWidth + Margin, StandardReach, AnySize);
        Assert.Single(machine.Problems(Conditions(models)));
        Assert.Single(machine.Problems(Conditions(models)));
        models[DriveId] = Model(DriveWidth, StandardReach, AnySize);
        Assert.Empty(machine.Problems(Conditions(models)));
    }

    [Fact]
    public void A_part_is_named_by_its_id_and_where_it_is_fitted()
    {
        var conditions = Conditions(GoodModels());
        var machine = Machine();
        Assert.Equal(CaseId, conditions.NameOf(machine));
        Assert.Equal($"{DriveId} (in {BaySlot} of {CaseId})", conditions.Within(machine).NameOf(machine.Parts[1]));
        Assert.Equal(DriveSlotType, conditions.Within(machine).SlotTakes(machine.Parts[1]));
        Assert.Null(conditions.SlotTakes(machine));
        Assert.Throws<ArgumentNullException>(() => conditions.NameOf(null!));
        Assert.Throws<ArgumentNullException>(() => conditions.SlotTakes(null!));
        Assert.Throws<ArgumentNullException>(() => machine.Problems(null!));
    }

    [Fact]
    public void The_shipped_jobs_hard_disk_has_no_note_and_its_drive_cage_has_the_one_larger_than_standard_note()
    {
        var rules = MachineRules.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "machine_rules.json"))).Value;
        var conditions = MachineConditions.Standard(rules, id =>
            GlbBounds.Read(File.ReadAllBytes(Path.Combine(TestParts.Shipped, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "model.glb")), id).Value);
        var all = ShopTests.Shipped().Parts.Build.Problems(conditions).ToList();
        Assert.DoesNotContain(all, found => found.Part.StartsWith("base/hard-disk", StringComparison.Ordinal));
        var note = Assert.Single(all, found => found.Kind == SizeNoteRule.Kind && found.Part.StartsWith("base/drive-cage", StringComparison.Ordinal));
        Assert.Equal(Severity.Note, note.Severity);
        Assert.Equal("base/drive-cage/cage525 (in slot.bay_525_upper of base/case/at-desktop)", note.Part);
        Assert.Equal(
            "is larger than the standard size for a 'drive-5.25' slot: its width is 0.150 m against 0.146 m, its height is 0.104 m against 0.041 m",
            note.Message);
    }
}
