using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// AC17 (R9): at every window size, a hover and a click at a pixel of the window land on what is under it, with black bars present too.
/// A window pixel is mapped to the frame with the window's stretch transform, and the scene runner moves and clicks the pointer there.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PointerScalingTest
{
    // Chosen, not derived: frames let pass once the window has its size, for the stretch to apply to it.
    private const int ResizeSettleFrames = 10;

    // Chosen, not derived: the three window sizes of AC17, the last wider than 4:3 so that black bars show.
    private static readonly Vector2I[] Sizes = { TestFrames.Size, new(1000, 750), new(1600, 900) };

    // Chosen, not derived: how far from the rocker's frame position, in window pixels, to look for a pixel on it.
    private const int SearchPixels = 8;

    // Chosen, not derived: a window pixel in the black bar at the left of the wide window.
    private static readonly Vector2 InTheBar = new(40, 450);

    private static async Task SizeWindow(ISceneRunner runner, Vector2I size)
    {
        var window = runner.Scene().GetWindow();
        window.Position = Vector2I.Zero;
        window.Size = size;
        await Wait.Until(runner, () => window.Size == size, TestTimings.Slack, $"the window to take the size {size}");
        await runner.SimulateFrames(ResizeSettleFrames);
    }

    private static Vector2 WindowPixel(Window window, Vector2 framePoint) => window.GetFinalTransform() * framePoint;

    // The whole window pixel, within a few pixels of where the frame point <paramref name="near"/> falls, that the picker says is on
    // <paramref name="part"/> once the stretch has mapped it back to the frame (the pointer has whole pixels only, and the rocker is small).
    private static Vector2 PixelOn(ISceneRunner runner, Window window, Node3D part, Vector2 near)
    {
        var centre = WindowPixel(window, near);
        var back = window.GetFinalTransform().AffineInverse();
        Vector2? best = null;
        for (var dy = -SearchPixels; dy <= SearchPixels; dy++)
        {
            for (var dx = -SearchPixels; dx <= SearchPixels; dx++)
            {
                var pixel = new Vector2(Mathf.Round(centre.X) + dx, Mathf.Round(centre.Y) + dy);
                var found = PickerOf(runner).PickAt(back * pixel, out _);
                if (found is not null && (found == part || part.IsAncestorOf(found)) && (best is null || pixel.DistanceTo(centre) < best.Value.DistanceTo(centre)))
                {
                    best = pixel;
                }
            }
        }

        return best ?? throw new System.InvalidOperationException($"no window pixel within {SearchPixels} of {centre} is on the power switch");
    }

    // The pointer goes to the scene runner in frame coordinates, so a window pixel is mapped to the frame with the inverse of the
    // window's final (stretch) transform. Events pushed to the window, and real ones from the display, do not reach the nodes' input under
    // the scene runner (changes/0014 build.md, M1), so they cannot be used here.
    private static Vector2 FramePoint(Window window, Vector2 pixel) => window.GetFinalTransform().AffineInverse() * pixel;

    private static async Task MoveTo(ISceneRunner runner, Window window, Vector2 pixel)
    {
        runner.SimulateMouseMove(FramePoint(window, pixel));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static async Task ClickAt(ISceneRunner runner, Window window, Vector2 pixel)
    {
        await MoveTo(runner, window, pixel);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task At_each_window_size_a_hover_and_a_click_pick_the_part_under_the_pointer()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        var machine = BenchOf(runner).Shop.Machine;
        var rocker = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, PowerSwitch.PartName);
        await SizeWindow(runner, TestFrames.Size);
        var at = await ShowPart(runner, rocker) ?? throw new System.InvalidOperationException("no view of the case shows the power switch");

        foreach (var size in Sizes)
        {
            await SizeWindow(runner, size);
            var pixel = PixelOn(runner, window, rocker, at);

            await MoveTo(runner, window, pixel);
            AssertThat(PickerOf(runner).HoveredLabel).OverrideFailureMessage($"at {size}: the pointer at window pixel {pixel} is over '{PickerOf(runner).HoveredLabel}', not the power switch").IsEqual("Power switch");

            var before = machine.IsPoweredOn;
            await ClickAt(runner, window, pixel);
            AssertThat(machine.IsPoweredOn).OverrideFailureMessage($"at {size}: the click at window pixel {pixel} did not reach the power switch").IsEqual(!before);
            await ClickAt(runner, window, pixel);
            AssertThat(machine.IsPoweredOn).IsEqual(before);

            await MoveTo(runner, window, WindowPixel(window, BenchPoints.EmptyBench));
            AssertThat(PickerOf(runner).HoveredPart).OverrideFailureMessage($"at {size}: empty bench names a part").IsNull();
        }
    }

    [TestCase]
    public async Task A_pointer_in_a_black_bar_hovers_nothing_and_a_click_there_does_nothing()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = runner.Scene().GetWindow();
        var machine = BenchOf(runner).Shop.Machine;
        await SizeWindow(runner, Sizes[^1]);
        await ClickAt(runner, window, InTheBar);
        AssertThat(PickerOf(runner).HoveredPart).IsNull();
        AssertThat(machine.IsPoweredOn).IsFalse();
    }
}
