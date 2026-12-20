extern alias game;

using game::PcShop.Game;
using game::PcShop.Tests;
using GdUnit4;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>Proves the test project reaches the game: its main scene loads here with the game's own C# class.</summary>
[TestSuite]
[RequireGodotRuntime]
public class MainSceneTest
{
    [TestCase]
    public void The_games_main_scene_loads_with_its_script()
    {
        using var runner = SceneRunners.Load("res://scenes/main.tscn", TestClock.Fast);
        AssertThat(runner.Scene() is Bench).IsTrue();
    }
}
