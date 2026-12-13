using GdUnit4;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>Proves the in-engine runner works: the main scene loads and takes a simulated key.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SmokeTest
{
    [TestCase]
    public void Main_scene_loads_and_takes_a_key()
    {
        var runner = ISceneRunner.Load("res://scenes/main.tscn");
        AssertThat(runner.Scene()).IsNotNull();
        runner.SimulateKeyPress(Godot.Key.Escape);
        AssertThat(runner.Scene()).IsNotNull();
    }
}
