using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// R3, R4, R6, R9, R10 (the pixels): at the start view at 640x480, the two case LEDs and the monitor light each cover at least a minimum of pixels
/// across, the power LED's lit and dark pixels differ in contrast, and the screen holds more than one colour when the light is green and one when
/// amber, with the cover on and off. Measured properties only, no reference image.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PowerLightsFramesTest
{
    // Chosen, not derived: the fewest pixels, wide and high, a lamp may cover in the frame and still be seen as a lamp.
    private const int MinimumLampWidth = 6;
    private const int MinimumLampHeight = 3;

    // The lit lamp against the same lamp dark must have at least this contrast (WCAG 2.x graphical objects: 3:1).
    private const double MinimumLampContrast = 3.0;

    // Chosen, not derived: the least pixels of the lamp's rectangle that must differ between on and off.
    private const int MinimumDifferingPixels = 8;

    // Chosen, not derived: the share of the screen's size left out on every side when its colours are counted, past its outline.
    private const double ScreenEdgeShare = 0.1;

    private static Rect2I LampRect(ISceneRunner runner, MeshInstance3D lamp) => ScreenRect(CameraOf(runner), MeshBox(lamp), TestFrames.Size);

    // The colour of the lamp's own pixels: the middle of its rectangle, away from the outline.
    private static Color Centre(Image frame, Rect2I area) => frame.GetPixelv(area.GetCenter());

    private static async Task<(Image Off, Image On)> OffAndOn(ISceneRunner runner, string name)
    {
        var off = await Capture(runner);
        Save(off, $"{name}_off.png");
        BenchOf(runner).Power.Toggle();
        FinishStartUp(runner);
        var on = await Capture(runner);
        Save(on, $"{name}_on.png");
        BenchOf(runner).Power.Toggle();
        return (off, on);
    }

    private static void AssertLampsRead(ISceneRunner runner, Image off, Image on, string state)
    {
        var lights = BenchOf(runner).Lights;
        foreach (var (lamp, label) in new[] { (lights.PowerLed, "power LED"), (lights.DiskLed, "hard disk LED"), (BenchOf(runner).MonitorDisplay.Lamp, "monitor light") })
        {
            var area = LampRect(runner, lamp);
            Console.WriteLine($"[power-lamps] {state}: {label} is {area.Size.X} x {area.Size.Y} px");
            AssertThat(area.Size.X).OverrideFailureMessage($"{state}: the {label} is {area.Size.X} px wide, under {MinimumLampWidth}").IsGreaterEqual(MinimumLampWidth);
            AssertThat(area.Size.Y).OverrideFailureMessage($"{state}: the {label} is {area.Size.Y} px high, under {MinimumLampHeight}").IsGreaterEqual(MinimumLampHeight);
        }

        var led = LampRect(runner, lights.PowerLed);
        AssertThat(Differing(off, on, led)).OverrideFailureMessage($"{state}: the power LED looks the same on and off").IsGreaterEqual(MinimumDifferingPixels);
        var contrast = Contrast(Centre(on, led), Centre(off, led));
        Console.WriteLine($"[power-lamps] {state}: power LED lit against dark contrast {contrast:F2}:1");
        AssertThat(contrast).OverrideFailureMessage($"{state}: the power LED's lit against dark contrast is {contrast:F2}:1, under {MinimumLampContrast}:1").IsGreaterEqual(MinimumLampContrast);
    }

    [TestCase]
    public async Task With_the_cover_on_the_power_LED_and_monitor_light_read_at_the_start_view()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        var (off, on) = await OffAndOn(runner, "power_lamps_cover_on");
        AssertLampsRead(runner, off, on, "cover on");
    }

    [TestCase]
    public async Task With_the_cover_off_the_power_LED_and_monitor_light_read_at_the_start_view()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        await TakeCoverOff(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var (off, on) = await OffAndOn(runner, "power_lamps_cover_off");
        AssertLampsRead(runner, off, on, "cover off");
    }

    [TestCase]
    public async Task After_accepting_the_job_in_the_game_scene_and_the_move_in_the_power_LED_and_monitor_light_read_at_the_start_view()
    {
        using var runner = SceneRunners.Load(GameScene);
        await AcceptJob(runner);
        var start = StartViewOf(runner);
        var view = CameraOf(runner).View!;
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);
        AssertThat(view.Elevation).IsEqualApprox(start.Elevation, Tolerances.Computed);
        HideJobPanels(runner);
        var (off, on) = await OffAndOn(runner, "power_lamps_after_move_in");
        AssertLampsRead(runner, off, on, "after the move in");
    }

    // Chosen, not derived: the lines the POST screen has shown when its text reaches inside the screen's edge (the screen is as wide as the longest line the start-up may show, change 0038, so the first line alone is small and hugs the top).
    private const int LinesInsideTheScreen = 4;

    [TestCase]
    public async Task The_monitor_light_differs_between_amber_and_green_in_the_frame()
    {
        using var runner = SceneRunners.Load(MainScene);
        HideJobPanels(runner);
        var bench = BenchOf(runner);
        bench.Power.Toggle();
        FinishStartUp(bench.Shop.Machine);
        var amber = await Capture(runner);
        bench.Power.Toggle();
        await FitWorkingCard(runner);
        bench.Power.Toggle();
        FinishStartUp(bench.Shop.Machine);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.Split('\n').Length >= LinesInsideTheScreen, TestTimings.Beyond(bench.Shop.Data.Post.CountSeconds + (LinesInsideTheScreen * bench.Shop.Data.Post.LineSeconds)), "the POST screen to be a few lines down");
        var green = await Capture(runner);
        Save(amber, "monitor_light_amber.png");
        Save(green, "monitor_light_green.png");
        var area = LampRect(runner, bench.MonitorDisplay.Lamp);
        AssertThat(Differing(amber, green, area)).OverrideFailureMessage("the monitor light looks the same amber and green").IsGreaterEqual(MinimumDifferingPixels);
        // inside the screen's edge, where the outline and the bezel's shading fall
        var screen = Inset(ScreenRect(CameraOf(runner), MeshBox(bench.MonitorDisplay.Screen!), TestFrames.Size), ScreenEdgeShare);
        AssertThat(Colours(green, screen).Count).OverrideFailureMessage("the screen has one colour while the light is green").IsGreater(1);
        AssertThat(Colours(amber, screen).Count).OverrideFailureMessage("the screen has more than one colour while the light is amber").IsEqual(1);
    }
}
