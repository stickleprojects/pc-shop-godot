using System;
using System.IO;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class CardFaultTests
{
    // A card fault defined here, not in the game: the card passes but gives no picture. Adding it changes nothing else.
    private sealed class NoPictureFault : CardFault
    {
        public override StageAnswer Apply(StageAnswer healthy) => healthy with { ShowsPicture = false };
    }

    private static readonly string[] CoreSourcesThatMustNotKnowFaults = ["Chassis/Machine.cs", "Bios/PowerOnChecks.cs", "Parts/IsaSlot.cs", "Jobs/Job.cs"];

    private static string CoreSource(string file)
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "PcShop.sln")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return File.ReadAllText(Path.Combine(dir ?? throw new InvalidOperationException("PcShop.sln not found"), "src", "Core", file));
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
        var card = new Card(CardKind.Vga, [fault]);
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
        var machine = TestMachines.Of(new Card(CardKind.Vga, [new NoPictureFault()]));
        var result = machine.Post();
        Assert.True(result.Boots);
        Assert.False(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Fact]
    public void Faults_apply_in_turn_and_a_fault_that_shows_makes_the_card_look_burnt()
    {
        var card = new Card(CardKind.Vga, [new NoPictureFault(), new DeadCardFault()]);
        Assert.Equal(StageAnswer.Dead, card.Answer());
        Assert.True(card.LooksBurnt);
        Assert.False(new Card(CardKind.Vga, [new NoPictureFault()]).LooksBurnt);
    }

    [Fact]
    public void The_machine_the_checks_the_slot_and_the_job_know_no_fault()
    {
        foreach (var file in CoreSourcesThatMustNotKnowFaults)
        {
            var text = CoreSource(file);
            Assert.DoesNotContain("DeadCardFault", text);
            Assert.DoesNotContain("dead-card", text);
            Assert.False(text.Contains("CardFaults", StringComparison.Ordinal), file);
        }
    }

    [Fact]
    public void The_empty_slot_does_not_pass_and_a_slot_with_a_card_answers_as_the_card_whether_or_not_it_is_screwed()
    {
        var slot = IsaSlot.WithFitted(Card.WorkingVga);
        Assert.Equal(StageAnswer.Healthy, slot.Answer());
        slot.TryUnscrew();
        Assert.Equal(StageAnswer.Healthy, slot.Answer());
        slot.TryRemove(out _);
        Assert.Equal(StageAnswer.Dead, slot.Answer());
    }
}
