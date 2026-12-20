using System;
using System.Collections.Generic;
using PcShop.Core.Bios;
using Xunit;
using PcShop.Tools;

namespace PcShop.Tools.Tests;

/// <summary>R14 (change 0028): what the test bench window does with the mouse and the keys, as game logic: stepping through the start-up answers.</summary>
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

    // The index of the stage that stops the checks in Stages, and the one before the last.
    private const int VideoIndex = 3;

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
