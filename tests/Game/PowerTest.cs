using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R4 (AC5): a click on the red rocker with no tool in hand switches the machine on, cover on or off, and a second click switches it off.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PowerTest
{
    [TestCase]
    public async Task A_click_on_the_rocker_switches_on_with_the_cover_on_and_the_next_click_switches_off()
    {
        var runner = ISceneRunner.Load(MainScene);
        var machine = BenchOf(runner).Shop.Machine;
        AssertThat(machine.IsPoweredOn).IsFalse();
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task A_click_on_the_rocker_switches_on_with_the_cover_off_too()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        await TakeScrewsOut(runner);
        bench.CoverControl.State.Drag(bench.CoverControl.State.Travel, locked: false);
        AssertThat(bench.CoverControl.State.IsClosed).IsFalse();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task With_the_screwdriver_chosen_a_click_on_the_rocker_does_nothing()
    {
        var runner = ISceneRunner.Load(MainScene);
        await ChooseScrewdriver(runner);
        await ClickPowerSwitch(runner);
        AssertThat(BenchOf(runner).Shop.Machine.IsPoweredOn).IsFalse();
        AssertThat(BenchOf(runner).Sound.Log.Entries.Count).IsEqual(0);
        runner.Dispose();
    }

    [TestCase]
    public async Task A_click_on_empty_bench_does_not_switch_it_on()
    {
        var runner = ISceneRunner.Load(MainScene);
        await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench);
        AssertThat(BenchOf(runner).Shop.Machine.IsPoweredOn).IsFalse();
        runner.Dispose();
    }

    [TestCase]
    public async Task Switching_off_blanks_a_booted_screen_and_a_new_boot_starts_the_screen_again()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        FitWorkingCard(bench.Shop.Machine);
        var post = bench.Shop.Data.Post;
        await ClickPowerSwitch(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Slack, "the POST screen to start");
        await ClickPowerSwitch(runner);
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
        await ClickPowerSwitch(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Beyond(post.CountSeconds), "the POST screen to start again");
        AssertThat(bench.MonitorDisplay.Text.Contains(post.Prompt)).OverrideFailureMessage("the screen jumped to its end instead of starting again").IsFalse();
        runner.Dispose();
    }
}
