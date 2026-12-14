using System;
using System.Collections.Generic;
using System.Text.Json;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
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

    private static Node Load(string path) => GD.Load<PackedScene>(path).Instantiate();

    // The model's own (Blender root) node: Godot puts it under the scene's root node.
    private static Node RootNode(Node scene, string name) => scene.FindChild(name, true, false)!;

    private static Dictionary<string, string> LabelsIn(Node scene)
    {
        var labels = new Dictionary<string, string>();
        foreach (var node in scene.FindChildren("*", "", true, false))
        {
            var extras = ModelExtras.Of(node);
            if (extras.ContainsKey(ModelData.LabelKey))
            {
                labels[node.Name.ToString()] = ModelData.ParseLabel(extras).Value;
            }
        }

        return labels;
    }

    [TestCase]
    public void Case_parts_are_labelled_with_the_names_the_game_shows()
    {
        var caseScene = Load(CasePath);
        var labels = LabelsIn(caseScene);
        caseScene.Free();
        var expected = new Dictionary<string, string>
        {
            ["bay_525_upper"] = "5.25-inch drive bay",
            ["bay_525_lower"] = "5.25-inch drive bay",
            ["bay_35"] = "3.5-inch drive bay",
            ["leds"] = "LEDs",
            ["key_lock"] = "Key lock",
            ["power_switch"] = "Power switch",
            ["reset_button"] = "Reset button",
            ["turbo_button"] = "Turbo button",
            ["front_vents"] = "Front vents",
            ["psu_fan_grille"] = "Power supply fan",
            ["psu_vents"] = "Power supply vents",
            ["psu_sticker"] = "Rating sticker",
            ["keyboard_socket"] = "Keyboard socket",
            ["slot_covers"] = "Expansion slot covers",
            ["card_connectors"] = "Card bracket connectors",
            ["isa_slot"] = "ISA slot",
            ["badge_386"] = "386 AT badge",
        };
        AssertThat(labels.Count).IsEqual(expected.Count);
        foreach (var pair in expected)
        {
            AssertThat(labels[pair.Key]).IsEqual(pair.Value);
        }
    }

    [TestCase]
    public void Labelled_parts_are_meshes()
    {
        var caseScene = Load(CasePath);
        foreach (var name in LabelsIn(caseScene).Keys)
        {
            AssertThat(caseScene.FindChild(name, true, false) is MeshInstance3D).IsTrue();
        }

        caseScene.Free();
    }

    [TestCase]
    public void Case_view_limits_import_and_validate()
    {
        var caseScene = Load(CasePath);
        var result = ModelData.ParseView(ModelExtras.Of(RootNode(caseScene, "case_at_desktop")));
        caseScene.Free();
        AssertThat(result.IsValid).IsTrue();
        AssertThat(result.Value.ElevationMax).IsEqual(60.0);
    }

    [TestCase]
    public void Cover_and_screw_are_labelled_and_the_cover_has_a_travel()
    {
        var cover = Load("res://assets/models/cover.glb");
        var coverExtras = ModelExtras.Of(RootNode(cover, "cover"));
        cover.Free();
        AssertThat(ModelData.ParseLabel(coverExtras).Value).IsEqual("Cover");
        AssertThat(ModelData.ParseCoverTravel(coverExtras).Value).IsEqual(0.42);

        var screw = Load("res://assets/models/screw_m3.glb");
        var screwExtras = ModelExtras.Of(RootNode(screw, "screw_m3"));
        screw.Free();
        AssertThat(ModelData.ParseLabel(screwExtras).Value).IsEqual("Screw");
    }

    [TestCase]
    public void Screw_has_a_threaded_shank_behind_its_head()
    {
        // Playtest 14 Dec 2026: the screw had only a head. Its axis (Blender +Y) is Godot -Z: the head is 3 mm
        // thick, and the M3 shank runs about 8 mm behind it, as a core cylinder and a helical ridge.
        var screw = Load("res://assets/models/screw_m3.glb");
        var meshes = screw.FindChildren("*", "MeshInstance3D", true, false);
        var box = default(Aabb);
        var triangles = 0;
        foreach (MeshInstance3D mesh in meshes)
        {
            box = box.Size == Vector3.Zero ? mesh.GetAabb() : box.Merge(mesh.GetAabb());
            triangles += mesh.Mesh.GetFaces().Length / 3;
        }

        screw.Free();
        AssertThat(box.Size.Z).IsGreater(0.010f);
        AssertThat(box.Size.Z).IsLess(0.013f);
        AssertThat(triangles).IsGreater(200);
    }

    [TestCase]
    public void Case_base_is_closed_on_top_so_the_feet_and_bench_do_not_show_through_with_the_cover_off()
    {
        // Playtest 14 Dec 2026: the base's top face was left out, so from above (cover off) the base was hollow:
        // the bench and the insides of the feet showed through as black insets. A ray from above, straight
        // down over the base, must hit the base's top (37 mm up), not a foot's top (12 mm) or nothing.
        var scene = Load(CasePath);
        var body = (MeshInstance3D)RootNode(scene, "case_at_desktop");
        var triangles = body.Mesh.GenerateTriangleMesh();
        var lowest = float.MaxValue;
        foreach (var x in new[] { -0.15f, 0f, 0.15f })
        {
            foreach (var z in new[] { -0.1f, 0f, 0.1f })
            {
                var hit = triangles.IntersectRay(new Vector3(x, 1f, z), Vector3.Down);
                lowest = Mathf.Min(lowest, hit.TryGetValue("position", out var p) ? ((Vector3)p).Y : -1f);
            }
        }

        scene.Free();
        AssertThat(lowest).IsGreater(0.03f);
    }

    [TestCase]
    public void Bench_has_a_backdrop_and_a_place_for_the_cover_in_the_background()
    {
        var bench = Load("res://assets/models/bench.glb");
        var names = NamesIn(bench);
        var place = bench.FindChild(ModelNames.ToGodotName("place.cover_background"), true, false) as Node3D;
        var backdrop = bench.FindChild("backdrop", true, false);
        bench.Free();
        AssertThat(names.Contains("place_cover_background")).IsTrue();
        AssertThat(place).IsNotNull();
        AssertThat(backdrop is MeshInstance3D).IsTrue();
    }

    [TestCase]
    public void Case_cover_and_screw_files_reference_textures()
    {
        foreach (var path in new[]
        {
            CasePath,
            "res://assets/models/cover.glb",
            "res://assets/models/screw_m3.glb",
        })
        {
            AssertThat(ImageCount(path)).IsGreater(0);
        }
    }

    // A .glb is a 12-byte header, then a JSON chunk (4-byte length, 4-byte type, the JSON).
    private static int ImageCount(string path)
    {
        var bytes = Godot.FileAccess.GetFileAsBytes(path);
        var length = (int)BitConverter.ToUInt32(bytes, 12);
        using var json = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, length));
        return json.RootElement.TryGetProperty("images", out var images) ? images.GetArrayLength() : 0;
    }
}
