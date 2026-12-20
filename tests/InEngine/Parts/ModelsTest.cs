using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;

namespace PcShop.Tests.Parts;

/// <summary>The models built by the build.py of each part and prop import into Godot with their named points.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ModelsTest
{
    private const string CasePath = "res://assets/parts/base/case/at-desktop/model.glb";

    // What the models were authored with (in each model's build.py), which the imported files must still carry.
    // These are the test's expectations of the model files, not copies of a game value (the game reads them from the
    // models): docs/model-data.md lists the first two as "Today" values.
    // The case's highest eye elevation, in degrees.
    private const double CaseElevationMax = 60.0;

    // How far the cover slides off its rails, in metres.
    private const double CoverTravelMetres = 0.42;

    // The screw's length along its axis (head and shank), in metres: it is not a head alone.
    private const float ScrewLengthMin = 0.010f;
    private const float ScrewLengthMax = 0.013f;

    // A threaded shank is many facets: a plain cylinder would be far fewer.
    private const int ScrewMinTriangles = 200;

    // The base's top face, measured up from the bench, in metres: a ray that hits a foot's top instead hits lower than this.
    private const float BaseTopMin = 0.03f;

    // Where the test shoots rays down at the base from, as offsets from the case's middle along x and z, in metres.
    private static readonly float[] RayXs = { -0.15f, 0f, 0.15f };
    private static readonly float[] RayZs = { -0.1f, 0f, 0.1f };

    private static List<string> NamesIn(Node scene)
    {
        var names = new List<string>();
        foreach (var node in Nodes.FindAll<Node>(scene, "*", atLeast: 0))
        {
            names.Add(node.Name.ToString());
        }
        return names;
    }

    [TestCase]
    public void Case_has_a_point_for_each_screw()
    {
        var caseScene = GD.Load<PackedScene>(CasePath).Instantiate();
        var screws = NamesIn(caseScene).FindAll(n => n.StartsWith("screw", System.StringComparison.Ordinal));
        caseScene.Free();
        AssertThat(screws.Count).IsEqual(BenchPoints.ScrewsOnCase);
    }

    [TestCase]
    public void Every_model_imports()
    {
        foreach (var path in new[]
        {
            CasePath,
            "res://assets/parts/base/case/at-desktop/cover.glb",
            "res://assets/props/screw/model.glb",
            "res://assets/props/bench/model.glb",
            "res://assets/props/power-cable/model.glb",
            "res://assets/props/power-cable/plugged.glb",
            MachineAssembly.ModelPath("base/hard-disk/hd40"),
            MachineAssembly.ModelPath("base/drive-cage/cage525"),
            MachineAssembly.ModelPath("base/power-supply/abc1"),
            MachineAssembly.ModelPath("base/fan/f80"),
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
        for (var n = 1; n <= BenchPoints.ScrewsOnCase; n++)
        {
            AssertThat(names.Contains(ModelNames.ToGodotName($"screw.M3.0{n}"))).IsTrue();
        }
    }

    private static Node Load(string path) => GD.Load<PackedScene>(path).Instantiate();

    // The model's own (Blender root) node: Godot puts it under the scene's root node.
    private static Node RootNode(Node scene, string name) => Nodes.Find<Node>(scene, name);

    private static Dictionary<string, string> LabelsIn(Node scene)
    {
        var labels = new Dictionary<string, string>();
        foreach (var node in Nodes.FindAll<Node>(scene, "*", atLeast: 0))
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
            ["bay_525_upper"] = "Blank 5.25-inch cover",
            ["bay_525_lower"] = "Blank 5.25-inch cover",
            ["power_led"] = "Power LED",
            ["hard_disk_led"] = "Hard disk LED",
            ["key_lock"] = "Key lock",
            ["power_switch"] = "Power switch",
            ["reset_button"] = "Reset button",
            ["turbo_button"] = "Turbo button",
            ["front_vents"] = "Front vents",
            ["psu_vents"] = "Power supply vents",
            ["psu_sticker"] = "Rating sticker",
            ["keyboard_socket"] = "Keyboard socket",
            ["slot_covers"] = "Expansion slot covers",
            ["card_connectors"] = "Card bracket connectors",
            ["badge_386"] = "386 AT badge",
        };
        AssertThat(labels.Count).IsEqual(expected.Count);
        foreach (var pair in expected)
        {
            AssertThat(labels[pair.Key]).IsEqual(pair.Value);
        }
    }

    // 0026: the drive cage is its own model, named "Drive cage" on hover, and the hard disk its own, named "Hard disk"; each is one mesh.
    [TestCase]
    public void The_drive_cage_model_is_labelled_and_is_a_mesh()
    {
        var cage = Load(MachineAssembly.ModelPath("base/drive-cage/cage525"));
        var labels = LabelsIn(cage);
        var mesh = Nodes.Find<MeshInstance3D>(cage, "drive_cage");
        cage.Free();
        AssertThat(labels.Count).IsEqual(1);
        AssertThat(labels["drive_cage"]).IsEqual("Drive cage");
        AssertThat(mesh).IsNotNull();
    }

    // 0026 M2: the CPU and the memory module are their own models, each one labelled mesh; the board is drawn with chips and connectors (many surfaces), and
    // keeps its one labelled socket node (the ISA socket's own node, `isa_slot`, which another change reads).
    [TestCase]
    public void The_cpu_and_the_memory_module_models_are_labelled_meshes()
    {
        var cpu = Load(MachineAssembly.ModelPath("base/cpu/c386"));
        var cpuLabels = LabelsIn(cpu);
        var cpuMesh = Nodes.Find<MeshInstance3D>(cpu, "cpu");
        cpu.Free();
        AssertThat(cpuLabels.Count).IsEqual(1);
        AssertThat(cpuLabels["cpu"]).IsEqual("CPU");
        AssertThat(cpuMesh).IsNotNull();
        var memory = Load(MachineAssembly.ModelPath("base/memory/simm1m"));
        var memoryLabels = LabelsIn(memory);
        var memoryMesh = Nodes.Find<MeshInstance3D>(memory, "memory");
        memory.Free();
        AssertThat(memoryLabels.Count).IsEqual(1);
        AssertThat(memoryLabels["memory"]).IsEqual("Memory module");
        AssertThat(memoryMesh).IsNotNull();
    }

    // 0026 M3: the floppy drive and the drive controller card are their own models, each one labelled mesh (the card's bracket is an unlabelled child, as the graphics card's is).
    [TestCase]
    public void The_floppy_drive_and_the_controller_card_models_are_labelled_meshes()
    {
        var floppy = Load(MachineAssembly.ModelPath("base/floppy-drive/fd35"));
        var floppyLabels = LabelsIn(floppy);
        var floppyMesh = Nodes.Find<MeshInstance3D>(floppy, "floppy_drive");
        floppy.Free();
        AssertThat(floppyLabels.Count).IsEqual(1);
        AssertThat(floppyLabels["floppy_drive"]).IsEqual("Floppy drive");
        AssertThat(floppyMesh).IsNotNull();
        var controller = Load(MachineAssembly.ModelPath("base/drive-controller/dc16"));
        var controllerLabels = LabelsIn(controller);
        var controllerMesh = Nodes.Find<MeshInstance3D>(controller, "drive_controller_card");
        controller.Free();
        AssertThat(controllerLabels.Count).IsEqual(1);
        AssertThat(controllerLabels["drive_controller_card"]).IsEqual("Drive controller card");
        AssertThat(controllerMesh).IsNotNull();
    }

    // Chosen, not derived: the board's plate was one colour; with its sockets, chips, battery, connectors and capacitors (each a piece of its own, a node with its own meshes)
    // it has at least this many surfaces over all its meshes (the plate, sockets, chips, pins, labels, metal, capacitors, the battery and the contacts: nine).
    private const int BoardSurfacesAtLeast = 9;
    private const int BoardLabels = 14; // the board itself, the ISA and memory sockets, the CPU socket, and the ten chips, capacitors and connectors drawn as pieces

    [TestCase]
    public void The_board_model_has_chips_and_connectors_each_a_labelled_node_and_still_its_isa_socket_node()
    {
        var board = Load(MachineAssembly.ModelPath("base/motherboard/mb386"));
        var labels = LabelsIn(board);
        var surfaces = Nodes.FindAll<MeshInstance3D>(board, "*").Sum(mesh => mesh.Mesh.GetSurfaceCount());
        board.Free();
        AssertThat(surfaces).IsGreaterEqual(BoardSurfacesAtLeast);
        AssertThat(labels.Count).IsEqual(BoardLabels);
        AssertThat(labels["motherboard"]).IsEqual("Motherboard");
        AssertThat(labels["isa_slot"]).IsEqual("ISA slot");
    }

    // 0019: the hard disk is its own model in its part's folder, named "Hard disk" on hover.
    [TestCase]
    public void The_hard_disk_model_is_labelled_and_is_a_mesh()
    {
        var disk = Load(MachineAssembly.ModelPath("base/hard-disk/hd40"));
        var labels = LabelsIn(disk);
        var mesh = Nodes.Find<MeshInstance3D>(disk, "hard_disk");
        disk.Free();
        AssertThat(labels.Count).IsEqual(1);
        AssertThat(labels["hard_disk"]).IsEqual("Hard disk");
        AssertThat(mesh).IsNotNull();
    }

    // Chosen, not derived: the power supply was a plain box (one surface); with its label, printed lines, vents, fan opening, screws, switch, inlet pins and wires
    // it has at least this many surfaces, one per material (steel, dark steel, gold pins, label, printed lines, dark vents: six).
    private const int SupplySurfacesAtLeast = 6;

    // 0019 M2: the power supply and its fan are their own models in their parts' folders, named on hover as before; the fan is fitted in the power supply's slot.
    [TestCase]
    public void The_power_supply_and_the_fan_models_are_labelled_and_are_meshes()
    {
        var supply = Load(MachineAssembly.ModelPath("base/power-supply/abc1"));
        var supplyLabels = LabelsIn(supply);
        var supplyMesh = Nodes.Find<MeshInstance3D>(supply, "power_supply");
        var supplySurfaces = Nodes.FindAll<MeshInstance3D>(supply, "*").Sum(mesh => mesh.Mesh.GetSurfaceCount());
        supply.Free();
        AssertThat(supplySurfaces).IsGreaterEqual(SupplySurfacesAtLeast);
        AssertThat(supplyLabels.Count).IsEqual(1);
        AssertThat(supplyLabels["power_supply"]).IsEqual("Power supply");
        AssertThat(supplyMesh).IsNotNull();

        var fan = Load(MachineAssembly.ModelPath("base/fan/f80"));
        var fanLabels = LabelsIn(fan);
        var fanMesh = Nodes.Find<MeshInstance3D>(fan, "power_supply_fan");
        fan.Free();
        AssertThat(fanLabels.Count).IsEqual(1);
        AssertThat(fanLabels["power_supply_fan"]).IsEqual("Power supply fan");
        AssertThat(fanMesh).IsNotNull();
    }

    [TestCase]
    public void Labelled_parts_are_meshes()
    {
        var caseScene = Load(CasePath);
        foreach (var name in LabelsIn(caseScene).Keys)
        {
            AssertThat(Nodes.Find<MeshInstance3D>(caseScene, name)).IsNotNull();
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
        AssertThat(result.Value.ElevationMax).IsEqual(CaseElevationMax);
    }

    [TestCase]
    public void Cover_and_screw_are_labelled_and_the_cover_has_a_travel()
    {
        var cover = Load("res://assets/parts/base/case/at-desktop/cover.glb");
        var coverExtras = ModelExtras.Of(RootNode(cover, "cover"));
        cover.Free();
        AssertThat(ModelData.ParseLabel(coverExtras).Value).IsEqual("Cover");
        AssertThat(ModelData.ParseCoverTravel(coverExtras).Value).IsEqual(CoverTravelMetres);

        var screw = Load("res://assets/props/screw/model.glb");
        var screwExtras = ModelExtras.Of(RootNode(screw, "screw_m3"));
        screw.Free();
        AssertThat(ModelData.ParseLabel(screwExtras).Value).IsEqual("Screw");
    }

    [TestCase]
    public void Screw_has_a_threaded_shank_behind_its_head()
    {
        // Playtest 14 Dec 2026: the screw had only a head. Its axis (Blender +Y) is Godot -Z: the shank runs behind
        // the head, as a core cylinder and a helical ridge.
        var screw = Load("res://assets/props/screw/model.glb");
        var meshes = Nodes.FindAll<MeshInstance3D>(screw, "*");
        var box = default(Aabb);
        var triangles = 0;
        foreach (var mesh in meshes)
        {
            box = box.Size == Vector3.Zero ? mesh.GetAabb() : box.Merge(mesh.GetAabb());
            triangles += mesh.Mesh.GetFaces().Length / BenchHelpers.VerticesPerTriangle;
        }

        screw.Free();
        AssertThat(box.Size.Z).IsGreater(ScrewLengthMin);
        AssertThat(box.Size.Z).IsLess(ScrewLengthMax);
        AssertThat(triangles).IsGreater(ScrewMinTriangles);
    }

    [TestCase]
    public void Case_base_is_closed_on_top_so_the_feet_and_bench_do_not_show_through_with_the_cover_off()
    {
        // Playtest 14 Dec 2026: the base's top face was left out, so from above (cover off) the base was hollow:
        // the bench and the insides of the feet showed through as black insets. A ray from above, straight
        // down over the base, must hit the base's top, not a foot's top or nothing.
        var scene = Load(CasePath);
        var body = (MeshInstance3D)RootNode(scene, "case_at_desktop");
        var triangles = body.Mesh.GenerateTriangleMesh();
        var lowest = float.MaxValue;
        foreach (var x in RayXs)
        {
            foreach (var z in RayZs)
            {
                var hit = triangles.IntersectRay(new Vector3(x, 1f, z), Vector3.Down);
                lowest = Mathf.Min(lowest, hit.TryGetValue("position", out var p) ? ((Vector3)p).Y : -1f);
            }
        }

        scene.Free();
        AssertThat(lowest).IsGreater(BaseTopMin);
    }

    [TestCase]
    public void Bench_has_a_backdrop_and_a_place_for_the_cover_in_the_background()
    {
        var bench = Load("res://assets/props/bench/model.glb");
        var names = NamesIn(bench);
        var place = Nodes.Find<Node3D>(bench, ModelNames.ToGodotName("place.cover_background"));
        var backdrop = Nodes.Find<Node>(bench, "backdrop");
        bench.Free();
        AssertThat(names.Contains("place_cover_background")).IsTrue();
        AssertThat(place).IsNotNull();
        AssertThat(backdrop is MeshInstance3D).IsTrue();
    }

    // The mains cable (0017, 0032) is its own models, not part of the case: coiled, and plugged in.
    [TestCase]
    public void The_loose_mains_cable_is_labelled()
    {
        foreach (var (path, node) in new[] { ("res://assets/props/power-cable/model.glb", "power_cable"), ("res://assets/props/power-cable/plugged.glb", "power_cable_plugged") })
        {
            var cable = Load(path);
            var extras = ModelExtras.Of(RootNode(cable, node));
            cable.Free();
            AssertThat(ModelData.ParseLabel(extras).Value).IsEqual("Power cable");
        }
    }

    [TestCase]
    public void Case_cover_and_screw_files_reference_textures()
    {
        foreach (var path in new[]
        {
            CasePath,
            "res://assets/parts/base/case/at-desktop/cover.glb",
            "res://assets/props/screw/model.glb",
        })
        {
            AssertThat(ImageCount(path)).IsGreater(0);
        }
    }

    private static int ImageCount(string path)
    {
        using var json = ModelFiles.ReadJson(path);
        return json.RootElement.TryGetProperty("images", out var images) ? images.GetArrayLength() : 0;
    }
}
