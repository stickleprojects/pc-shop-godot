using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>AC2, AC3, AC4 and AC5: the mouse and keys turn the case, move the eye and zoom, and the camera keeps facing the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CameraTest
{
    private const double FacingTolerance = 2.0;

    private static readonly Vector2 Start = new(4, 475);

    private static ViewLimits LimitsOf(Bench bench) => ModelData.ParseView(ModelExtras.Of(bench.CaseBody)).Value;

    [TestCase]
    public async Task Turn()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);
        var camera = CameraOf(runner);
        var benchModel = (Node3D)runner.FindChild("BenchModel");
        var backdrop = (Node3D)benchModel.FindChild("backdrop", true, false)!;
        var benchBefore = benchModel.GlobalTransform;
        var backdropBefore = backdrop.GlobalTransform;
        var cameraBefore = camera.GlobalPosition;
        var yawBefore = bench.Turntable.Rotation.Y;
        var key = (Node3D)runner.FindChild("KeyLight");
        var fill = (Node3D)runner.FindChild("FillLight");
        var keyBefore = key.GlobalTransform;
        var fillBefore = fill.GlobalTransform;
        var screw = Screws(runner)[0];
        var screwBefore = screw.GlobalPosition;
        var axis = bench.Turntable.GlobalPosition;

        await Drag(runner, MouseButton.Left, Start, Start + new Vector2(50, 0));
        var small = bench.Turntable.Rotation.Y - yawBefore;
        await Drag(runner, MouseButton.Left, Start, Start + new Vector2(100, 0));
        var both = bench.Turntable.Rotation.Y - yawBefore;

        AssertThat(small).IsNotEqual(0f);
        // twice the drag, twice the turn: the second drag added another 100 pixels, so the total is three times the first 50
        AssertThat(both).IsEqualApprox(small * 3, 0.001f);
        AssertThat(benchModel.GlobalTransform).IsEqual(benchBefore);
        AssertThat(backdrop.GlobalTransform).IsEqual(backdropBefore);
        AssertThat(camera.GlobalPosition.DistanceTo(cameraBefore)).IsLess(0.0001f);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
        // the lights stay where they are, and what is on the case (a screw) turns with it, about the turntable's axis
        AssertThat(key.GlobalTransform).IsEqual(keyBefore);
        AssertThat(fill.GlobalTransform).IsEqual(fillBefore);
        AssertThat(screw.GlobalPosition.DistanceTo(screwBefore)).IsGreater(0.01f);
        AssertThat(new Vector2(screw.GlobalPosition.X - axis.X, screw.GlobalPosition.Z - axis.Z).Length())
            .IsEqualApprox(new Vector2(screwBefore.X - axis.X, screwBefore.Z - axis.Z).Length(), 0.0005f);
        AssertThat(screw.GlobalPosition.Y).IsEqualApprox(screwBefore.Y, 0.0005f);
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
        for (var step = 0; step < 100 && view.Elevation < limits.ElevationMax; step++)
        {
            await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, 20));
            AssertThat(view.Elevation).IsGreaterEqual(last);
            AssertThat(view.Elevation).IsLessEqual(limits.ElevationMax);
            AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, 400));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMax);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var step = 0; step < 100 && view.Elevation > limits.ElevationMin; step++)
        {
            await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, -20));
            AssertThat(view.Elevation).IsLessEqual(last);
            AssertThat(view.Elevation).IsGreaterEqual(limits.ElevationMin);
            AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
            last = view.Elevation;
        }

        await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, -400));
        AssertThat(view.Elevation).IsEqual(limits.ElevationMin);
        AssertThat(camera.GlobalPosition.Y).IsEqualApprox(camera.Target.Y, 0.001f);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
    }

    [TestCase]
    public async Task At_the_zoom_out_limit_nothing_in_the_frame_looks_past_the_backdrops_edges()
    {
        var runner = ISceneRunner.Load(MainScene);
        var benchModel = (Node3D)runner.FindChild("BenchModel");
        var camera = CameraOf(runner);
        var wall = MeshBox((Node3D)benchModel.FindChild("backdrop", true, false)!);
        await ZoomOutFully(runner);

        // from the lowest eye to the highest, the whole border of the 640x480 frame: a ray that reaches the wall's plane
        // (above the bench's feet) lands on the wall, not beside it, above it or below it
        foreach (var drag in new[] { -400, 400 })
        {
            await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, drag));
            await runner.SimulateFrames(2);
            for (var i = 0; i <= 32; i++)
            {
                foreach (var point in new[] { new Vector2(i * 20, 0), new Vector2(i * 20, 480), new Vector2(0, i * 15), new Vector2(640, i * 15) })
                {
                    var origin = camera.ProjectRayOrigin(point);
                    var direction = camera.ProjectRayNormal(point);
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
            original.ElevationMax / 2,
            original.ElevationStart / 2,
            original.ZoomOut,
            original.ZoomIn,
        };
        extras[ModelData.ViewClosedKey] = numbers;
        bench.CaseBody.SetMeta("extras", extras);
        bench.ApplyModelData();

        await Drag(runner, MouseButton.Left, Start, Start + new Vector2(0, 400));
        AssertThat(view.Elevation).IsEqual(original.ElevationMax / 2);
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
        runner.SetMousePosition(Start);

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

        for (var i = 0; i < 200; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var i = 0; i < 200; i++)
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

        var start = view.Distance;
        runner.SimulateKeyPress(Key.Plus);
        await runner.AwaitInputProcessed();
        var closer = view.Distance;
        AssertThat(closer).IsLess(start);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        runner.SimulateKeyPress(Key.Minus);
        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsGreater(closer);

        for (var i = 0; i < 200; i++)
        {
            runner.SimulateKeyPress(Key.Plus);
        }

        await runner.AwaitInputProcessed();
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        for (var i = 0; i < 200; i++)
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
        await Drag(runner, MouseButton.Right, Start, Start + new Vector2(0, -40));
        AssertThat(view.Distance).IsLess(start);
        var closer = view.Distance;
        await Drag(runner, MouseButton.Right, Start, Start + new Vector2(0, 40));
        AssertThat(view.Distance).IsGreater(closer);

        await Drag(runner, MouseButton.Right, Start, Start + new Vector2(0, -2000));
        AssertThat(view.Distance).IsEqual(limits.ZoomIn);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);
        await Drag(runner, MouseButton.Right, Start, Start + new Vector2(0, 2000));
        AssertThat(view.Distance).IsEqual(limits.ZoomOut);
        AssertThat(AngleToCase(runner)).IsLess(FacingTolerance);

        // a right-drag only zooms: the case is not turned and the eye does not move on its arc
        AssertThat(BenchOf(runner).Turntable.Rotation.Y).IsEqual(yaw);
        AssertThat(view.Elevation).IsEqual(elevation);
    }
}
