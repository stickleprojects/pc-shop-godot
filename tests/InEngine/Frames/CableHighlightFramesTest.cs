using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Cables;
using PcShop.Game.Display;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Change 0038, Kieron's playtest of 22 Dec 2026 ("hover over the floppy ribbon and it hilights a chunk of the floppy power cable too"; "hard disk ribbon highlights screw on the hard disk case too"):
/// hovering each cable changes pixels only on that cable as it is drawn (and under the hover label), by the real mouse.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableHighlightFramesTest
{
    // Chosen, not derived: how far outside a drawn triangle of the cable a pixel may change, in pixels: the rim and the black edge round it.
    private const float Reach = 5f;

    // Chosen, not derived: the fewest pixels a highlighted cable changes: two frames of a still view differ in none, and the shortest lead (P8, mostly under the supply) changes about twice this.
    private const int LeastChanged = 12;

    private const int VerticesPerTriangle = 3;

    // The triangles of the cable's drawn meshes (the pointer's fatter boxes aside) as they stand on the screen.
    private static List<Vector2[]> OnScreenTriangles(Camera3D camera, Node3D cable)
    {
        var triangles = new List<Vector2[]>();
        foreach (var mesh in MeshesOf(cable).Where(mesh => !mesh.HasMeta(BoxRunShape.PickKey)))
        {
            var faces = mesh.Mesh.GetFaces().Select(vertex => camera.UnprojectPosition(mesh.GlobalTransform * vertex)).ToArray();
            for (var first = 0; first < faces.Length; first += VerticesPerTriangle)
            {
                triangles.Add([faces[first], faces[first + 1], faces[first + VerticesPerTriangle - 1]]);
            }
        }

        return triangles;
    }

    private static bool IsNear(Vector2 pixel, Vector2[] triangle) =>
        Geometry2D.PointIsInsideTriangle(pixel, triangle[0], triangle[1], triangle[^1])
        || Enumerable.Range(0, triangle.Length).Any(side => pixel.DistanceTo(Geometry2D.GetClosestPointToSegment(pixel, triangle[side], triangle[(side + 1) % triangle.Length])) <= Reach);

    [TestCase]
    public async Task Hovering_each_cable_highlights_that_cable_and_nothing_else()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        HideJobPanels(runner);
        HideMonitor(runner);
        // the frame-rate counter changes by itself
        Nodes.Find<FpsView>(runner, "Fps").Visible = false;
        // a cable is hovered with the tool that works on it, as in the game
        await ChooseCable(runner);
        var problems = new List<string>();
        foreach (var cable in BenchOf(runner).Shop.Machine.Chassis.Cables)
        {
            var at = await ShowFrom(runner, () => PointOnCable(runner, cable)) ?? throw new System.InvalidOperationException($"no view shows {cable.Id}");
            runner.SetMousePosition(BenchPoints.EmptyBench);
            runner.SimulateMouseMove(BenchPoints.EmptyBench);
            await runner.AwaitInputProcessed();
            var before = await Capture(runner);
            runner.SimulateMouseMove(at);
            await runner.AwaitInputProcessed();
            var after = await Capture(runner);
            Save(after, $"cable_hover_{cable.Id}.png");
            AssertThat(PickerOf(runner).HoveredLabel).IsEqual(cable.Name);

            var triangles = OnScreenTriangles(CameraOf(runner), ViewOf(runner).Nodes[cable.Id]);
            var label = HudOf(runner).LabelPanel.GetGlobalRect();
            var changed = 0;
            var stray = new List<Vector2>();
            for (var y = 0; y < before.GetHeight(); y++)
            {
                for (var x = 0; x < before.GetWidth(); x++)
                {
                    var pixel = new Vector2(x, y);
                    if (Pack(before.GetPixel(x, y)) == Pack(after.GetPixel(x, y)) || label.Grow(1).HasPoint(pixel))
                    {
                        continue;
                    }

                    changed++;
                    if (!triangles.Any(triangle => IsNear(pixel, triangle)))
                    {
                        stray.Add(pixel);
                    }
                }
            }

            if (changed < LeastChanged || stray.Count > 0)
            {
                problems.Add($"{cable.Id}: {changed} pixels changed, {stray.Count} of them off the cable{(stray.Count > 0 ? $" (first at {stray[0]})" : string.Empty)}");
            }
        }

        AssertThat(problems.Count).OverrideFailureMessage($"off the cable: {string.Join("; ", problems)}").IsEqual(0);
    }
}
