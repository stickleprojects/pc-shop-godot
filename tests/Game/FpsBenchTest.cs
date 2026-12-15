using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>AC22's tooling: the benchmark scene starts the real game and measures the opening size and the next whole multiple of the game's frame. The run itself needs a GPU and is `make fps`.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FpsBenchTest
{
    [TestCase]
    public void It_measures_the_opening_size_and_the_next_multiple_of_the_frame_up()
    {
        AssertThat(FpsBench.Sizes).IsEqual(new[] { TestFrames.Size * WindowFit.OpeningScale, TestFrames.Size * (WindowFit.OpeningScale + 1) });
        foreach (var size in FpsBench.Sizes)
        {
            AssertThat(size.X % TestFrames.Width).IsEqual(0);
            AssertThat(size.Y % TestFrames.Height).IsEqual(0);
        }
    }

    [TestCase]
    public async Task The_scene_plays_the_main_scene_while_it_measures()
    {
        using var runner = SceneRunners.Load("res://scenes/fps_bench.tscn");
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var main = Nodes.Find<Node>(runner.Scene(), "Main");
        AssertThat(Nodes.Find<Camera3D>(main, "Camera")).IsNotNull();
    }
}
