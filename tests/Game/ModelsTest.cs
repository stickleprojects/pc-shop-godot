using System.Collections.Generic;
using GdUnit4;
using Godot;
using PcShop.Core;
using static GdUnit4.Assertions;

namespace PcShop.Tests;

/// <summary>The models exported from assets/models/models.blend import into Godot with their named points.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ModelsTest
{
    private const string CasePath = "res://assets/models/case_at_desktop.glb";

    private static List<string> NamesIn(Node scene)
    {
        var names = new List<string>();
        foreach (var node in scene.FindChildren("*", "", true, false))
        {
            names.Add(node.Name.ToString());
        }
        return names;
    }

    [TestCase]
    public void Case_has_five_screw_points()
    {
        var caseScene = GD.Load<PackedScene>(CasePath).Instantiate();
        var screws = NamesIn(caseScene).FindAll(n => n.StartsWith("screw", System.StringComparison.Ordinal));
        caseScene.Free();
        AssertThat(screws.Count).IsEqual(5);
    }

    [TestCase]
    public void Every_model_imports()
    {
        foreach (var path in new[]
        {
            CasePath,
            "res://assets/models/cover.glb",
            "res://assets/models/screw_m3.glb",
            "res://assets/models/bench.glb",
        })
        {
            var scene = GD.Load<PackedScene>(path);
            AssertThat(scene).IsNotNull();
            var node = scene.Instantiate();
            AssertThat(node).IsNotNull();
            node.Free();
        }
    }

    [TestCase]
    public void Screw_points_read_with_underscores()
    {
        // Godot allows no dots in node names: Blender's screw.M3.01 imports as screw_M3_01
        var caseScene = GD.Load<PackedScene>(CasePath).Instantiate();
        var names = NamesIn(caseScene);
        caseScene.Free();
        for (var n = 1; n <= 5; n++)
        {
            AssertThat(names.Contains(ModelNames.ToGodotName($"screw.M3.0{n}"))).IsTrue();
        }
    }
}
