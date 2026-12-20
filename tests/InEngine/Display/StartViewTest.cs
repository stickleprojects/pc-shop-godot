using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>R1 (AC1, AC2): in the game's own scene, before the job is accepted, the whole parts box is in the 640x480 picture and no panel covers it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StartViewTest
{
    // The corners of a box (Aabb.GetEndpoint numbers them from 0).
    private const int BoxCorners = 8;

    // The box's rectangle in the picture, from where the real camera puts every corner of the real box; not clipped to the picture.
    private static Rect2 BoxOnScreen(ISceneRunner runner)
    {
        var camera = CameraOf(runner);
        var box = MeshBox(BenchOf(runner).PartsBox);
        var corners = Enumerable.Range(0, BoxCorners).Select(i => box.GetEndpoint(i)).ToList();
        AssertThat(corners.Any(camera.IsPositionBehind)).OverrideFailureMessage("part of the parts box is behind the eye").IsFalse();
        var points = corners.Select(camera.UnprojectPosition).ToList();
        var low = new Vector2(points.Min(p => p.X), points.Min(p => p.Y));
        return new Rect2(low, new Vector2(points.Max(p => p.X), points.Max(p => p.Y)) - low);
    }

    [TestCase]
    public async Task Before_the_job_is_accepted_the_whole_parts_box_is_in_the_picture()
    {
        using var runner = SceneRunners.Load(GameScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var view = CameraOf(runner).View!;
        AssertThat(BenchOf(runner).Shop.Job.State).IsEqual(JobState.Offered);
        AssertThat(view.Distance).IsEqual(view.Limits.ZoomOut);
        AssertThat(view.IsMoving).IsFalse();

        var box = BoxOnScreen(runner);
        var picture = new Rect2(Vector2.Zero, TestFrames.Size);
        AssertThat(picture.Encloses(box)).OverrideFailureMessage($"the parts box ({box}) is not wholly inside the picture ({picture})").IsTrue();
    }

    [TestCase]
    public async Task Before_the_job_is_accepted_no_visible_panel_overlaps_the_parts_box()
    {
        using var runner = SceneRunners.Load(GameScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var box = BoxOnScreen(runner);
        var panels = Nodes.FindAll<PanelContainer>(HudOf(runner), "*", atLeast: 0).Where(p => p.IsVisibleInTree()).ToList();
        // the ticket, the money, the stock, the bin and the tool bar are among them, so the check has something to check
        AssertThat(panels.Count).IsGreater(1);
        foreach (var panel in panels)
        {
            AssertThat(panel.GetGlobalRect().Intersects(box)).OverrideFailureMessage($"{panel.Name} ({panel.GetGlobalRect()}) overlaps the parts box ({box})").IsFalse();
        }
    }

    [TestCase]
    public async Task The_test_scene_that_accepts_at_once_starts_at_the_start_view_with_no_move()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var view = CameraOf(runner).View!;
        var start = StartViewOf(runner);
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.Distance).IsEqual(start.Distance);
        AssertThat(view.Elevation).IsEqual(start.Elevation);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
    }
}
