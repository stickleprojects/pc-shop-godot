using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>AC1: the main scene shows the case, its cover and five screws on the bench, with a camera on the case.</summary>
[TestSuite]
[RequireGodotRuntime]
public class BenchSceneTest
{
    [TestCase]
    public void Scene_has_the_case_cover_five_screws_bench_and_camera()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);

        AssertThat(bench.CaseBody).IsNotNull();
        var benchModel = Nodes.Find<Node3D>(runner, "BenchModel");
        AssertThat(Nodes.Find<MeshInstance3D>(benchModel, "bench")).IsNotNull();
        AssertThat(Nodes.Find<MeshInstance3D>(benchModel, "backdrop")).IsNotNull();
        AssertThat(Nodes.InGroup<Node3D>(bench, Bench.CoverGroup).Count).IsEqual(1);
        AssertThat(Nodes.InGroup<Node3D>(bench, Bench.ScrewGroup).Count).IsEqual(BenchPoints.ScrewsOnCase);
        AssertThat(CameraOf(runner).Current).IsTrue();
        AssertThat(AngleToCase(runner)).IsLess(Tolerances.FacingDegrees);
    }

    [TestCase]
    public void Cover_and_screws_are_attached_to_the_case()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);

        var cover = Nodes.InGroup<Node3D>(bench, Bench.CoverGroup)[0];
        AssertThat(bench.CaseBody.IsAncestorOf(cover)).IsTrue();
        foreach (var screw in Nodes.InGroup<Node3D>(bench, Bench.ScrewGroup))
        {
            AssertThat(bench.CaseBody.IsAncestorOf(screw)).IsTrue();
            AssertThat(screw.GetParent().Name.ToString().StartsWith(ModelNames.ToGodotName("screw.M3."), System.StringComparison.Ordinal)).IsTrue();
        }
    }

    [TestCase]
    public void Case_rests_on_the_bench_top()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);

        var benchTop = OwnBox(Nodes.Find<MeshInstance3D>(Nodes.Find<Node3D>(runner, "BenchModel"), "bench")).End.Y;
        var lowestPoint = MeshBox(bench.CaseBody).Position.Y;
        AssertThat(Mathf.Abs(lowestPoint - benchTop)).IsLess(Tolerances.Placed);
    }
}
