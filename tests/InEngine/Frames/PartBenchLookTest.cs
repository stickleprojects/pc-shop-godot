using System;
using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// The pictures that show the test bench's window looks and turns like the game's close view (0028): the window at several turns (front, flat from above, flat from below, upside down, zoomed in, zoomed out), and the
/// game's own close view of the same part. Written to <c>PART_BENCH_OUT/look/</c> for a person (or a second pair of eyes) to compare; nothing is asserted on pixels. With no <c>PART_BENCH_ID</c> it ends at once, so <c>make frames</c> is not slowed by it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartBenchLookTest
{
    private const string PartVariable = "PART_BENCH_ID";
    private const string OutVariable = "PART_BENCH_OUT";
    private const string WindowScene = "res://scenes/part_bench_window.tscn";

    // Chosen, not derived: a drag of this many pixels turns the part a quarter turn at the game's 0.4 degrees a pixel; the zoom steps are wheel notches.
    private static readonly Vector2 DragFrom = new(300, 240);
    private const float QuarterTurnPixels = 225;
    private const float HalfTurnPixels = QuarterTurnPixels + QuarterTurnPixels;
    private const float EighthTurnPixels = 112.5f;
    private const float TiltPixels = 20;
    // Chosen, not derived: a drag that shows the inside of the hard disk at an angle, as in the bug picture.
    private static readonly Vector2 InsideAngle = new(-60, 40);
    private const float UpsideDownPixels = 450;
    private const int ZoomNotches = 3;

    private static async Task Turn(ISceneRunner runner, Vector2 by) => await Drag(runner, MouseButton.Left, DragFrom, DragFrom + by);

    private static async Task Notch(ISceneRunner runner, MouseButton wheel)
    {
        for (var i = 0; i < ZoomNotches; i++)
        {
            runner.SimulateMouseButtonPress(wheel);
            runner.SimulateMouseButtonRelease(wheel);
        }

        await runner.AwaitInputProcessed();
    }

    private static async Task ResetAndTurn(ISceneRunner runner, Vector2 by)
    {
        runner.SimulateKeyPress(Key.Z);
        await runner.AwaitInputProcessed();
        await Turn(runner, by);
    }

    private static async Task Shot(ISceneRunner runner, string folder, string name)
    {
        var frame = await Capture(runner);
        frame.SavePng(Path.Combine(folder, name + ".png"));
    }

    [TestCase]
    public async Task Pictures_of_the_window_turned_and_the_game_close_view()
    {
        var id = System.Environment.GetEnvironmentVariable(PartVariable);
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var folder = Path.Combine(System.Environment.GetEnvironmentVariable(OutVariable) ?? throw new InvalidOperationException($"{OutVariable} is not set"), "look");
        Directory.CreateDirectory(folder);
        using (var runner = SceneRunners.Load(WindowScene, TestClock.Fast))
        {
            ((PartBenchWindow)runner.Scene()).Open(id);
            await runner.SimulateFrames(TestFrames.CaptureFrames);
            await Shot(runner, folder, "bench_1_front");
            await Turn(runner, new Vector2(0, QuarterTurnPixels));
            await Shot(runner, folder, "bench_2_flat_above");
            await Turn(runner, new Vector2(0, HalfTurnPixels));
            await Shot(runner, folder, "bench_3_flat_below");
            runner.SimulateKeyPress(Key.Z);
            await runner.AwaitInputProcessed();
            await Turn(runner, new Vector2(HalfTurnPixels, 0));
            await Turn(runner, new Vector2(0, EighthTurnPixels));
            await Shot(runner, folder, "bench_4_turned_round");
            runner.SimulateKeyPress(Key.Z);
            await runner.AwaitInputProcessed();
            await Turn(runner, new Vector2(EighthTurnPixels, EighthTurnPixels));
            await Notch(runner, MouseButton.WheelUp);
            await Shot(runner, folder, "bench_5_zoomed_in");
            await Notch(runner, MouseButton.WheelDown);
            await Notch(runner, MouseButton.WheelDown);
            await Notch(runner, MouseButton.WheelDown);
            await Shot(runner, folder, "bench_6_zoomed_out");
            runner.SimulateKeyPress(Key.Z);
            await runner.AwaitInputProcessed();
            await Turn(runner, new Vector2(0, TiltPixels));
            await Shot(runner, folder, "bench_7_tilted_a_little");
            runner.SimulateKeyPress(Key.Z);
            await runner.AwaitInputProcessed();
            await Turn(runner, new Vector2(0, UpsideDownPixels));
            await Shot(runner, folder, "bench_8_upside_down");
            runner.SimulateKeyPress(Key.Z);
            await runner.AwaitInputProcessed();
            await Turn(runner, InsideAngle);
            await Shot(runner, folder, "bench_9_inside_angle");
        }

        using var game = SceneRunners.Load(MainScene, TestClock.Fast);
        await game.SimulateFrames(TestFrames.CaptureFrames);
        var scene = GD.Load<PackedScene>($"{PcShop.Game.Jobs.ShopLoader.FolderOf(id)}/model.glb").Instantiate<Node3D>();
        var hand = HandViewOf(game);
        hand.AddChild(scene);
        hand.Open(scene);
        scene.Visible = false;
        game.SimulateMouseMove(BenchPoints.EmptyBench);
        await game.AwaitInputProcessed();
        await Shot(game, folder, "game_1_close_view");
        await Drag(game, MouseButton.Left, DragFrom, DragFrom + new Vector2(0, TiltPixels));
        await Shot(game, folder, "game_2_tilted_a_little");
        await ResetAndTurn(game, new Vector2(EighthTurnPixels, EighthTurnPixels));
        await Notch(game, MouseButton.WheelUp);
        await Shot(game, folder, "game_3_zoomed_in");
        for (var i = 0; i < ZoomNotches; i++)
        {
            await Notch(game, MouseButton.WheelDown);
        }

        await Shot(game, folder, "game_4_zoomed_out");
        await ResetAndTurn(game, new Vector2(0, UpsideDownPixels));
        await Shot(game, folder, "game_5_upside_down");
        await ResetAndTurn(game, new Vector2(0, QuarterTurnPixels));
        await Shot(game, folder, "game_6_flat_above");
        await ResetAndTurn(game, InsideAngle);
        await Shot(game, folder, "game_9_inside_angle");
    }
}
