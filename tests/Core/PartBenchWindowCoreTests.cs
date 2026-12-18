using System;
using System.Collections.Generic;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>R14 (change 0028): what the test bench window does with the mouse and the keys, as game logic: the turn and its limits, and the stepping through the start-up answers.</summary>
public class PartBenchWindowCoreTests
{
    private static readonly IReadOnlyList<StageFact> Stages =
    [
        new(PostStage.Power, true, false, false),
        new(PostStage.Cpu, true, false, false),
        new(PostStage.Memory, true, false, false),
        new(PostStage.Video, false, false, true),
        new(PostStage.Drives, true, false, false),
    ];

    // Chosen, not derived: a drag of a plausible length in pixels, a long drag and a drag far longer than the whole turn or tip.
    private const double Drag = 100;
    private const double LongDrag = 2000;
    private const double HugeDrag = 1_000_000;

    // Degrees in a whole turn, and the places the doubles are compared to.
    private const double FullTurn = 360;
    private const int Places = 6;

    // The index of the stage that stops the checks in Stages, and the one before the last.
    private const int VideoIndex = 3;

    [Fact]
    public void A_sideways_drag_turns_the_part_at_the_games_own_scale()
    {
        var turn = new PartTurn();
        turn.Drag(Drag, 0);
        Assert.Equal(Drag * OrbitView.DegreesPerPixelTurn, turn.Yaw, Places);
        Assert.Equal(0, turn.Pitch);
    }

    [Fact]
    public void The_yaw_wraps_round_in_both_directions()
    {
        var turn = new PartTurn();
        turn.Drag(-Drag, 0);
        Assert.Equal(FullTurn - (Drag * OrbitView.DegreesPerPixelTurn), turn.Yaw, Places);
        turn.Drag(LongDrag, 0);
        Assert.InRange(turn.Yaw, 0, FullTurn - double.Epsilon);
    }

    [Fact]
    public void A_drag_up_or_down_tips_the_part_but_never_past_the_limit()
    {
        var turn = new PartTurn();
        turn.Drag(0, Drag);
        Assert.Equal(Drag * OrbitView.DegreesPerPixelTilt, turn.Pitch, Places);
        turn.Drag(0, HugeDrag);
        Assert.Equal(PartTurn.PitchLimit, turn.Pitch);
        turn.Drag(0, -HugeDrag);
        Assert.Equal(-PartTurn.PitchLimit, turn.Pitch);
    }

    [Fact]
    public void The_stepper_starts_at_the_first_stage_and_shows_the_reports_own_line()
    {
        var stepper = new StageStepper(Stages);
        Assert.Equal(0, stepper.Index);
        Assert.Equal(Stages.Count, stepper.Count);
        Assert.Equal(PartReportText.StageLine(Stages, 0), stepper.Line);
        Assert.StartsWith("Power: ", stepper.Line, StringComparison.Ordinal);
    }

    [Fact]
    public void Stepping_goes_on_and_back_one_stage_and_stops_at_each_end()
    {
        var stepper = new StageStepper(Stages);
        Assert.False(stepper.Previous());
        Assert.Equal(0, stepper.Index);
        for (var i = 1; i < Stages.Count; i++)
        {
            Assert.True(stepper.Next());
            Assert.Equal(i, stepper.Index);
        }

        Assert.False(stepper.Next());
        Assert.Equal(Stages.Count - 1, stepper.Index);
        var last = stepper.Index;
        Assert.True(stepper.Previous());
        Assert.Equal(last - 1, stepper.Index);
    }

    [Fact]
    public void A_stage_after_one_that_stops_the_checks_is_not_reached()
    {
        var stepper = new StageStepper(Stages);
        while (stepper.Next())
        {
        }

        Assert.Contains("not reached", stepper.Line, StringComparison.Ordinal);
        Assert.Contains("the checks stop here", PartReportText.StageLine(Stages, VideoIndex), StringComparison.Ordinal);
    }

    [Fact]
    public void A_stepper_needs_at_least_one_stage()
    {
        Assert.Throws<ArgumentException>(() => new StageStepper([]));
        Assert.Throws<ArgumentNullException>(() => new StageStepper(null!));
        Assert.Throws<ArgumentNullException>(() => PartReportText.StageLine(null!, 0));
    }
}
