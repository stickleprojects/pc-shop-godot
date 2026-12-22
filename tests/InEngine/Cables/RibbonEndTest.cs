using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using PcShop.Game.Cables;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, Kieron's playtest of 22 Dec 2026 ("twisting is fine for the routing, but look at floppy ribbon its vertical as it nears the floppy to fold at rightangles"): at every ribbon end, on the drives and on the
/// card's headers, the ribbon as drawn leaves its plug flat: along the way the plug points, with its width along the long side of the header as the part's model has it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class RibbonEndTest
{
    // Chosen, not derived: how far a header's outer face may lie from the plane through its connector point, in metres, and how near the line of one direction another must be, as the cosine between them.
    private const float FaceDepth = 0.001f;
    private const float SameWay = 0.999f;
    private const float Half = 0.5f;
    private const float PlacementGive = 0.001f;
    private const int VerticesPerTriangle = 3;

    // The corners of the faces of the model that lie in the plane of the connector's face and hold its point: the header the plug goes on, its face or its row of pins.
    private static List<Vector3> HeaderFace(ISceneRunner runner, Vector3 point, Vector3 normal)
    {
        var across = CablePieces.PlugAcross(normal);
        var other = normal.Cross(across);
        Vector2 OnFace(Vector3 at) => new((at - point).Dot(across), (at - point).Dot(other));
        var corners = new List<Vector3>();
        var frame = BenchOf(runner).Turntable.GlobalTransform.AffineInverse();
        foreach (var mesh in PartPicker.MeshesOf(BenchOf(runner).CaseBody))
        {
            var faces = mesh.Mesh.GetFaces().Select(vertex => (frame * mesh.GlobalTransform) * vertex).ToArray();
            for (var first = 0; first < faces.Length; first += VerticesPerTriangle)
            {
                Vector3[] triangle = [faces[first], faces[first + 1], faces[first + VerticesPerTriangle - 1]];
                if (triangle.All(at => Math.Abs((at - point).Dot(normal)) < FaceDepth) && Geometry2D.PointIsInsideTriangle(Vector2.Zero, OnFace(triangle[0]), OnFace(triangle[1]), OnFace(triangle[^1])))
                {
                    corners.AddRange(triangle);
                }
            }
        }

        return corners;
    }

    private static float Extent(IReadOnlyList<Vector3> corners, Vector3 along) => corners.Max(at => at.Dot(along)) - corners.Min(at => at.Dot(along));

    // The drawn boxes of the cable itself, as they stand in the case's frame: not its plug blocks.
    private static List<(Transform3D Place, float Length)> Runs(ISceneRunner runner, string id)
    {
        var frame = BenchOf(runner).Turntable.GlobalTransform.AffineInverse();
        return [.. MeshesOf(ViewOf(runner).Nodes[id]).Where(mesh => !mesh.Name.ToString().StartsWith("Plug_", StringComparison.Ordinal) && !mesh.HasMeta(BoxRunShape.PickKey))
            .Select(mesh => (frame * mesh.GlobalTransform, ((BoxMesh)mesh.Mesh).Size.Z / BoxRunShape.Overlap))];
    }

    [TestCase]
    public async Task Every_ribbon_end_is_drawn_flat_along_the_long_side_of_its_header()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var ends = 0;
        var problems = new List<string>();
        foreach (var cable in BenchOf(runner).Shop.Machine.Chassis.Cables.Where(cable => cable.Id.EndsWith("ribbon", StringComparison.Ordinal)))
        {
            foreach (var plug in cable.Plugs)
            {
                ends++;
                var (point, normal) = ViewOf(runner).Space.PointOf(plug.Home!);
                var across = CablePieces.PlugAcross(normal);
                var header = HeaderFace(runner, point, normal);
                var name = $"{cable.Id} plug {plug.Index}";
                if (header.Count == 0)
                {
                    problems.Add($"{name}: no face of a header at the connector point");
                }
                else if (Extent(header, across) <= Extent(header, normal.Cross(across)))
                {
                    problems.Add($"{name}: the header is {Extent(header, across):0.000} along the ribbon's width and {Extent(header, normal.Cross(across)):0.000} across it");
                }

                // the run that starts at the plug: flat along its normal for the flat end at least, its width along the header
                var runs = Runs(runner, cable.Id).Where(run => (run.Place.Origin - (normal * (run.Length * Half)) - point).Length() < PlacementGive).ToList();
                if (runs.Count != 1)
                {
                    problems.Add($"{name}: {runs.Count} runs start at the plug along its way out");
                    continue;
                }

                var (place, length) = runs[0];
                if (length < CablePieces.FlatEnd - PlacementGive || Math.Abs(place.Basis.Z.Normalized().Dot(normal)) < SameWay || Math.Abs(place.Basis.X.Normalized().Dot(across)) < SameWay)
                {
                    problems.Add($"{name}: the end run is {length:0.000} long, runs {place.Basis.Z.Normalized()} (plug {normal}), width {place.Basis.X.Normalized()} (header {across})");
                }
            }
        }

        AssertThat(ends).IsEqual(Ends);
        AssertThat(problems.Count).OverrideFailureMessage($"ribbon ends: {string.Join("; ", problems)}").IsEqual(0);
    }

    // The first job's two ribbons, two ends each: the card's two headers, the hard disk's and the floppy drive's.
    private const int Ends = 4;
}
