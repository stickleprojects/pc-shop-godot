using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.FrameHelpers;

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

    // The panels of the HUD are drawn over the case and are near-black themselves, so a sample under one says nothing about the outline: it is left out.
    // Plenty of samples must still be looked at: at least this share (one in this many) of all the samples of the silhouette.
    private const int ShareOfSamplesKept = 2;

    // The panels of the HUD that are shown now, as frame rectangles, grown by the band within which an outline is looked for.
    private static List<Rect2> HudPanels(ISceneRunner runner) =>
        Nodes.FindAll<PanelContainer>(HudOf(runner), "*", atLeast: 0).Where(panel => panel.IsVisibleInTree()).Select(panel => panel.GetGlobalRect().Grow(Band)).ToList();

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

    // How many of the samples along one silhouette edge have a near-black pixel within a few pixels of the edge, and how many samples were looked at
    // (those not under a panel of the HUD).
    private static (int Found, int Considered) SamplesWithOutline(Image frame, (Vector2 From, Vector2 To) edge, IReadOnlyList<Rect2> panels)
    {
        var sampled = 1 - EdgeEndMargin - EdgeEndMargin;
        var found = 0;
        var considered = 0;
        for (var n = 0; n < Samples; n++)
        {
            var at = edge.From.Lerp(edge.To, EdgeEndMargin + (sampled * n / (Samples - 1)));
            if (panels.Any(panel => panel.HasPoint(at)))
            {
                continue;
            }

            considered++;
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

        return (found, considered);
    }

    // The most samples, over all of the case's silhouette edges, that were looked at and have no outline; which edge it was; and how many samples were looked at in all.
    private static (int Missing, string Edge, int Considered) WeakestEdge(Image frame, ISceneRunner runner)
    {
        var panels = HudPanels(runner);
        var most = 0;
        var which = string.Empty;
        var all = 0;
        foreach (var edge in SilhouetteEdges(runner))
        {
            var (found, considered) = SamplesWithOutline(frame, edge, panels);
            all += considered;
            if (considered - found > most)
            {
                most = considered - found;
                which = $"{edge.From} to {edge.To}";
            }
        }

        return (most, which, all);
    }

    // There are at least the edges a box shows, and every one has an outline along all but at most one of its samples.
    private static void AssertOutlinedAllRound(Image frame, ISceneRunner runner)
    {
        AssertThat(SilhouetteEdges(runner).Count).IsGreaterEqual(FewestSilhouetteEdges);
        var (missing, edge, considered) = WeakestEdge(frame, runner);
        AssertThat(considered).OverrideFailureMessage($"only {considered} samples are clear of the HUD's panels").IsGreaterEqual(SilhouetteEdges(runner).Count * Samples / ShareOfSamplesKept);
        AssertThat(missing).OverrideFailureMessage($"the silhouette edge {edge} has no outline on {missing} of {Samples} samples").IsLessEqual(1);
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
        var panels = HudPanels(runner);
        var drawn = SilhouetteEdges(runner).Select(edge => SamplesWithOutline(during, edge, panels)).ToList();
        AssertThat(drawn.Sum(edge => edge.Found)).OverrideFailureMessage("an edge is drawn during a drag").IsEqual(0);
        AssertThat(drawn.Sum(edge => edge.Considered)).OverrideFailureMessage("too few samples are clear of the HUD's panels").IsGreaterEqual(drawn.Count * Samples / ShareOfSamplesKept);

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        // The pointer left over the cover would highlight it (yellow edges); take it off the case.
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var after = await Capture(runner);
        AssertOutlinedAllRound(after, runner);
    }
}
