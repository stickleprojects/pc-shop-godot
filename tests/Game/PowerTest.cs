using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R4 (AC10, AC11): a click on the red rocker, with the hand or the screwdriver, switches the machine on, cover on or off, and a second click switches it off.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PowerTest
{
    [TestCase]
    public async Task A_click_on_the_rocker_switches_on_with_the_cover_on_and_the_next_click_switches_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var machine = BenchOf(runner).Shop.Machine;
        AssertThat(machine.IsPoweredOn).IsFalse();
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsFalse();
    }

    [TestCase]
    public async Task A_click_on_the_rocker_switches_on_with_the_cover_off_too()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeScrewsOut(runner);
        bench.CoverControl.State.Drag(bench.CoverControl.State.Travel, locked: false);
        AssertThat(bench.CoverControl.State.IsClosed).IsFalse();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
    }

    [TestCase]
    public async Task With_the_screwdriver_chosen_a_click_on_the_rocker_switches_on_and_the_next_click_switches_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await ChooseScrewdriver(runner);
        var machine = BenchOf(runner).Shop.Machine;
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsTrue();
        FinishStartUp(runner);
        AssertThat(BenchOf(runner).Sound.Log.Entries.Count).IsGreater(0);
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsFalse();
        AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(Tool.Screwdriver);
    }

    [TestCase]
    public async Task A_click_on_empty_bench_does_not_switch_it_on()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench);
        AssertThat(BenchOf(runner).Shop.Machine.IsPoweredOn).IsFalse();
    }

    [TestCase]
    public async Task Switching_off_blanks_a_booted_screen_and_a_new_boot_starts_the_screen_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        FitWorkingCard(bench.Shop.Machine);
        var post = bench.Shop.Data.Post;
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Slack, "the POST screen to start");
        await ClickPowerSwitch(runner);
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Beyond(post.CountSeconds), "the POST screen to start again");
        AssertThat(bench.MonitorDisplay.Text.Contains(post.Prompt)).OverrideFailureMessage("the screen jumped to its end instead of starting again").IsFalse();
    }

    // Holds the time the switch passes to the machine, so that what a test looks at straight after a click cannot be overtaken by a slow frame.
    private static void HoldTime(Bench bench) => bench.Power.SetProcess(false);

    private static void ReleaseTime(Bench bench) => bench.Power.SetProcess(true);

    // Chosen, not derived: the least share of the start-up delay that must really pass between letting the time go and the checks; generous, and no upper limit, so a slow runner cannot fail it.
    private const double LeastShareOfDelay = 0.5;

    [TestCase]
    public async Task With_the_dead_card_the_fan_and_LED_come_on_at_once_and_the_beep_comes_only_after_the_real_delay()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        HoldTime(bench);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan at once").IsTrue();
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).OverrideFailureMessage("the LED at once").IsEqual(PowerLights.Green);
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep during the delay").IsEqual(0);
        AssertThat(HudOf(runner).Captions.Visible).IsFalse();
        AssertThat(machine.IsStartingUp).IsTrue();
        var released = System.Diagnostics.Stopwatch.StartNew();
        ReleaseTime(bench);
        await WaitForChecks(runner);
        AssertThat(released.Elapsed.TotalSeconds).OverrideFailureMessage("the checks came too soon after the switch-on").IsGreaterEqual(machine.StartUpSeconds * LeastShareOfDelay);
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("the beep after the delay").IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.VideoFault));
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task With_the_working_card_the_screen_text_comes_only_after_the_real_delay()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        FitWorkingCard(bench.Shop.Machine);
        HoldTime(bench);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan at once").IsTrue();
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).OverrideFailureMessage("the LED at once").IsEqual(PowerLights.Green);
        AssertThat(PowerLights.ColourOf(bench.Lights.MonitorLamp)).OverrideFailureMessage("amber in the delay").IsEqual(PowerLights.Amber);
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep during the delay").IsEqual(0);
        AssertThat(bench.MonitorDisplay.Text).OverrideFailureMessage("no text during the delay").IsEqual(string.Empty);
        var released = System.Diagnostics.Stopwatch.StartNew();
        ReleaseTime(bench);
        await WaitForChecks(runner);
        AssertThat(released.Elapsed.TotalSeconds).OverrideFailureMessage("the checks came too soon after the switch-on").IsGreaterEqual(bench.Shop.Machine.StartUpSeconds * LeastShareOfDelay);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.GoodBoot));
        AssertThat(bench.MonitorDisplay.Text.Length).OverrideFailureMessage("the memory count has started").IsGreater(0);
        AssertThat(PowerLights.ColourOf(bench.Lights.MonitorLamp)).OverrideFailureMessage("green with the picture").IsEqual(PowerLights.Green);
    }

    [TestCase]
    public async Task Switching_off_during_the_delay_stops_the_fan_and_nothing_sounds_afterwards_and_switching_on_again_waits_a_full_delay()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        FitWorkingCard(machine);
        HoldTime(bench);
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsStartingUp).OverrideFailureMessage("the checks have not run yet").IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsPoweredOn).IsFalse();
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan stops").IsFalse();
        ReleaseTime(bench);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Wait.Until(runner, () => clock.Elapsed.TotalSeconds >= machine.StartUpSeconds, TestTimings.Beyond(machine.StartUpSeconds), "the time the cancelled delay would have taken");
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep after a cancel").IsEqual(0);
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);

        HoldTime(bench);
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsStartingUp).OverrideFailureMessage("a new delay starts").IsTrue();
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("not checked at once").IsEqual(0);
        ReleaseTime(bench);
        await WaitForChecks(runner);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
    }
}
