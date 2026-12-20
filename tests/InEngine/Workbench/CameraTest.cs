using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.BenchPoints;

namespace PcShop.Tests.Workbench;

/// <summary>AC2, AC3, AC4 and AC5: the mouse and keys turn the case, move the eye and zoom, and the camera keeps facing the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CameraTest
{
    // Chosen, not derived: how far the first drag of the turn test goes, in pixels, and how far the second goes on
    // top of it. They differ, so the total is not simply twice the first.
    private const float FirstTurnPixels = 50;
    private const float SecondTurnPixels = 100;

    // Chosen, not derived: how far a step of the stepwise elevation walks, in pixels, and the most steps it may take
    // before the walk is given up as never reaching the limit (the range is crossed in far fewer).
    private const float ElevationStepPixels = 20;
    private const int MaxElevationSteps = 100;

    // Chosen, not derived: how many sample points are taken along each edge of the frame.
    private const int SamplesPerEdge = 32;

    // Chosen, not derived: the share of the case's own maximum elevation (and start) the fixture data allows.
    private const double LoweredShare = 0.5;

    // Chosen, not derived: a right-drag that zooms a little, in pixels, and one so long that it must reach the limit.
    private const float ZoomNudgePixels = 40;
    private const float ZoomLimitPixels = 2000;

    private static ViewLimits LimitsOf(Bench bench) => ModelData.ParseView(ModelExtras.Of(bench.CaseBody)).Value;

    [TestCase]
    public async Task Turn()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var camera = CameraOf(runner);
        var benchModel = Nodes.Find<Node3D>(runner, "BenchModel");
        var backdrop = Nodes.Find<Node3D>(benchModel, "backdrop");
        var benchBefore = benchModel.GlobalTransform;
        var backdropBefore = backdrop.GlobalTransform;
        var cameraBefore = camera.GlobalPosition;
        var yawBefore = bench.Turntable.Rotation.Y;
        var key = Nodes.Find<Node3D>(runner, "KeyLight");
        var fill = Nodes.Find<Node3D>(runner, "FillLight");
        var keyBefore = key.GlobalTransform;
        var fillBefore = fill.GlobalTransform;
        var screw = Screws(runner)[0];
        var screwBefore = screw.GlobalPosition;
        var axis = bench.Turntable.GlobalPosition;

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(FirstTurnPixels, 0));
        var small = bench.Turntable.Rotation.Y - yawBefore;
        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(SecondTurnPixels, 0));
        var both = bench.Turntable.Rotation.Y - yawBefore;

        AssertThat(small).IsNotEqual(0f);
        // the turn is proportional to the drag: the second drag came on top of the first, so the total is the whole distance dragged
        AssertThat(both).IsEqualApprox(small * (FirstTurnPixels + SecondTurnPixels) / FirstTurnPixels, Tolerances.Placed);
        AssertThat(benchModel.GlobalTransform).IsEqual(benchBefore);
        AssertThat(backdrop.GlobalTransform).IsEqual(backdropBefore);
        AssertThat(camera.GlobalPosition.DistanceTo(cameraBefore)).IsLess(Tolerances.Unmoved);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
        // the lights stay where they are, and what is on the case (a screw) turns with it, about the turntable's axis
        AssertThat(key.GlobalTransform).IsEqual(keyBefore);
        AssertThat(fill.GlobalTransform).IsEqual(fillBefore);
        AssertThat(screw.GlobalPosition.DistanceTo(screwBefore)).IsGreater(Tolerances.Moved);
        AssertThat(new Vector2(screw.GlobalPosition.X - axis.X, screw.GlobalPosition.Z - axis.Z).Length())
            .IsEqualApprox(new Vector2(screwBefore.X - axis.X, screwBefore.Z - axis.Z).Length(), Tolerances.Computed);
        AssertThat(screw.GlobalPosition.Y).IsEqualApprox(screwBefore.Y, Tolerances.Computed);
    }

    [TestCase]
    public async Task ElevationClamps()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var camera = CameraOf(runner);
        var limits = LimitsOf(bench);
        var view = camera.View!;

        // dragging down raises the eye, step by step, until it stops at the model's maximum
        var last = view.Elevation;
        for (var step = 0; step < MaxElevationSteps && view.Elevation < limits.ElevationMax; step++)
        {
            await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, ElevationStepPixels));
            AssertThat(view.Elevation).IsGreaterEqual(last);
            AssertThat(view.Elevation).IsLessEqual(limits.ElevationMax);
            AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, ClampDrag(limits)));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMax);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);

        for (var step = 0; step < MaxElevationSteps && view.Elevation > limits.ElevationMin; step++)
        {
            await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, -ElevationStepPixels));
            AssertThat(view.Elevation).IsLessEqual(last);
            AssertThat(view.Elevation).IsGreaterEqual(limits.ElevationMin);
            AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, -ClampDrag(limits)));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMin);
        AssertThat(camera.GlobalPosition.Y).IsEqualApprox(camera.Target.Y, Tolerances.Placed);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
    }

    [TestCase]
    public async Task At_the_zoom_out_limit_nothing_in_the_frame_looks_past_the_backdrops_edges()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var benchModel = Nodes.Find<Node3D>(runner, "BenchModel");
        var camera = CameraOf(runner);
        var wall = MeshBox(Nodes.Find<Node3D>(benchModel, "backdrop"));
        await ZoomOutFully(runner);

        // from the lowest eye to the highest, the whole border of the frame: a ray that reaches the wall's plane
        // (above the bench's feet) lands on the wall, not beside it, above it or below it
        var clampDrag = ClampDrag(LimitsOf(BenchOf(runner)));
        foreach (var drag in new[] { -clampDrag, clampDrag })
        {
            await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, drag));
            await runner.SimulateFrames(TestFrames.SettleFrames);
            for (var i = 0; i <= SamplesPerEdge; i++)
            {
                var x = (float)TestFrames.Width * i / SamplesPerEdge;
                var y = (float)TestFrames.Height * i / SamplesPerEdge;
                foreach (var point in new[] { new Vector2(x, 0), new Vector2(x, TestFrames.Height), new Vector2(0, y), new Vector2(TestFrames.Width, y) })
                {
                    var origin = camera.ProjectRayOrigin(point);
                    var direction = camera.ProjectRayNormal(point);
                    // a ray heading away from the wall never reaches it; past this, direction.Z is below zero, so the division is safe
                    if (direction.Z >= 0)
                    {
                        continue;
                    }

                    var at = origin + (direction * ((wall.End.Z - origin.Z) / direction.Z));
                    if (at.Y >= wall.Position.Y)
                    {
                        AssertThat(at.X).IsBetween(wall.Position.X, wall.End.X);
                        AssertThat(at.Y).IsBetween(wall.Position.Y, wall.End.Y);
                    }
                }
            }
        }
    }

    [TestCase]
    public async Task ElevationLimitsComeFromTheCaseModelData()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var view = CameraOf(runner).View!;
        var original = LimitsOf(bench);

        // a fixture copy of the case model's data with a lower maximum
        var extras = bench.CaseBody.GetMeta("extras").AsGodotDictionary().Duplicate(true);
        var numbers = new Godot.Collections.Array
        {
            original.ElevationMin,
            original.ElevationMax * LoweredShare,
            original.ElevationStart * LoweredShare,
            original.ZoomOut,
            original.ZoomIn,
        };
        extras[ModelData.ViewClosedKey] = numbers;
        bench.CaseBody.SetMeta("extras", extras);
        bench.ApplyModelData();

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, ClampDrag(original)));
        AssertThat(view.Elevation).IsEqual(original.ElevationMax * LoweredShare);
        AssertThat(view.Elevation).IsLess(original.ElevationMax);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
    }

    private static async Task<double> DistanceAfter(ISceneRunner runner, System.Func<Task> input)
    {
        await input();
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
        return CameraOf(runner).View!.Distance;
    }

    [TestCase]
    public async Task ZoomByWheel()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var limits = LimitsOf(BenchOf(runner));
        var view = CameraOf(runner).View!;
        var presses = ZoomLimitPresses(limits);
        runner.SetMousePosition(EmptyBench);

        var start = view.Distance;
        var closer = await DistanceAfter(runner, async () =>
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        });
        AssertThat(closer).IsLess(start);

        var back = await DistanceAfter(runner, async () =>
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
            await runner.AwaitInputProcessed();
        });
        AssertThat(back).IsGreater(closer);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
    }

    [TestCase]
    public async Task ZoomByKeys()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var limits = LimitsOf(BenchOf(runner));
        var view = CameraOf(runner).View!;
        var presses = ZoomLimitPresses(limits);

        var start = view.Distance;
        runner.SimulateKeyPress(Key.Plus);
        await runner.AwaitInputProcessed();
        var closer = view.Distance;
        AssertThat(closer).IsLess(start);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);

        runner.SimulateKeyPress(Key.Minus);
        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsGreater(closer);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateKeyPress(Key.Plus);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateKeyPress(Key.Minus);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
    }

    [TestCase]
    public async Task ZoomByRightDrag()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var limits = LimitsOf(BenchOf(runner));
        var view = CameraOf(runner).View!;
        var yaw = BenchOf(runner).Turntable.Rotation.Y;
        var elevation = view.Elevation;

        var start = view.Distance;
        await Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, -ZoomNudgePixels));
        AssertThat(view.Distance).IsLess(start);
        var closer = view.Distance;
        await Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, ZoomNudgePixels));
        AssertThat(view.Distance).IsGreater(closer);

        await Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, -ZoomLimitPixels));
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
        await Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, ZoomLimitPixels));
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);

        // a right-drag only zooms: the case is not turned and the eye does not move on its arc
        AssertThat(BenchOf(runner).Turntable.Rotation.Y).IsEqual(yaw);
        AssertThat(view.Elevation).IsEqual(elevation);
    }

    // Wheel, +/- and right-drag each zoom in and out from wherever the view is now.
    private static async Task AssertEveryZoomInputWorks(ISceneRunner runner)
    {
        var view = CameraOf(runner).View!;
        runner.SetMousePosition(EmptyBench);
        foreach (var (inInput, outInput, what) in new (System.Func<Task>, System.Func<Task>, string)[]
        {
            (async () => { runner.SimulateMouseButtonPress(MouseButton.WheelUp); await runner.AwaitInputProcessed(); },
                async () => { runner.SimulateMouseButtonPress(MouseButton.WheelDown); await runner.AwaitInputProcessed(); }, "the wheel"),
            (async () => { runner.SimulateKeyPress(Key.Plus); await runner.AwaitInputProcessed(); },
                async () => { runner.SimulateKeyPress(Key.Minus); await runner.AwaitInputProcessed(); }, "+ and -"),
            (() => Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, -ZoomNudgePixels)),
                () => Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, ZoomNudgePixels)), "the right drag"),
        })
        {
            var before = view.Distance;
            await inInput();
            AssertThat(view.Distance).OverrideFailureMessage($"{what} did not zoom in").IsLess(before);
            var closer = view.Distance;
            await outInput();
            AssertThat(view.Distance).OverrideFailureMessage($"{what} did not zoom out").IsGreater(closer);
            AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
        }
    }

    [TestCase]
    public async Task Before_the_job_is_accepted_the_view_is_zoomed_right_out_and_wheel_keys_and_right_drag_zoom_it()
    {
        using var runner = SceneRunners.Load(GameScene);
        var view = CameraOf(runner).View!;
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(view.Distance).IsEqual(view.Limits.ZoomOut);
        AssertThat(view.IsMoving).IsFalse();
        await AssertEveryZoomInputWorks(runner);
    }

    [TestCase]
    public async Task After_the_move_in_the_view_is_at_the_start_view_and_wheel_keys_and_right_drag_zoom_it()
    {
        using var runner = SceneRunners.Load(GameScene);
        await AcceptJob(runner);
        AssertThat(CameraOf(runner).View!.Distance).IsEqualApprox(StartViewOf(runner).Distance, Tolerances.Computed);
        await AssertEveryZoomInputWorks(runner);
    }

    // Holds the move in part way, zooms in with <paramref name="zoomIn"/>, and checks the move ended there and stays ended.
    private static async Task AssertZoomStopsTheMove(System.Func<ISceneRunner, Task> zoomIn)
    {
        using var runner = SceneRunners.Load(GameScene);
        var view = CameraOf(runner).View!;
        await AcceptJobMidMove(runner);
        var midway = view.Distance;
        var elevation = view.Elevation;
        var yaw = view.Yaw;

        await zoomIn(runner);
        AssertThat(view.Distance).OverrideFailureMessage("the zoom did not change the view during the move").IsLess(midway);
        AssertThat(view.IsMoving).OverrideFailureMessage("the move went on after the player zoomed").IsFalse();
        var zoomed = view.Distance;

        // the camera runs again: nothing eases the view on to the start view
        CameraOf(runner).SetProcess(true);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(view.Distance).IsEqual(zoomed);
        AssertThat(view.Elevation).IsEqual(elevation);
        AssertThat(view.Yaw).IsEqual(yaw);
    }

    [TestCase]
    public async Task During_the_move_in_a_wheel_zoom_stops_the_move_where_the_player_left_it() =>
        await AssertZoomStopsTheMove(async runner =>
        {
            runner.SetMousePosition(EmptyBench);
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        });

    [TestCase]
    public async Task During_the_move_in_a_key_zoom_stops_the_move_where_the_player_left_it() =>
        await AssertZoomStopsTheMove(async runner =>
        {
            runner.SimulateKeyPress(Key.Plus);
            await runner.AwaitInputProcessed();
        });

    [TestCase]
    public async Task During_the_move_in_a_right_drag_zoom_stops_the_move_where_the_player_left_it() =>
        await AssertZoomStopsTheMove(runner => Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, -ZoomNudgePixels)));

    [TestCase]
    public async Task During_the_move_in_a_turn_by_the_mouse_stops_the_move_where_the_player_left_it()
    {
        using var runner = SceneRunners.Load(GameScene);
        var view = CameraOf(runner).View!;
        await AcceptJobMidMove(runner);
        var distance = view.Distance;
        var yaw = view.Yaw;
        var elevation = view.Elevation;

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(FirstTurnPixels, ElevationStepPixels));
        AssertThat(view.IsMoving).OverrideFailureMessage("the move went on after the player turned the view").IsFalse();
        AssertThat(view.Yaw).IsNotEqual(yaw);
        var turned = (view.Yaw, view.Elevation);

        CameraOf(runner).SetProcess(true);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(view.Yaw).IsEqual(turned.Yaw);
        AssertThat(view.Elevation).IsEqual(turned.Elevation);
        AssertThat(view.Distance).IsEqual(distance);
        AssertThat(view.Elevation).IsNotEqual(elevation);
    }
}
