using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;

namespace PcShop.Tests;

/// <summary>What the bench tests share: finding the parts of the main scene, and driving the mouse.</summary>
internal static class BenchHelpers
{
    /// <summary>The game's main scene, the one the bench tests load.</summary>
    public const string MainScene = "res://scenes/main.tscn";

    /// <summary>
    /// The longest a cover trip (the eye easing out, the cover's <see cref="CoverSequence.TravelSeconds"/> of travel,
    /// the eye easing back) is waited for: many times its length, because CI and the laptop run under load.
    /// </summary>
    public static readonly TimeSpan CoverTripTimeout = TimeSpan.FromSeconds(CoverSequence.TravelSeconds * 16);

    /// <summary>The scene's root, as the <see cref="Bench"/> it is.</summary>
    public static Bench BenchOf(ISceneRunner runner) => (Bench)runner.Scene();

    /// <summary>The scene's <c>Camera</c> node, as the <see cref="CameraRig"/> it is.</summary>
    public static CameraRig CameraOf(ISceneRunner runner) => (CameraRig)runner.FindChild("Camera");

    /// <summary>The scene's <c>PartPicker</c> node.</summary>
    public static PartPicker PickerOf(ISceneRunner runner) => (PartPicker)runner.FindChild("PartPicker");

    /// <summary>The scene's <c>Hud</c> node.</summary>
    public static Hud HudOf(ISceneRunner runner) => (Hud)runner.FindChild("Hud");

    /// <summary>The world box of one mesh node (not its children).</summary>
    public static Aabb OwnBox(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.GetAabb();

    /// <summary>The union of the world boxes of <paramref name="root"/> (when it is a mesh) and every mesh under it.</summary>
    public static Aabb MeshBox(Node root)
    {
        var first = true;
        var box = new Aabb();
        void Add(MeshInstance3D mesh)
        {
            box = first ? OwnBox(mesh) : box.Merge(OwnBox(mesh));
            first = false;
        }

        if (root is MeshInstance3D own)
        {
            Add(own);
        }

        foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            Add((MeshInstance3D)node);
        }

        return box;
    }

    /// <summary>Angle in degrees between where the camera looks and the direction to <paramref name="point"/>.</summary>
    public static double AngleToDegrees(Camera3D camera, Vector3 point)
    {
        var forward = -camera.GlobalBasis.Z;
        var toPoint = (point - camera.GlobalPosition).Normalized();
        return Mathf.RadToDeg(forward.AngleTo(toPoint));
    }

    /// <summary>How far, in degrees, the camera's view direction is from the middle of the case.</summary>
    public static double AngleToCase(ISceneRunner runner) =>
        AngleToDegrees(CameraOf(runner), MeshBox(BenchOf(runner).CaseBody).GetCenter());

    /// <summary>Presses <paramref name="button"/> at <paramref name="from"/>, moves to <paramref name="to"/> and lets go.</summary>
    public static async Task Drag(ISceneRunner runner, MouseButton button, Vector2 from, Vector2 to)
    {
        runner.SimulateMouseMove(from);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(button);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(to);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(button);
        await runner.AwaitInputProcessed();
    }

    /// <summary>Zooms right out, to the whole-bench limit, with the wheel (the way the player does).</summary>
    public static async Task ZoomOutFully(ISceneRunner runner)
    {
        for (var i = 0; i < 200; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        }

        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
    }

    /// <summary>Turns the case by about <paramref name="degrees"/> with a left drag (0.4 degrees a pixel) that starts on empty bench (a press on the cover is the cover's), then lets the view settle.</summary>
    public static async Task TurnBy(ISceneRunner runner, float degrees)
    {
        var from = new Vector2(4, 475);
        await Drag(runner, MouseButton.Left, from, from + new Vector2(degrees / 0.4f, 0));
        await runner.SimulateFrames(2);
    }

    /// <summary>The world positions of the centres of every triangle of the meshes at or under <paramref name="root"/>.</summary>
    public static List<Vector3> TriangleCentres(Node root)
    {
        var centres = new List<Vector3>();
        var meshes = new List<MeshInstance3D>();
        if (root is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            meshes.Add((MeshInstance3D)node);
        }

        foreach (var mesh in meshes)
        {
            var faces = mesh.Mesh.GetFaces();
            for (var i = 0; i + 2 < faces.Length; i += 3)
            {
                centres.Add(mesh.GlobalTransform * ((faces[i] + faces[i + 1] + faces[i + 2]) / 3f));
            }
        }

        return centres;
    }

    /// <summary>Clicks the middle of <paramref name="control"/> with the left button.</summary>
    public static async Task Click(ISceneRunner runner, Control control)
    {
        runner.SetMousePosition(control.GlobalPosition + (control.Size / 2));
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    /// <summary>A frame position (outside the tool bar) where the eye sees <paramref name="part"/> now, or null.</summary>
    public static Vector2? PointOn(ISceneRunner runner, Node3D part)
    {
        var camera = CameraOf(runner);
        var picker = PickerOf(runner);
        var bar = HudOf(runner).Toolbar.GetGlobalRect().Grow(8);
        foreach (var centre in TriangleCentres(part))
        {
            var at = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < 640 && at.Y < 480
                && !bar.HasPoint(at) && picker.PickAt(at, out _) is { } found && (found == part || part.IsAncestorOf(found)))
            {
                return at;
            }
        }

        return null;
    }

    /// <summary>The screws, in the order of their points.</summary>
    public static List<Node3D> Screws(ISceneRunner runner) =>
        runner.Scene().GetTree().GetNodesInGroup(Bench.ScrewGroup).Cast<Node3D>().ToList();

    /// <summary>
    /// Turns the case until <paramref name="screw"/> can be seen and returns where; the screw's own
    /// screen position, or null when no turn shows it.
    /// </summary>
    public static async Task<Vector2?> ShowScrew(ISceneRunner runner, Node3D screw)
    {
        for (var turn = 0; turn < 5; turn++)
        {
            if (PointOn(runner, screw) is { } at)
            {
                return at;
            }

            await TurnBy(runner, 90);
        }

        return null;
    }

    /// <summary>Chooses the screwdriver by clicking its button.</summary>
    public static async Task ChooseScrewdriver(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Toolbar.ScrewdriverButton);
    }
}
