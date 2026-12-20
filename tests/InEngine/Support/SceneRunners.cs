using GdUnit4;

namespace PcShop.Tests.Support;

/// <summary>How the in-engine tests load a scene to run: so that the scene is freed when the test ends.</summary>
public static class SceneRunners
{
    /// <summary>
    /// Loads <paramref name="scene"/> into a scene runner that frees the scene when the runner is disposed. Declare it with
    /// <c>using</c>, so it is disposed when the test ends, pass or fail. GdUnit4's own <c>ISceneRunner.Load</c> keeps the
    /// scene by default: disposing the runner only takes it out of the tree, and every node in it is left behind as an
    /// orphan for the rest of the run (0009-test-orphan-nodes).
    /// </summary>
    /// <remarks>
    /// The game runs on the fixed test job (<see cref="ShopDataPath.TestJob"/>) unless a test has named another data file with
    /// <see cref="ShopDataPath.Use"/> before loading, so a longer shipped first job does not slow or change the other tests (0021 R5).
    /// </remarks>
    /// <param name="scene">The scene's resource path.</param>
    public static ISceneRunner Load(string scene) => Load(scene, TestClock.Normal);

    /// <summary>
    /// As <see cref="Load(string)"/>, with the game's clock running <paramref name="clockFactor"/> times faster than real
    /// time (<c>Engine.TimeScale</c>). Only a suite that waits for the game and does not measure a duration names
    /// <see cref="TestClock.Fast"/>; the factor is put back to 1 when the runner is disposed.
    /// </summary>
    /// <param name="scene">The scene's resource path.</param>
    /// <param name="clockFactor">How many times faster than real time the game's clock runs.</param>
    public static ISceneRunner Load(string scene, double clockFactor)
    {
        ShopDataPath.EnsureTestJob();
        var runner = ISceneRunner.Load(scene, autoFree: true);
        if (clockFactor != TestClock.Normal)
        {
            runner.SetTimeFactor(clockFactor);
        }

        return runner;
    }
}
