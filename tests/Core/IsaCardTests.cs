using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using PcShop.Domain.Parts;
using Xunit;
using static PcShop.Core.Tests.MachineTestData;

namespace PcShop.Core.Tests;

public class IsaCardTests
{
    private static FittedPart Fitted(string kind, params CardFault[] faults) => new(Plain($"base/{kind}/x", "isa"), "slot.isa.1", [], faults);

    [Fact]
    public void A_graphics_card_answers_the_video_stage_and_no_other()
    {
        var answers = AnswersOf(Card.WorkingVga);

        Assert.Equal(StageAnswer.Healthy, answers[PostStage.Video]);
        Assert.All(answers.Where(entry => entry.Key != PostStage.Video), entry => Assert.Null(entry.Value));
    }

    [Fact]
    public void A_dead_graphics_card_answers_dead_and_looks_burnt()
    {
        Assert.Equal(StageAnswer.Dead, AnswersOf(Card.DeadVga)[PostStage.Video]);
        Assert.True(Card.DeadVga.LooksBurnt);
    }

    [Fact]
    public void A_drive_controller_card_answers_no_stage_and_does_not_look_burnt()
    {
        var card = new DriveControllerCard { Unit = TestMachines.NewUnit() };

        Assert.All(AnswersOf(card), entry => Assert.Null(entry.Value));
        Assert.False(card.LooksBurnt);
    }

    [Fact]
    public void The_card_a_part_is_comes_from_its_kind_in_the_one_place_that_makes_cards()
    {
        Assert.IsType<DriveControllerCard>(CardKinds.IsaCardFrom(Fitted(DriveControllerCard.KindId), new UnitIds()));
        Assert.Null(CardKinds.IsaCardFrom(Fitted("sound-card"), new UnitIds()));
        Assert.Throws<System.ArgumentNullException>(() => CardKinds.IsaCardFrom(null!, new UnitIds()));
    }

    // What the card says at each stage, asked through the connection's interface.
    private static Dictionary<PostStage, StageAnswer?> AnswersOf(IIsaCard card) => System.Enum.GetValues<PostStage>().ToDictionary(stage => stage, card.AnswerAt);
}
