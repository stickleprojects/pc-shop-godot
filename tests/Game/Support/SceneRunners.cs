using GdUnit4;

namespace PcShop.Tests;

/// <summary>How the in-engine tests load a scene to run: so that the scene is freed when the test ends.</summary>
internal static class SceneRunners
{
    /// <summary>
    /// Loads <paramref name="scene"/> into a scene runner that frees the scene when the runner is disposed. Declare it with
    /// <c>using</c>, so it is disposed when the test ends, pass or fail. GdUnit4's own <c>ISceneRunner.Load</c> keeps the
    /// scene by default: disposing the runner only takes it out of the tree, and every node in it is left behind as an
    /// orphan for the rest of the run (0009-test-orphan-nodes).
    /// </summary>
    /// <param name="scene">The scene's resource path.</param>
    public static ISceneRunner Load(string scene) => ISceneRunner.Load(scene, autoFree: true);
}
