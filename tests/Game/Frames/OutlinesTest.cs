using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.Frames.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>AC12 (the pixels): near-black edges along the case's silhouette when the view is still; off during a drag, back after it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class OutlinesTest
{
    private const int NearBlack = 24;
    private const int Band = 3;
    private const int Samples = 8;
    private static readonly Vector2 Start = new(320, 240);
    private static readonly Vector2I FrameSize = new(640, 480);

    private static bool IsNearBlack(Color c) => c.R8 <= NearBlack && c.G8 <= NearBlack && c.B8 <= NearBlack;

    // How many of the samples along the case's top back edge have a near-black pixel within a few pixels of the edge.
    private static int EdgeSamplesWithOutline(Image frame, ISceneRunner runner)
    {
        var camera = CameraOf(runner);
        var box = MeshBox(BenchOf(runner).CaseBody);
        var found = 0;
        for (var n = 0; n < Samples; n++)
        {
            var along = 0.1f + (0.8f * n / (Samples - 1));
            var edge = ToScreen(camera, new Vector3(box.Position.X + (box.Size.X * along), box.End.Y, box.Position.Z));
            var x = Mathf.Clamp((int)edge.X, 0, FrameSize.X - 1);
            for (var y = Mathf.Max(0, (int)edge.Y - Band); y <= Mathf.Min(FrameSize.Y - 1, (int)edge.Y + Band); y++)
            {
                if (IsNearBlack(frame.GetPixel(x, y)))
                {
                    found++;
                    break;
                }
            }
        }

        return found;
    }

    [TestCase]
    public async Task A_still_view_has_a_near_black_edge_along_the_silhouette()
    {
        var runner = ISceneRunner.Load(MainScene);
        var frame = await Capture(runner);
        Save(frame, "outlines_still.png");
        AssertThat(EdgeSamplesWithOutline(frame, runner)).IsGreaterEqual(Samples - 1);
    }

    [TestCase]
    public async Task During_a_drag_the_edges_are_off_and_after_it_they_are_back()
    {
        var runner = ISceneRunner.Load(MainScene);
        // a drag in progress with the view held still, so the same edge positions apply before, during and after
        runner.SetMousePosition(Start);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var during = await Capture(runner);
        Save(during, "outlines_during_drag.png");
        AssertThat(EdgeSamplesWithOutline(during, runner)).IsEqual(0);

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var after = await Capture(runner);
        AssertThat(EdgeSamplesWithOutline(after, runner)).IsGreaterEqual(Samples - 1);
    }
}
