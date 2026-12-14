using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.BenchPoints;

namespace PcShop.Tests;

/// <summary>AC2, AC3, AC4 and AC5: the mouse and keys turn the case, move the eye and zoom, and the camera keeps facing the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CameraTest
{
    private const double FacingTolerance = 2.0;

    // Chosen, not derived: how far the first drag of the turn test goes, in pixels, and how far the second goes on
    // top of it. They differ, so the total is not simply twice the first.
    private const float FirstTurnPixels = 50;
    private const float SecondTurnPixels = 100;

    // Chosen, not derived: how far a step of the stepwise elevation walks, in pixels, and the most steps it may take
    // before the walk is given up as never reaching the limit (the range is crossed in far fewer).
    private const float ElevationStepPixels = 20;
    private const int MaxElevationSteps = 100;

    // Chosen, not derived: how far the turntable's screw must move for the turn to count as having carried it,
    // in metres: far more than float rounding, far less than a real turn.
    private const float CarriedAtLeast = 0.01f;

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
        var runner = ISceneRunner.Load(MainScene);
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
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
        // the lights stay where they are, and what is on the case (a screw) turns with it, about the turntable's axis
        AssertThat(key.GlobalTransform).IsEqual(keyBefore);
        AssertThat(fill.GlobalTransform).IsEqual(fillBefore);
        AssertThat(screw.GlobalPosition.DistanceTo(screwBefore)).IsGreater(CarriedAtLeast);
        AssertThat(new Vector2(screw.GlobalPosition.X - axis.X, screw.GlobalPosition.Z - axis.Z).Length())
            .IsEqualApprox(new Vector2(screwBefore.X - axis.X, screwBefore.Z - axis.Z).Length(), Tolerances.Computed);
        AssertThat(screw.GlobalPosition.Y).IsEqualApprox(screwBefore.Y, Tolerances.Computed);
    }

    [TestCase]
    public async Task ElevationClamps()
    {
        var runner = ISceneRunner.Load(MainScene);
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
            AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, ClampDrag(limits)));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMax);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var step = 0; step < MaxElevationSteps && view.Elevation > limits.ElevationMin; step++)
        {
            await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, -ElevationStepPixels));
            AssertThat(view.Elevation).IsLessEqual(last);
            AssertThat(view.Elevation).IsGreaterEqual(limits.ElevationMin);
            AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench + new Vector2(0, -ClampDrag(limits)));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMin);
        AssertThat(camera.GlobalPosition.Y).IsEqualApprox(camera.Target.Y, Tolerances.Placed);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
    }

    [TestCase]
    public async Task At_the_zoom_out_limit_nothing_in_the_frame_looks_past_the_backdrops_edges()
    {
        var runner = ISceneRunner.Load(MainScene);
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
        var runner = ISceneRunner.Load(MainScene);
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
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
    }

    private static async Task<double> DistanceAfter(ISceneRunner runner, System.Func<Task> input)
    {
        await input();
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
        return CameraOf(runner).View!.Distance;
    }

    [TestCase]
    public async Task ZoomByWheel()
    {
        var runner = ISceneRunner.Load(MainScene);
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
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
    }

    [TestCase]
    public async Task ZoomByKeys()
    {
        var runner = ISceneRunner.Load(MainScene);
        var limits = LimitsOf(BenchOf(runner));
        var view = CameraOf(runner).View!;
        var presses = ZoomLimitPresses(limits);

        var start = view.Distance;
        runner.SimulateKeyPress(Key.Plus);
        await runner.AwaitInputProcessed();
        var closer = view.Distance;
        AssertThat(closer).IsLess(start);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        runner.SimulateKeyPress(Key.Minus);
        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsGreater(closer);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateKeyPress(Key.Plus);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var i = 0; i < presses; i++)
        {
            runner.SimulateKeyPress(Key.Minus);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
    }

    [TestCase]
    public async Task ZoomByRightDrag()
    {
        var runner = ISceneRunner.Load(MainScene);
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
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
        await Drag(runner, MouseButton.Right, EmptyBench, EmptyBench + new Vector2(0, ZoomLimitPixels));
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        // a right-drag only zooms: the case is not turned and the eye does not move on its arc
        AssertThat(BenchOf(runner).Turntable.Rotation.Y).IsEqual(yaw);
        AssertThat(view.Elevation).IsEqual(elevation);
    }
}
