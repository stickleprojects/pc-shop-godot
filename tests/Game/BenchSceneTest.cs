using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>AC1: the main scene shows the case, its cover and five screws on the bench, with a camera on the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class BenchSceneTest
{
    [TestCase]
    public void Scene_has_the_case_cover_five_screws_bench_and_camera()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);

        AssertThat(bench.CaseBody).IsNotNull();
        AssertThat(runner.FindChild("BenchModel").FindChild("bench", true, false) is MeshInstance3D).IsTrue();
        AssertThat(runner.FindChild("BenchModel").FindChild("backdrop", true, false) is MeshInstance3D).IsTrue();
        AssertThat(bench.GetTree().GetNodesInGroup(Bench.CoverGroup).Count).IsEqual(1);
        AssertThat(bench.GetTree().GetNodesInGroup(Bench.ScrewGroup).Count).IsEqual(5);
        AssertThat(CameraOf(runner).Current).IsTrue();
        AssertThat(AngleToCase(runner)).IsLess(2.0);
    }

    [TestCase]
    public void Cover_and_screws_are_attached_to_the_case()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);

        var cover = (Node3D)bench.GetTree().GetFirstNodeInGroup(Bench.CoverGroup);
        AssertThat(bench.CaseBody.IsAncestorOf(cover)).IsTrue();
        foreach (var node in bench.GetTree().GetNodesInGroup(Bench.ScrewGroup))
        {
            var screw = (Node3D)node;
            AssertThat(bench.CaseBody.IsAncestorOf(screw)).IsTrue();
            AssertThat(screw.GetParent().Name.ToString().StartsWith(ModelNames.ToGodotName("screw.M3."), System.StringComparison.Ordinal)).IsTrue();
        }
    }

    [TestCase]
    public void Case_rests_on_the_bench_top()
    {
        var runner = ISceneRunner.Load(MainScene);
        var bench = BenchOf(runner);

        var benchTop = OwnBox((MeshInstance3D)runner.FindChild("BenchModel").FindChild("bench", true, false)).End.Y;
        var lowestPoint = MeshBox(bench.CaseBody).Position.Y;
        AssertThat(Mathf.Abs(lowestPoint - benchTop)).IsLess(0.001f);
    }
}
