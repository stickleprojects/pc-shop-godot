using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Boot;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Boot;

/// <summary>
/// The power state is visible (R3, R4, R6, R7, R10): the case's power LED, its hard disk LED and the monitor's light follow the machine, each with a
/// material of its own, are named on hover, and the screen agrees with the monitor light.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PowerLightsTest
{
    // The lit colour's own channel must lead the others by at least this much (a green LED is green, not grey): of 0 to 1.
    private const float LeadingChannelMargin = 0.2f;

    private static PowerLights LightsOf(ISceneRunner runner) => BenchOf(runner).Lights;

    private static async Task<string?> HoverLabel(ISceneRunner runner, Node3D part)
    {
        // as HoverTest does: the scene needs some frames drawn before the picker sees anything
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var at = await ShowPart(runner, part) ?? throw new System.InvalidOperationException($"no view shows {part.Name}");
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return PickerOf(runner).HoveredLabel;
    }

    [TestCase]
    public async Task The_power_LED_is_green_and_named_Power_LED_on_hover_with_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var led = LightsOf(runner).PowerLed;
        await ClickPowerSwitch(runner);
        var colour = PowerLights.ColourOf(led);
        AssertThat(colour.G - colour.R).IsGreaterEqual(LeadingChannelMargin);
        AssertThat(colour.G - colour.B).IsGreaterEqual(LeadingChannelMargin);
        AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(Tool.Hand);
        AssertThat(await HoverLabel(runner, led)).IsEqual("Power LED");
    }

    [TestCase]
    public async Task Clicks_on_the_switch_light_the_LED_and_then_darken_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var lights = LightsOf(runner);
        var dark = PowerLights.ColourOf(lights.PowerLed);
        AssertThat(dark).IsEqual(PowerLights.Dark);
        await ClickPowerSwitch(runner);
        AssertThat(PowerLights.ColourOf(lights.PowerLed)).IsEqual(PowerLights.Green);
        await ClickPowerSwitch(runner);
        AssertThat(PowerLights.ColourOf(lights.PowerLed)).IsEqual(PowerLights.Dark);
    }

    private static double PostSeconds(Bench bench)
    {
        var post = bench.Shop.Data.Post;
        return post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
    }

    // The disk LED's colour on every poll for the game's whole POST screen, and once more after it (the prompt is up by then).
    private static async Task<List<Color>> WatchDiskLed(ISceneRunner runner, double seconds)
    {
        var disk = LightsOf(runner).DiskLed;
        var seen = new List<Color>();
        var clock = Stopwatch.StartNew();
        await Wait.Until(
            runner,
            () =>
            {
                seen.Add(PowerLights.ColourOf(disk));
                return clock.Elapsed.TotalSeconds * Engine.TimeScale >= seconds;
            },
            TestTimings.Beyond(seconds),
            "the watch to end");
        return seen;
    }

    [TestCase]
    public async Task The_hard_disk_LED_flickers_in_a_real_start_up_and_is_dark_once_the_prompt_is_up()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Sampled);
        var bench = BenchOf(runner);
        FitWorkingCard(bench.Shop.Machine);
        await ClickPowerSwitch(runner);
        var seen = await WatchDiskLed(runner, bench.Shop.Machine.StartUpSeconds + PostSeconds(bench));
        AssertThat(seen.Contains(PowerLights.Green)).OverrideFailureMessage("never lit").IsTrue();
        AssertThat(seen.Contains(PowerLights.Dark)).OverrideFailureMessage("never dark").IsTrue();
        AssertThat(bench.MonitorDisplay.Text.EndsWith(bench.Shop.Data.Post.Prompt, System.StringComparison.Ordinal)).OverrideFailureMessage("no prompt yet").IsTrue();
        AssertThat(seen.Last(colour => colour != PowerLights.Dark) == PowerLights.Green).IsTrue();
        AssertThat(PowerLights.ColourOf(LightsOf(runner).DiskLed)).OverrideFailureMessage("lit with the prompt up").IsEqual(PowerLights.Dark);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(PowerLights.ColourOf(LightsOf(runner).DiskLed)).IsEqual(PowerLights.Dark);
    }

    [TestCase]
    public async Task The_hard_disk_LED_is_dark_throughout_with_the_dead_card_with_no_card_and_with_the_power_off()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var watch = bench.Shop.Machine.StartUpSeconds + PostSeconds(bench);
        AssertThat((await WatchDiskLed(runner, PostSeconds(bench))).All(c => c == PowerLights.Dark)).OverrideFailureMessage("lit with the power off").IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat((await WatchDiskLed(runner, watch)).All(c => c == PowerLights.Dark)).OverrideFailureMessage("lit with the dead card").IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.TryUnscrew(coverOff: true)).IsNull();
        AssertThat(bench.Shop.Machine.TryPull(coverOff: true, out _)).IsNull();
        await ClickPowerSwitch(runner);
        AssertThat((await WatchDiskLed(runner, watch)).All(c => c == PowerLights.Dark)).OverrideFailureMessage("lit with no card").IsTrue();
    }

    [TestCase]
    public async Task The_hard_disk_LED_goes_dark_when_the_power_is_switched_off_in_the_middle_of_a_flicker()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Sampled);
        var bench = BenchOf(runner);
        var disk = LightsOf(runner).DiskLed;
        FitWorkingCard(bench.Shop.Machine);
        await ClickPowerSwitch(runner);
        await Wait.Until(runner, () => PowerLights.ColourOf(disk) == PowerLights.Green, TestTimings.Beyond(bench.Shop.Machine.StartUpSeconds + PostSeconds(bench)), "the disk LED to light");
        bench.Power.Toggle();
        AssertThat(PowerLights.ColourOf(disk)).OverrideFailureMessage("still lit at once after power off").IsEqual(PowerLights.Dark);
        AssertThat((await WatchDiskLed(runner, PostSeconds(bench))).All(c => c == PowerLights.Dark)).OverrideFailureMessage("lit after power off").IsTrue();
    }

    [TestCase]
    public async Task The_hard_disk_LED_is_dark_in_every_state_and_named_Hard_disk_LED_on_hover()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var disk = LightsOf(runner).DiskLed;
        AssertThat(PowerLights.ColourOf(disk)).IsEqual(PowerLights.Dark);
        AssertThat(await HoverLabel(runner, disk)).OverrideFailureMessage("before any change").IsEqual("Hard disk LED");
        bench.Power.Toggle();
        AssertThat(PowerLights.ColourOf(disk)).OverrideFailureMessage("lit with the dead card").IsEqual(PowerLights.Dark);
        bench.Power.Toggle();
        bench.Shop.Machine.TryUnscrew(coverOff: true);
        bench.Shop.Machine.TryPull(coverOff: true, out _);
        bench.Power.Toggle();
        AssertThat(PowerLights.ColourOf(disk)).OverrideFailureMessage("lit with no card").IsEqual(PowerLights.Dark);
        bench.Power.Toggle();
        FitWorkingCardInto(bench.Shop.Machine);
        bench.Power.Toggle();
        AssertThat(PowerLights.ColourOf(disk)).OverrideFailureMessage("lit with the working card").IsEqual(PowerLights.Dark);
        bench.Power.Toggle();
        AssertThat(PowerLights.ColourOf(disk)).IsEqual(PowerLights.Dark);
        AssertThat(await HoverLabel(runner, disk)).IsEqual("Hard disk LED");
    }

    // The slot is empty here (the previous test pulled the dead card); fitting is the same Core steps as the shared helper without the pull.
    private static void FitWorkingCardInto(Machine machine)
    {
        AssertThat(machine.TryFit(Card.WorkingVga, coverOff: true)).IsNull();
        AssertThat(machine.TryScrew(coverOff: true)).IsNull();
    }

    [TestCase]
    public async Task The_monitor_light_is_named_Monitor_light_on_hover_with_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        AssertThat(await HoverLabel(runner, LightsOf(runner).MonitorLamp)).IsEqual("Monitor light");
    }

    [TestCase]
    public async Task The_monitor_light_follows_the_machine_off_dead_card_swapped_card_off_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var lamp = LightsOf(runner).MonitorLamp;
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("off").IsEqual(PowerLights.Amber);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("on with the dead card").IsEqual(PowerLights.Amber);
        await ClickPowerSwitch(runner);
        await StartAt.CardSwapped(runner);
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("off with the working card").IsEqual(PowerLights.Amber);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.HasPicture).OverrideFailureMessage("no picture during the start-up delay").IsFalse();
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("on with the working card, in the start-up delay").IsEqual(PowerLights.Amber);
        FinishStartUp(runner);
        AssertThat(bench.Shop.Machine.HasPicture).IsTrue();
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("on with the working card").IsEqual(PowerLights.Green);
        await ClickPowerSwitch(runner);
        AssertThat(PowerLights.ColourOf(lamp)).OverrideFailureMessage("off again").IsEqual(PowerLights.Amber);
    }

    [TestCase]
    public async Task With_the_master_bus_muted_the_LED_still_changes()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var master = AudioServer.GetBusIndex("Master");
        var wasMuted = AudioServer.IsBusMute(master);
        AudioServer.SetBusMute(master, true);
        try
        {
            var led = LightsOf(runner).PowerLed;
            AssertThat(PowerLights.ColourOf(led)).IsEqual(PowerLights.Dark);
            await ClickPowerSwitch(runner);
            AssertThat(PowerLights.ColourOf(led)).IsEqual(PowerLights.Green);
            await ClickPowerSwitch(runner);
            AssertThat(PowerLights.ColourOf(led)).IsEqual(PowerLights.Dark);
        }
        finally
        {
            AudioServer.SetBusMute(master, wasMuted);
        }
    }

    [TestCase]
    public void The_three_lamps_have_materials_that_are_different_objects()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var lights = LightsOf(runner);
        var materials = new[] { lights.PowerLed, lights.DiskLed, lights.MonitorLamp }.Select(lamp => lamp.MaterialOverride).ToList();
        AssertThat(materials.All(m => m is StandardMaterial3D)).IsTrue();
        AssertThat(materials.Distinct().Count()).IsEqual(materials.Count);
    }

    [TestCase]
    public async Task The_screen_has_text_exactly_when_the_monitor_light_is_green()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        var lamp = LightsOf(runner).MonitorLamp;

        void Check(string state)
        {
            var green = PowerLights.ColourOf(lamp) == PowerLights.Green;
            var text = bench.MonitorDisplay.Text.Length > 0;
            AssertThat(text).OverrideFailureMessage($"{state}: the light is {(green ? "green" : "amber")} and the screen {(text ? "has" : "has no")} text").IsEqual(green);
        }

        Check("off, dead card");
        bench.Power.Toggle();
        FinishStartUp(runner);
        Check("on, dead card");
        bench.Power.Toggle();

        // a working card seated but not screwed: it still boots, so green and the POST screen
        AssertThat(machine.TryUnscrew(coverOff: true)).IsNull();
        AssertThat(machine.TryPull(coverOff: true, out _)).IsNull();
        AssertThat(machine.TryFit(Card.WorkingVga, coverOff: true)).IsNull();
        bench.Power.Toggle();
        FinishStartUp(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Slack, "the POST screen to start with the card seated and not screwed");
        Check("on, seated and not screwed");
        bench.Power.Toggle();

        AssertThat(machine.TryScrew(coverOff: true)).IsNull();
        bench.Power.Toggle();
        FinishStartUp(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Slack, "the POST screen to start");
        Check("on, working card");
        // undone while the machine runs: the picture stays
        AssertThat(machine.TryUnscrew(coverOff: true)).IsNull();
        Check("on, working card, screw undone while running");
        bench.Power.Toggle();
        Check("off, working card");
    }
}
