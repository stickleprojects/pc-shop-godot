using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;

namespace PcShop.Tests;

/// <summary>What the bench tests share: finding the parts of the main scene, and driving the mouse.</summary>
internal static class BenchHelpers
{
    public const string MainScene = "res://scenes/main.tscn";

    public static Bench BenchOf(ISceneRunner runner) => (Bench)runner.Scene();

    public static CameraRig CameraOf(ISceneRunner runner) => (CameraRig)runner.FindChild("Camera");

    public static PartPicker PickerOf(ISceneRunner runner) => (PartPicker)runner.FindChild("PartPicker");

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
        runner.SetMousePosition(from);
        runner.SimulateMouseButtonPress(button);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(to);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(button);
        await runner.AwaitInputProcessed();
    }

    /// <summary>Turns the case by about <paramref name="degrees"/> with a left drag (0.4 degrees a pixel), then lets the view settle.</summary>
    public static async Task TurnBy(ISceneRunner runner, float degrees)
    {
        var from = new Vector2(320, 240);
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

    public static async Task Click(ISceneRunner runner, Control control)
    {
        runner.SetMousePosition(control.GlobalPosition + (control.Size / 2));
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }
}
