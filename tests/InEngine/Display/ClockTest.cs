using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Display;

/// <summary>The game's clock runs at normal speed unless a test changes it (0021 AC17), and a test's change does not outlive it.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ClockTest
{
    [TestCase]
    public async Task A_fresh_game_scene_runs_at_the_normal_clock_speed()
    {
        using var runner = SceneRunners.Load(BenchHelpers.MainScene);
        await runner.SimulateFrames(1);
        AssertThat(Engine.TimeScale).IsEqual(TestClock.Normal);
        TestClock.AssertNormal();
    }

    [TestCase]
    public async Task A_faster_clock_is_put_back_to_normal_when_the_runner_is_disposed()
    {
        using (var runner = SceneRunners.Load(BenchHelpers.MainScene, TestClock.Fast))
        {
            await runner.SimulateFrames(1);
            AssertThat(Engine.TimeScale).IsEqual(TestClock.Fast);
        }

        AssertThat(Engine.TimeScale).IsEqual(TestClock.Normal);
    }
}
