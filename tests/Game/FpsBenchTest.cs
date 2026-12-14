using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>AC22's tooling: the benchmark scene starts the real game and measures whole multiples of the 640x480 frame. The run itself needs a GPU and is `make fps`.</summary>
[TestSuite]
[RequireGodotRuntime]
public class FpsBenchTest
{
    [TestCase]
    public void It_measures_1280x960_and_1920x1440()
    {
        AssertThat(FpsBench.Sizes).IsEqual(new[] { new Vector2I(1280, 960), new Vector2I(1920, 1440) });
        foreach (var size in FpsBench.Sizes)
        {
            AssertThat(size.X % 640).IsEqual(0);
            AssertThat(size.Y % 480).IsEqual(0);
        }
    }

    [TestCase]
    public async Task The_scene_plays_the_main_scene_while_it_measures()
    {
        var runner = ISceneRunner.Load("res://scenes/fps_bench.tscn");
        await runner.SimulateFrames(3);
        var main = runner.Scene().GetNodeOrNull<Node>("Main");
        AssertThat(main is not null).IsTrue();
        AssertThat(main!.GetNodeOrNull<Camera3D>("Camera") is not null).IsTrue();
    }
}
