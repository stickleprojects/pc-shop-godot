using System;
using System.Collections.Generic;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Bios;
using Xunit;

namespace PcShop.Core.Tests;

public class PowerOnChecksTests
{
    private const bool CoverOff = true;

    private static readonly PostStage[] InOrder = [PostStage.Power, PostStage.Cpu, PostStage.Memory, PostStage.Video, PostStage.Drives];

    // Runs the checks over the machine, recording each stage that is asked.
    private static (PostResult Result, List<PostStage> Asked) RunRecording(Machine machine)
    {
        var asked = new List<PostStage>();
        var result = PowerOnChecks.Run(
            stage =>
            {
                asked.Add(stage);
                return machine.Board().AnswerAt(stage);
            },
            machine.Chassis.HardDisks);
        return (result, asked);
    }

    private static Machine WithoutCard()
    {
        var machine = TestMachines.Of(Card.DeadVga);
        machine.Unscrew();
        machine.TryPull(TestMachines.CardConnector, out _);
        return machine;
    }

    [Fact]
    public void The_stages_are_power_cpu_memory_video_drives_in_that_order()
    {
        Assert.Equal(InOrder, PowerOnChecks.Stages);
    }

    [Fact]
    public void A_healthy_machine_is_asked_all_five_stages_in_order_and_boots()
    {
        var (result, asked) = RunRecording(TestMachines.Of(Card.WorkingVga));
        Assert.Equal(InOrder, asked);
        Assert.True(result.Boots);
        Assert.Null(result.StoppedAt);
        Assert.True(result.ShowsPicture);
        Assert.Equal(BeepKind.GoodBoot, result.Beep);
    }

    [Fact]
    public void The_dead_card_stops_the_checks_at_video_and_the_drives_are_not_asked()
    {
        var (result, asked) = RunRecording(TestMachines.Of(Card.DeadVga));
        Assert.Equal([PostStage.Power, PostStage.Cpu, PostStage.Memory, PostStage.Video], asked);
        Assert.Equal(new PostResult(PostStage.Video, false, BeepKind.VideoFault, null), result);
        Assert.False(result.Boots);
    }

    [Fact]
    public void No_card_gives_the_same_stop_as_the_dead_card()
    {
        var (result, asked) = RunRecording(WithoutCard());
        Assert.Equal([PostStage.Power, PostStage.Cpu, PostStage.Memory, PostStage.Video], asked);
        Assert.Equal(RunRecording(TestMachines.Of(Card.DeadVga)).Result, result);
    }

    [Fact]
    public void The_drives_stage_finds_the_first_jobs_hard_disk_and_starts_from_it()
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        var result = PowerOnChecks.Run(machine.Board().AnswerAt, machine.Chassis.HardDisks);
        Assert.Equal(TestMachines.OneDisk[0], result.StartsFrom);
    }

    [Fact]
    public void A_machine_starts_from_the_first_of_its_drives()
    {
        var first = new HardDisk(TestMachines.ShippedDiskMegabytes) { Unit = TestMachines.NewUnit() };
        var second = new HardDisk(TestMachines.ShippedDiskMegabytes + 1) { Unit = TestMachines.NewUnit() };
        var result = PowerOnChecks.Run(_ => StageAnswer.Healthy, [first, second]);
        Assert.Same(first, result.StartsFrom);
    }

    [Theory]
    [InlineData(PostStage.Power)]
    [InlineData(PostStage.Cpu)]
    [InlineData(PostStage.Memory)]
    [InlineData(PostStage.Drives)]
    public void A_fatal_fault_at_a_stage_stops_the_checks_there_and_nothing_boots(PostStage failing)
    {
        var machine = TestMachines.Of(Card.WorkingVga);
        var asked = new List<PostStage>();
        var result = PowerOnChecks.Run(
            stage =>
            {
                asked.Add(stage);
                return stage == failing ? StageAnswer.Dead : machine.Board().AnswerAt(stage);
            },
            machine.Chassis.HardDisks);
        Assert.Equal(failing, asked[^1]);
        Assert.Equal(failing, result.StoppedAt);
        Assert.Equal(Array.IndexOf(InOrder, failing) + 1, asked.Count);
        Assert.False(result.Boots);
        Assert.False(result.ShowsPicture);
        Assert.Null(result.StartsFrom);
        Assert.Null(result.Beep);
    }

    [Fact]
    public void A_stage_that_passes_without_a_picture_boots_without_one()
    {
        var result = PowerOnChecks.Run(stage => stage == PostStage.Video ? new StageAnswer(true, false) : StageAnswer.Healthy, TestMachines.OneDisk);
        Assert.True(result.Boots);
        Assert.False(result.ShowsPicture);
    }

    [Fact]
    public void A_missing_question_or_drive_list_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => PowerOnChecks.Run(null!, TestMachines.OneDisk));
        Assert.Throws<ArgumentNullException>(() => PowerOnChecks.Run(_ => StageAnswer.Healthy, null!));
    }
}
