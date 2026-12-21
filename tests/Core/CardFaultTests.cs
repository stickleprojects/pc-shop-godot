using PcShop.Domain.Parts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PcShop.Core.Bios;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using Xunit;

namespace PcShop.Core.Tests;

public class CardFaultTests
{
    // A card fault defined here, not in the game: the card passes but gives no picture. Adding it changes nothing else.
    private sealed class NoPictureFault : CardFault
    {
        public override StageAnswer Apply(StageAnswer healthy) => healthy with { ShowsPicture = false };
    }

    // Where the faults are made and named: the fault classes' own files, the card (which has the shared dead card) and the reader of the job data.
    private static bool MayKnowFaults(string file) => Path.GetFileName(file) is var name && (name.Contains("Fault", StringComparison.Ordinal) || name is "Card.cs" or "ShopData.cs" or "PartShape.cs");

    // The names a source would use for a concrete fault: each fault class of the game and its data id, and the lookup by id.
    private static List<string> FaultNames()
    {
        var faults = typeof(CardFault).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(CardFault))).ToList();
        var ids = faults.Select(type => type.GetField("Id", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as string).OfType<string>();
        return [.. faults.Select(type => type.Name), .. ids, nameof(CardFaults)];
    }

    private static List<string> KnowersOfFaults(string root)
    {
        var names = FaultNames();
        return SourceWalk.Files(root)
            .Where(file => !MayKnowFaults(file))
            .Where(file => File.ReadAllText(Path.Combine(root, file)) is var text && names.Any(name => text.Contains(name, StringComparison.Ordinal)))
            .ToList();
    }

    [Fact]
    public void A_card_with_no_faults_answers_healthy_and_works()
    {
        Assert.Equal(StageAnswer.Healthy, Card.WorkingVga.Answer());
        Assert.True(Card.WorkingVga.IsWorking);
        Assert.False(Card.WorkingVga.LooksBurnt);
    }

    [Fact]
    public void The_dead_card_loaded_from_its_data_id_does_not_pass_the_video_stage()
    {
        var fault = CardFaults.FromId("dead-card");
        Assert.NotNull(fault);
        var card = new Card(CardKind.Vga, [fault]) { Unit = TestMachines.NewUnit() };
        Assert.Equal(StageAnswer.Dead, card.Answer());
        Assert.False(card.IsWorking);
        Assert.True(card.LooksBurnt);
    }

    [Fact]
    public void The_shared_dead_card_is_a_card_with_the_dead_fault()
    {
        Assert.False(Card.DeadVga.IsWorking);
        Assert.True(Card.DeadVga.LooksBurnt);
        Assert.Equal(StageAnswer.Dead, Card.DeadVga.Answer());
    }

    [Fact]
    public void An_unknown_fault_id_gives_none_and_a_missing_one_is_a_programming_error()
    {
        Assert.Null(CardFaults.FromId("no-such-fault"));
        Assert.Throws<ArgumentNullException>(() => CardFaults.FromId(null!));
    }

    [Fact]
    public void A_new_fault_class_changes_the_checks_with_no_change_to_the_machine()
    {
        var machine = TestMachines.Of(new Card(CardKind.Vga, [new NoPictureFault()]) { Unit = TestMachines.NewUnit() });
        var result = machine.Board().Post();
        Assert.True(result.Boots);
        Assert.False(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Fact]
    public void Faults_apply_in_turn_and_a_fault_that_shows_makes_the_card_look_burnt()
    {
        var card = new Card(CardKind.Vga, [new NoPictureFault(), new DeadCardFault()]) { Unit = TestMachines.NewUnit() };
        Assert.Equal(StageAnswer.Dead, card.Answer());
        Assert.True(card.LooksBurnt);
        Assert.False(new Card(CardKind.Vga, [new NoPictureFault()]) { Unit = TestMachines.NewUnit() }.LooksBurnt);
    }

    [Fact]
    public void The_machine_the_checks_the_slot_and_the_job_know_no_fault()
    {
        Assert.Contains(nameof(DeadCardFault), FaultNames());
        Assert.Contains(DeadCardFault.Id, FaultNames());
        Assert.Empty(KnowersOfFaults(ShopTests.RepoRoot()));
    }

    [Theory]
    [InlineData("src/NewArea/Deep/New.cs", "var x = new DeadCardFault();")]
    [InlineData("tools/NewTool/src/New.cs", "var x = \"dead-card\";")]
    [InlineData("src/Game/New.cs", "CardFaults.FromId(id);")]
    public void A_new_file_that_knows_a_fault_is_found_with_no_list_edited(string path, string line)
    {
        using var tree = new TempSources().With(path, line);
        Assert.Equal([path], KnowersOfFaults(tree.Root));
    }

    [Fact]
    public void The_empty_slot_does_not_pass_and_a_slot_with_a_card_answers_as_the_card()
    {
        var slot = IsaSlot.WithFitted(Card.WorkingVga);
        Assert.Equal(StageAnswer.Healthy, slot.Answer());
        slot.TryRemove(out _);
        Assert.Equal(StageAnswer.Dead, slot.Answer());
    }
}
