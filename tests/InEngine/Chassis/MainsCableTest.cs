using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Chassis;

/// <summary>
/// Change 0032, step 2 (AC12, AC14, AC15): what the engine adds to the mains: the cable on the bench or in the inlet is what the player sees and clicks, and the
/// lamps, the fan and the screen follow. The rules are <c>PowerSupplyTests</c>.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MainsCableTest
{
    private static async Task Click(ISceneRunner runner, Node3D cable)
    {
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var at = await ShowPart(runner, cable) ?? throw new InvalidOperationException($"no view shows {cable.Name}");
        await Drag(runner, MouseButton.Left, at, at);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static Node3D CoilMesh(ISceneRunner runner) => Nodes.Find<Node3D>(BenchOf(runner).Mains.Coil, "power_cable");

    private static Node3D PlugMesh(ISceneRunner runner) => Nodes.Find<Node3D>(BenchOf(runner).Mains.Plugged, "power_cable_plugged");

    [TestCase]
    public async Task Unplugged_a_click_on_the_switch_gives_no_lamp_fan_or_screen()
    {
        using var data = ShopDataPath.Use(ShopDataPath.UnpluggedJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).IsEqual(PowerLights.Dark);
        AssertThat(PowerLights.ColourOf(bench.Lights.DiskLed)).IsEqual(PowerLights.Dark);
        AssertThat(PowerLights.ColourOf(bench.MonitorDisplay.Lamp)).IsEqual(PowerLights.Amber);
        AssertThat(bench.Sound.Fan.Playing).IsFalse();
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(0);
    }

    [TestCase]
    public async Task The_cable_starts_coiled_a_click_plugs_it_in_and_the_machine_then_starts()
    {
        using var data = ShopDataPath.Use(ShopDataPath.UnpluggedJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        AssertThat(bench.Mains.Coil.IsVisibleInTree()).IsTrue();
        AssertThat(bench.Mains.Plugged.IsVisibleInTree()).IsFalse();
        await Click(runner, CoilMesh(runner));
        AssertThat(bench.Mains.Coil.IsVisibleInTree()).OverrideFailureMessage("the coil is still on the bench").IsFalse();
        AssertThat(bench.Mains.Plugged.IsVisibleInTree()).OverrideFailureMessage("no plug at the back").IsTrue();
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).IsEqual(PowerLights.Green);
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("POST sounded no code").IsEqual(1);
    }

    [TestCase]
    public async Task A_click_on_the_plug_at_the_back_pulls_it_out_and_the_screen_blanks()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await FitWorkingCard(runner);
        await StartAt.PoweredOn(runner);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Length > 0, TestTimings.Slack, "the POST screen to start");
        await Click(runner, PlugMesh(runner));
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).IsEqual(PowerLights.Dark);
        AssertThat(bench.Sound.Fan.Playing).IsFalse();
        AssertThat(bench.Mains.Coil.IsVisibleInTree()).IsTrue();
        AssertThat(bench.Mains.Plugged.IsVisibleInTree()).IsFalse();
    }

    [TestCase]
    public async Task The_plug_turns_with_the_case_at_the_inlet_and_is_named_on_hover()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var inlet = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName("point.mains"));
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var at = await ShowPart(runner, PlugMesh(runner)) ?? throw new InvalidOperationException("no view shows the plug");
        AssertThat(bench.Mains.Plugged.GlobalPosition.DistanceTo(inlet.GlobalPosition)).IsLess(Tolerances.Placed);
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(PickerOf(runner).HoveredLabel).IsEqual("Power cable");
    }
}
