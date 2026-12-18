using System;
using System.IO;
using System.Threading.Tasks;
using GdUnit4;
using static GdUnit4.Assertions;
using Godot;
using PcShop.Game;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// The pictures of one part alone, for the test bench's report (0028), made by <c>tools/part_bench.sh PART_ID</c>: the part's committed <c>model.glb</c>, read from its
/// own folder and not changed, on a neutral floor under the game's lighting, 640x480, from four angles: front, left, right and above. It checks, with the variable set, that two renderings of each angle in one run are the same picture (AC4; the frame suites compare pixels exactly); with no
/// <c>PART_BENCH_ID</c> in the environment it ends at once, so <c>make frames</c> is not slowed by it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartBenchPicturesTest
{
    private const string PartVariable = "PART_BENCH_ID";
    private const string OutVariable = "PART_BENCH_OUT";
    private const string Scene = "res://scenes/part_bench.tscn";
    private const string ModelFile = "model.glb";

    // Where the shipped parts and the test library's parts are, in the order the bench looks.
    private static readonly string[] Libraries = ["res://assets/parts", "res://tests/Game/Fixtures/parts"];

    // Chosen, not derived: the four angles, each the direction the eye is in from the part (the part's front is its +Z side, left is -X, right is +X).
    private static readonly (string Name, Vector3 Direction)[] Angles =
    [
        ("front", new Vector3(0, 0.15f, 1)),
        ("left", new Vector3(-1, 0.15f, 0)),
        ("right", new Vector3(1, 0.15f, 0)),
        ("above", new Vector3(0, 1, 0.2f)),
    ];

    // Chosen, not derived: how much of the picture the part's bounding sphere fills; a margin so no edge is cut off.
    private const float Margin = 1.15f;

    // Chosen, not derived: the floor's size, a multiple of the part's widest side so the floor reaches past the part from every angle, and its thickness in metres.
    private const float FloorSpread = 4f;
    private const float FloorThickness = 0.01f;

    // The camera's range, as the game's close view sets it (HandView): near a small share of the part's size, far a multiple of the distance.
    private const float NearNearShare = 0.02f;
    private const float FarMultiple = 4f;

    // The field of view is halved to get the half-angle (and the box's size to get its radius).
    private const float Half = 0.5f;

    [TestCase]
    public async Task Pictures_of_the_part_alone()
    {
        var id = System.Environment.GetEnvironmentVariable(PartVariable);
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var outDir = System.Environment.GetEnvironmentVariable(OutVariable) ?? throw new InvalidOperationException($"{OutVariable} is not set");
        Directory.CreateDirectory(outDir);
        using var runner = SceneRunners.Load(Scene);
        var stage = Nodes.Find<Node3D>(runner, "Stage");
        stage.AddChild(LoadModel(id));
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var box = BoundsOf(stage);
        var floor = Nodes.Find<MeshInstance3D>(runner, "Floor");
        // the floor only receives the part's shadow: as a caster it adds nothing and its big box coarsens the shadow map
        floor.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var widest = Mathf.Max(box.Size.X, Mathf.Max(box.Size.Y, box.Size.Z));
        floor.Scale = new Vector3(widest * FloorSpread, FloorThickness, widest * FloorSpread);
        floor.Position = new Vector3(box.GetCenter().X, box.Position.Y - (FloorThickness * Half), box.GetCenter().Z);
        var camera = Nodes.Find<Camera3D>(runner, "Camera");
        Nodes.Find<Outlines>(runner, "Outlines").Watch(camera, null);
        var distance = box.Size.Length() * Half * Margin / Mathf.Sin(Mathf.DegToRad(camera.Fov) * Half);
        foreach (var (name, direction) in Angles)
        {
            camera.Position = box.GetCenter() + (direction.Normalized() * distance);
            camera.LookAt(box.GetCenter(), Vector3.Up);
            // the range the game's close view gives its camera, so the shadows are as sharp as there
            camera.Near = box.Size.Length() * Half * NearNearShare;
            camera.Far = distance * FarMultiple;
            await runner.SimulateFrames(TestFrames.CaptureFrames);
            var frame = await Capture(runner);
            var again = await Capture(runner);
            AssertThat(Differing(frame, again)).OverrideFailureMessage($"two renderings of the {name} angle differ").IsEqual(0);
            frame.SavePng(Path.Combine(outDir, $"alone_{name}.png"));
        }

    }

    // The part's model as the folder holds it, read straight from its glb.
    private static Node3D LoadModel(string id)
    {
        foreach (var library in Libraries)
        {
            // a part the game imports is loaded as the game loads it (with the import's shadow meshes, so no shadow acne); one that is not (the test library's) is read from its glb
            if (ResourceLoader.Exists($"{library}/{id}/{ModelFile}") && GD.Load<PackedScene>($"{library}/{id}/{ModelFile}") is { } imported)
            {
                return imported.Instantiate<Node3D>();
            }

            var path = ProjectSettings.GlobalizePath($"{library}/{id}/{ModelFile}");
            if (!File.Exists(path))
            {
                continue;
            }

            var state = new GltfState();
            var document = new GltfDocument();
            var error = document.AppendFromFile(path, state);
            if (error != Error.Ok)
            {
                throw new InvalidOperationException($"{path}: could not be read ({error})");
            }

            return (Node3D)document.GenerateScene(state);
        }

        throw new InvalidOperationException($"no part {id} with a {ModelFile} in {string.Join(", ", Libraries)}");
    }

    // The box round every mesh under the node, in the world.
    private static Aabb BoundsOf(Node root)
    {
        Aabb? box = null;
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(root, "*"))
        {
            var world = mesh.GlobalTransform * mesh.GetAabb();
            box = box is { } known ? known.Merge(world) : world;
        }

        return box ?? throw new InvalidOperationException("the part's model has no mesh");
    }
}
