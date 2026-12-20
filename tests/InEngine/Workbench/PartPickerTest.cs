using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>
/// The picker keeps its list of pickable meshes instead of walking both pick roots on every pick, so the list has to follow the tree: a mesh put under
/// a root is picked at once, and one taken from under it is not, with no frame between (0019 M4). The pick itself is PartPicking's, tested in Core.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PartPickerTest
{
    private const string ProbeName = "Probe";

    // How far along the ray the probe is put, and how big it is: clear of everything on the bench, and wider than the ray's aim.
    private const float ProbeDistance = 1f;
    private const float ProbeSize = 0.2f;

    private static MeshInstance3D NewProbe()
    {
        var probe = new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * ProbeSize } };
        probe.SetMeta(ModelExtras.MetaKey, new Godot.Collections.Dictionary { [ModelData.LabelKey] = ProbeName });
        return probe;
    }

    // Puts the probe under `parent` on the ray through the empty bench point, and returns that point.
    private static Vector2 PutOnRay(ISceneRunner runner, MeshInstance3D probe, Node parent)
    {
        var camera = CameraOf(runner);
        var at = BenchPoints.EmptyBench;
        parent.AddChild(probe);
        probe.GlobalPosition = camera.ProjectRayOrigin(at) + (camera.ProjectRayNormal(at) * ProbeDistance);
        return at;
    }

    [TestCase]
    public void A_mesh_added_under_a_pick_root_is_picked_at_once()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        AssertThat(picker.PickAt(BenchPoints.EmptyBench, out _)).OverrideFailureMessage("the empty bench point already picks something").IsNull();
        foreach (var root in bench.PickRoots)
        {
            var probe = NewProbe();
            var at = PutOnRay(runner, probe, root);
            var picked = picker.PickAt(at, out var label);
            AssertThat(picked).OverrideFailureMessage($"a mesh added under {root.Name} is not picked").IsEqual(probe);
            AssertThat(label).IsEqual(ProbeName);
            probe.Free();
        }
    }

    [TestCase]
    public void A_mesh_taken_from_under_a_pick_root_is_not_picked_at_once()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        var probe = NewProbe();
        var at = PutOnRay(runner, probe, bench.PickRoots[0]);
        AssertThat(picker.PickAt(at, out _)).IsEqual(probe);

        // moved to the bench itself, outside both roots: still in the tree and shown, but no longer the picker's
        probe.GetParent().RemoveChild(probe);
        bench.AddChild(probe);
        AssertThat(picker.PickAt(at, out _)).OverrideFailureMessage("a mesh moved out from under the pick roots is still picked").IsNull();

        // and back under a root: picked again
        bench.RemoveChild(probe);
        bench.PickRoots[1].AddChild(probe);
        AssertThat(picker.PickAt(at, out _)).OverrideFailureMessage("a mesh moved back under a pick root is not picked").IsEqual(probe);

        // freed: the picker does not keep it (a stale list would hold a freed node)
        probe.Free();
        AssertThat(picker.PickAt(at, out _)).OverrideFailureMessage("a freed mesh is still picked").IsNull();
    }
}
