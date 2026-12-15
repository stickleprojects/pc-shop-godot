using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC12 (the pixels): near-black edges along every silhouette edge of the case (top, bottom, left and right) when the view is still; off during a drag, back after it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class OutlinesTest
{
    // Chosen, not derived: how far either side of a silhouette edge, in pixels, its outline may be found: the edge is
    // projected from the mesh and the outline drawn by the edge shader, so the two may sit a little apart.
    private const int Band = 3;

    // Chosen, not derived: how many points along each silhouette edge are looked at.
    private const int Samples = 8;

    // Chosen, not derived: the share of each edge left unsampled at either end, where edges meet and the outline
    // turns a corner.
    private const float EdgeEndMargin = 0.1f;

    // Chosen, not derived: the shortest hull edge, in pixels, that a person sees as an edge rather than a cut-off
    // corner of a foot or a screw.
    private const float MinimumEdge = 30f;

    // A box's silhouette has at least its top, bottom, left and right edges.
    private const int FewestSilhouetteEdges = 4;

    // The case's silhouette: the edges of the convex hull of its projected vertices (the case, its cover and screws).
    private static List<(Vector2 From, Vector2 To)> SilhouetteEdges(ISceneRunner runner)
    {
        var camera = CameraOf(runner);
        var corners = new List<Vector2>();
        var caseBody = BenchOf(runner).CaseBody;
        var meshes = Nodes.FindAll<MeshInstance3D>(caseBody, "*").ToList();
        if (caseBody is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        foreach (var mesh in meshes)
        {
            foreach (var vertex in mesh.Mesh.GetFaces())
            {
                corners.Add(ToScreen(camera, mesh.GlobalTransform * vertex));
            }
        }

        var hull = Geometry2D.ConvexHull(corners.ToArray());
        var edges = new List<(Vector2, Vector2)>();
        for (var i = 0; i < hull.Length - 1; i++)
        {
            // Not the short cut-off corners of the feet and screws: only the edges a person sees as edges.
            if (hull[i].DistanceTo(hull[i + 1]) >= MinimumEdge)
            {
                edges.Add((hull[i], hull[i + 1]));
            }
        }

        return edges;
    }

    // How many of the samples along one silhouette edge have a near-black pixel within a few pixels of the edge.
    private static int SamplesWithOutline(Image frame, (Vector2 From, Vector2 To) edge)
    {
        var sampled = 1 - EdgeEndMargin - EdgeEndMargin;
        var found = 0;
        for (var n = 0; n < Samples; n++)
        {
            var at = edge.From.Lerp(edge.To, EdgeEndMargin + (sampled * n / (Samples - 1)));
            var x0 = (int)Mathf.Round(at.X);
            var y0 = (int)Mathf.Round(at.Y);
            var hit = false;
            for (var y = Mathf.Max(0, y0 - Band); y <= Mathf.Min(TestFrames.Height - 1, y0 + Band) && !hit; y++)
            {
                for (var x = Mathf.Max(0, x0 - Band); x <= Mathf.Min(TestFrames.Width - 1, x0 + Band) && !hit; x++)
                {
                    hit = IsNearBlack(frame.GetPixel(x, y));
                }
            }

            if (hit)
            {
                found++;
            }
        }

        return found;
    }

    // The fewest samples, over all of the case's silhouette edges, that have an outline; and which edge it was.
    private static (int Fewest, string Edge) WeakestEdge(Image frame, ISceneRunner runner)
    {
        var fewest = int.MaxValue;
        var which = string.Empty;
        foreach (var edge in SilhouetteEdges(runner))
        {
            var count = SamplesWithOutline(frame, edge);
            if (count < fewest)
            {
                fewest = count;
                which = $"{edge.From} to {edge.To}";
            }
        }

        return (fewest, which);
    }

    // There are at least the edges a box shows, and every one has an outline along all but at most one of its samples.
    private static void AssertOutlinedAllRound(Image frame, ISceneRunner runner)
    {
        AssertThat(SilhouetteEdges(runner).Count).IsGreaterEqual(FewestSilhouetteEdges);
        var (fewest, edge) = WeakestEdge(frame, runner);
        AssertThat(fewest).OverrideFailureMessage($"the silhouette edge {edge} has an outline on only {fewest} of {Samples} samples").IsGreaterEqual(Samples - 1);
    }

    [TestCase]
    public async Task A_still_view_has_a_near_black_edge_along_the_silhouette()
    {
        using var runner = SceneRunners.Load(MainScene);
        var frame = await Capture(runner);
        Save(frame, "outlines_still.png");
        AssertOutlinedAllRound(frame, runner);
    }

    [TestCase]
    public async Task During_a_drag_the_edges_are_off_and_after_it_they_are_back()
    {
        using var runner = SceneRunners.Load(MainScene);
        // a drag in progress with the view held still, so the same edge positions apply before, during and after
        runner.SetMousePosition(BenchPoints.EmptyBench);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var during = await Capture(runner);
        Save(during, "outlines_during_drag.png");
        AssertThat(SilhouetteEdges(runner).Sum(edge => SamplesWithOutline(during, edge))).IsEqual(0);

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        // The pointer left over the cover would highlight it (yellow edges); take it off the case.
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var after = await Capture(runner);
        AssertOutlinedAllRound(after, runner);
    }
}
