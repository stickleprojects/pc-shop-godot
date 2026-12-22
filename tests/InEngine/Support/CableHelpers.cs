using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Domain.Cables;
using PcShop.Game.Cables;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Support;

/// <summary>What the cable suites share (change 0038): the cover off with the cables laid, and finding where on the screen a plug or a connector is, as a player's eye does.</summary>
public static class CableHelpers
{
    /// <summary>How long laying every cable of the machine may take before a test gives up: far above the time limit of the routing itself (<c>cable_routing</c> in tests/time_limits.json), for a loaded runner.</summary>
    public static readonly TimeSpan LayingTimeout = TimeSpan.FromSeconds(30);

    // How far, in pixels, round the projected point of a connector a test looks for a pixel whose click lands on it.
    private const int ConnectorSearchPixels = 8;

    // Chosen, not derived: views of the open case from which the plugs and connectors are looked for, in turn: the start view, then from above and from each side, each a turn, a tilt and zoom steps.
    private static readonly (double Turn, double Tilt, int Zoom)[] Looks = [(0, 0, 0), (0, 25, 1), (60, 25, 1), (-60, 25, 1), (180, 25, 1), (0, 50, 2), (90, 40, 2), (-90, 40, 2)];

    /// <summary>The cables of the bench's machine.</summary>
    public static CableView ViewOf(ISceneRunner runner) => BenchOf(runner).Cables ?? throw new InvalidOperationException("the machine has no cables at this hint level");

    /// <summary>Waits until every cable has its route.</summary>
    public static Task Settled(ISceneRunner runner) => Wait.Until(runner, () => ViewOf(runner).IsSettled, LayingTimeout, "the cables to be laid");

    /// <summary>The case opened as a test's setup (<see cref="StartAt.CoverOff"/>), and the cables laid.</summary>
    public static async Task CablesShown(ISceneRunner runner)
    {
        await StartAt.CoverOff(runner);
        await Settled(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>The world position of the connector in the bench.</summary>
    public static Vector3 WorldPoint(ISceneRunner runner, Connector connector) => BenchOf(runner).Turntable.GlobalTransform * ViewOf(runner).Space.PointOf(connector).Point;

    /// <summary>A frame position where a click lands on the drawing of <paramref name="cable"/> now (the picker names the cable there, and no connector's mark is drawn over the spot), or null.</summary>
    public static Vector2? PointOnCable(ISceneRunner runner, Cable cable)
    {
        var view = ViewOf(runner);
        var picker = PickerOf(runner);
        var camera = CameraOf(runner);
        if (!view.Nodes.TryGetValue(cable.Id, out var node))
        {
            return null;
        }

        foreach (var mesh in MeshesOf(node))
        {
            foreach (var centre in TriangleCentres(mesh))
            {
                var at = camera.UnprojectPosition(centre);
                if (OnScreen(runner, camera, centre, at) && picker.PickAt(at, out _, out _) == node && view.ConnectorAt(camera.ProjectRayOrigin(at), camera.ProjectRayNormal(at), null, CableView.MarkReach) is null)
                {
                    return at;
                }
            }
        }

        return null;
    }

    /// <summary>A frame position where a click with the Cable tool means <paramref name="connector"/>, or null.</summary>
    public static Vector2? PointOnConnector(ISceneRunner runner, Connector connector)
    {
        var view = ViewOf(runner);
        var picker = PickerOf(runner);
        var camera = CameraOf(runner);
        var world = WorldPoint(runner, connector);
        var middle = camera.UnprojectPosition(world);
        for (var reach = 0; reach <= ConnectorSearchPixels; reach++)
        {
            foreach (var at in Ring(middle, reach))
            {
                if (OnScreen(runner, camera, world, at) && view.ConnectorAt(camera.ProjectRayOrigin(at), camera.ProjectRayNormal(at)) == connector)
                {
                    return at;
                }
            }
        }

        return null;
    }

    /// <summary>The frame position <paramref name="connector"/> itself is drawn at, where a player aims (no search for a pixel that happens to work), or null when it is off the screen in this view.</summary>
    public static Vector2? PointAtConnector(ISceneRunner runner, Connector connector)
    {
        var camera = CameraOf(runner);
        var world = WorldPoint(runner, connector);
        var at = camera.UnprojectPosition(world);
        return OnScreen(runner, camera, world, at) ? at : null;
    }

    /// <summary>Looks at the open case from each of a few views in turn, and returns the first point <paramref name="find"/> gives; the eye is left on the view it was found from. Null when no view shows it.</summary>
    public static async Task<Vector2?> ShowFrom(ISceneRunner runner, Func<Vector2?> find)
    {
        foreach (var (turn, tilt, zoom) in Looks)
        {
            await LookFrom(runner, turn, tilt, zoom);
            if (find() is { } at)
            {
                return at;
            }

            await LookBack(runner, turn, tilt, zoom);
        }

        return null;
    }

    /// <summary>Moves the mouse to <paramref name="at"/> and lets the game settle, as a player resting the pointer there.</summary>
    public static async Task Hover(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>The label shown beside the pointer now, or empty.</summary>
    public static string ShownLabel(ISceneRunner runner) => HudOf(runner).LabelVisible ? HudOf(runner).LabelText.Text : string.Empty;

    /// <summary>Presses and lets go of the left button at <paramref name="at"/>, the pointer having arrived there first, and lets the game settle.</summary>
    public static async Task ClickAt(ISceneRunner runner, Vector2 at)
    {
        await Drag(runner, MouseButton.Left, at, at);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>A click with the Cable tool on the cable where it is drawn: the cable is removed.</summary>
    public static async Task ClickCable(ISceneRunner runner, Cable cable)
    {
        var at = await ShowFrom(runner, () => PointOnCable(runner, cable)) ?? throw new InvalidOperationException($"no view shows the cable {cable.Id}");
        await ClickAt(runner, at);
    }

    /// <summary>A click on the connector where it is drawn, whatever is in front of it.</summary>
    public static async Task ClickConnector(ISceneRunner runner, Connector connector)
    {
        var at = await ShowFrom(runner, () => PointAtConnector(runner, connector)) ?? throw new InvalidOperationException($"no view shows the connector {connector.Id}");
        await ClickAt(runner, at);
    }

    /// <summary>The nodes of the cable's drawing that are meshes (its pieces and plugs).</summary>
    public static IEnumerable<MeshInstance3D> MeshesOf(Node3D cable) => Nodes.FindAll<MeshInstance3D>(cable, "*", atLeast: 0);

    private static bool OnScreen(ISceneRunner runner, Camera3D camera, Vector3 world, Vector2 at)
    {
        var bar = HudOf(runner).Toolbar.GetGlobalRect().Grow(ToolbarClearance);
        var ticket = HudOf(runner).Ticket.GetGlobalRect().Grow(ToolbarClearance);
        return !camera.IsPositionBehind(world) && at.X > 0 && at.Y > 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height && !bar.HasPoint(at) && !ticket.HasPoint(at);
    }

    // The pixels at the Chebyshev distance reach from middle: the middle itself for 0, then the square ring round it.
    private static IEnumerable<Vector2> Ring(Vector2 middle, int reach)
    {
        for (var dx = -reach; dx <= reach; dx++)
        {
            for (var dy = -reach; dy <= reach; dy++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == reach)
                {
                    yield return middle + new Vector2(dx, dy);
                }
            }
        }
    }
}
