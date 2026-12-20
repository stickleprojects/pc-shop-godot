using System.Threading.Tasks;
using GdUnit4;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>Proves the in-engine runner works: the main scene loads and takes a simulated key.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SmokeTest
{
    [TestCase]
    public async Task Main_scene_loads_and_takes_a_key()
    {
        using var runner = SceneRunners.Load("res://scenes/main.tscn");
        var tree = runner.Scene().GetTree();
        try
        {
            AssertThat(runner.Scene()).IsNotNull();
            runner.SimulateKeyPress(Godot.Key.Escape);
            await runner.AwaitInputProcessed();
            AssertThat(tree.Paused).IsTrue();
        }
        finally
        {
            // The Esc menu pauses the tree, which outlives this scene: leave it running for the next suite.
            tree.Paused = false;
        }
    }
}
