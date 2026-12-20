using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// AC17 (R9): at every window size, a hover and a click at a pixel of the window land on what is under it, with black bars present too.
/// The pointer events are sent through Godot's input in window pixels, as the display sends them, so Godot's own mapping to the frame is
/// what is tested; where a pixel should fall is worked out here, not asked of Godot.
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

    // The spare width or height is split evenly between the two bars.
    private const float BarShare = 0.5f;

    // Chosen, not derived: a window pixel in the black bar at the left of the wide window.
    private static readonly Vector2 InTheBar = new(40, 450);

    // The scene runner keeps the scene in a SubViewport of its own, which the window's input never reaches. Here the scene goes straight into
    // the window, as in the game, and the runner's own view of it is hidden.
    private static async Task<Window> PutInWindow(ISceneRunner runner)
    {
        var scene = runner.Scene();
        var window = scene.GetTree().Root;
        foreach (var child in window.GetChildren())
        {
            if (child is CanvasItem view)
            {
                view.Hide();
            }
        }

        scene.Reparent(window);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return window;
    }

    private static async Task SizeWindow(ISceneRunner runner, Vector2I size)
    {
        var window = runner.Scene().GetWindow();
        window.Position = Vector2I.Zero;
        window.Size = size;
        await Wait.Until(runner, () => window.Size == size, TestTimings.Slack, $"the window to take the size {size}");
        await runner.SimulateFrames(ResizeSettleFrames);
    }

    // The size the 4:3 picture is drawn at inside the window, over the frame's.
    private static float PictureScale(Window window) => Mathf.Min(window.Size.X / (float)TestFrames.Size.X, window.Size.Y / (float)TestFrames.Size.Y);

    // The bars' size: the picture is in the middle of the window.
    private static Vector2 PictureOrigin(Window window) => ((Vector2)window.Size - ((Vector2)TestFrames.Size * PictureScale(window))) * BarShare;

    private static Vector2 WindowPixel(Window window, Vector2 framePoint) => PictureOrigin(window) + (framePoint * PictureScale(window));

    private static Vector2 FramePoint(Window window, Vector2 pixel) => (pixel - PictureOrigin(window)) / PictureScale(window);

    // The whole window pixel, within a few pixels of where the frame point <paramref name="near"/> falls, that the picker says is on
    // <paramref name="part"/> once the stretch has mapped it back to the frame (the pointer has whole pixels only, and the rocker is small).
    private static Vector2 PixelOn(ISceneRunner runner, Window window, Node3D part, Vector2 near)
    {
        var centre = WindowPixel(window, near);
        Vector2? best = null;
        for (var dy = -SearchPixels; dy <= SearchPixels; dy++)
        {
            for (var dx = -SearchPixels; dx <= SearchPixels; dx++)
            {
                var pixel = new Vector2(Mathf.Round(centre.X) + dx, Mathf.Round(centre.Y) + dy);
                var found = PickerOf(runner).PickAt(FramePoint(window, pixel), out _);
                if (found is not null && (found == part || part.IsAncestorOf(found)) && (best is null || pixel.DistanceTo(centre) < best.Value.DistanceTo(centre)))
                {
                    best = pixel;
                }
            }
        }

        return best ?? throw new System.InvalidOperationException($"no window pixel within {SearchPixels} of {centre} is on the power switch");
    }

    // Flushed at once, because Godot otherwise gathers mouse events up until the next frame.
    private static void Send(InputEventMouse pointer, Vector2 pixel)
    {
        pointer.Position = pixel;
        pointer.GlobalPosition = pixel;
        Input.ParseInputEvent(pointer);
        Input.FlushBufferedEvents();
    }

    private static async Task MoveTo(ISceneRunner runner, Vector2 pixel)
    {
        Send(new InputEventMouseMotion(), pixel);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static async Task ClickAt(ISceneRunner runner, Vector2 pixel)
    {
        await MoveTo(runner, pixel);
        Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left, Pressed = true }, pixel);
        await runner.SimulateFrames(1);
        Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false }, pixel);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task At_each_window_size_a_hover_and_a_click_pick_the_part_under_the_pointer()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = await PutInWindow(runner);
        var machine = BenchOf(runner).Shop.Machine;
        var rocker = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, PowerSwitch.PartName);
        await SizeWindow(runner, TestFrames.Size);
        var at = await ShowPart(runner, rocker) ?? throw new System.InvalidOperationException("no view of the case shows the power switch");

        foreach (var size in Sizes)
        {
            await SizeWindow(runner, size);
            var pixel = PixelOn(runner, window, rocker, at);

            await MoveTo(runner, pixel);
            AssertThat(PickerOf(runner).HoveredLabel).OverrideFailureMessage($"at {size}: the pointer at window pixel {pixel} is over '{PickerOf(runner).HoveredLabel}', not the power switch").IsEqual("Power switch");

            var before = machine.IsPoweredOn;
            await ClickAt(runner, pixel);
            AssertThat(machine.IsPoweredOn).OverrideFailureMessage($"at {size}: the click at window pixel {pixel} did not reach the power switch").IsEqual(!before);
            await ClickAt(runner, pixel);
            AssertThat(machine.IsPoweredOn).IsEqual(before);

            await MoveTo(runner, WindowPixel(window, BenchPoints.EmptyBench));
            AssertThat(PickerOf(runner).HoveredPart).OverrideFailureMessage($"at {size}: empty bench names a part").IsNull();
        }
    }

    [TestCase]
    public async Task A_pointer_in_a_black_bar_hovers_nothing_and_a_click_there_does_nothing()
    {
        using var runner = SceneRunners.Load(MainScene);
        var window = await PutInWindow(runner);
        var machine = BenchOf(runner).Shop.Machine;
        var rocker = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, PowerSwitch.PartName);
        await SizeWindow(runner, Sizes[^1]);
        var at = await ShowPart(runner, rocker) ?? throw new System.InvalidOperationException("no view of the case shows the power switch");
        await MoveTo(runner, PixelOn(runner, window, rocker, at));
        AssertThat(PickerOf(runner).HoveredLabel).OverrideFailureMessage("the pointer does not reach the scene").IsEqual("Power switch");

        await ClickAt(runner, InTheBar);
        AssertThat(PickerOf(runner).HoveredPart).IsNull();
        AssertThat(machine.IsPoweredOn).IsFalse();
    }
}
