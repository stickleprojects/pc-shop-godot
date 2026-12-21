using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, Kieron's playtest of 21 Dec 2026 ("the floppy power lead goes through the hard disk and through the case"): what is DRAWN, the boxes the game makes of each cable, stays out of every part and inside the
/// case, on the real parts of the first job, for every cable. The router's route being clean (<see cref="CableRoutingTest"/>) says nothing of the boxes drawn along it, which is where the chord-cutting was.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableDrawnTest
{
    // Chosen, not derived: the metres between the samples taken along a drawn box, how far inside a part's skin a sample must be to count, and how near an end of its cable a sample is no hit (a lead enters its part there).
    private const float SampleStep = 0.002f;
    private const float SkinDepth = 0.001f;
    private const float PlugReach = 0.03f;
    private const int FirstFew = 3;
    private const float Half = 0.5f;

    // The points of the box's cross section sampled at each step: its middle and its four corners.
    private static readonly (float X, float Y)[] Across = [(0, 0), (-1, -1), (-1, 1), (1, -1), (1, 1)];

    private static bool IsPickShape(MeshInstance3D mesh) => mesh.Mesh is BoxMesh { Material: BaseMaterial3D { AlbedoColor.A: 0 } };

    [TestCase]
    public async Task Every_box_drawn_for_every_cable_stays_out_of_every_part_and_inside_the_case()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var toFrame = BenchOf(runner).Turntable.GlobalTransform.AffineInverse();
        var parts = view.Space.PartBoxes().ToList();
        var bounds = view.Space.Bounds();
        var problems = new List<string>();
        var judged = 0;
        foreach (var (id, node) in view.Nodes)
        {
            var ends = new[] { view.Laid[id].Path[0], view.Laid[id].Path[^1] };
            foreach (var mesh in Nodes.FindAll<MeshInstance3D>(node, "*", atLeast: 0).Where(mesh => mesh.Mesh is BoxMesh && !mesh.Name.ToString().StartsWith("Plug_", System.StringComparison.Ordinal) && !IsPickShape(mesh)))
            {
                var box = (BoxMesh)mesh.Mesh;
                var local = toFrame * mesh.GlobalTransform;
                for (var along = -box.Size.Z * Half; along <= box.Size.Z * Half; along += SampleStep)
                {
                    foreach (var (x, y) in Across)
                    {
                        var point = local * new Vector3(x * box.Size.X * Half, y * box.Size.Y * Half, along);
                        if (ends.Any(end => point.DistanceTo(end) <= PlugReach))
                        {
                            continue;
                        }

                        judged++;
                        if (parts.Any(part => part.Grow(-SkinDepth).HasPoint(point)))
                        {
                            problems.Add($"{id} in a part at ({point.X:0.000}, {point.Y:0.000}, {point.Z:0.000})");
                        }
                        else if (!bounds.Grow(SkinDepth).HasPoint(point))
                        {
                            problems.Add($"{id} outside the case at ({point.X:0.000}, {point.Y:0.000}, {point.Z:0.000})");
                        }
                    }
                }
            }
        }

        AssertThat(judged).OverrideFailureMessage("no drawn box was judged").IsGreater(0);
        AssertThat(problems.Count).OverrideFailureMessage($"{problems.Count} samples of the drawn cables are wrong: {string.Join("; ", problems.Take(FirstFew))}").IsEqual(0);
    }
}
