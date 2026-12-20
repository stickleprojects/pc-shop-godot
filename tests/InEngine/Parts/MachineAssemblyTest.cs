using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Checks;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Jobs;
using PcShop.Game.Parts;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// 0019 M1 and M2 (AC5, AC8, AC10, AC17, AC18 for the hard disk, the power supply and its fan): each is loaded from its own folder and put in its slot by
/// <see cref="MachineAssembly"/>, the fan in the power supply's own slot; each stands where it always stood, comes out the way its slot says, is still called what it
/// was, and a case model without the slot its data declares is refused.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MachineAssemblyTest
{
    private const string DiskId = "base/hard-disk/hd40";
    private const string CageId = "base/drive-cage/cage525";
    private const string CageNode = "drive_cage";
    private const string DiskSlotName = "slot.drive_35";
    private const string SlotName = "slot.bay_525_upper";
    private const string CasePath = "res://assets/parts/base/case/at-desktop/model.glb";
    private const string DiskNode = "hard_disk";
    private const string PowerSupplyId = "base/power-supply/abc1";
    private const string PowerSupplySlot = "slot.power_supply";
    private const string PowerSupplyNode = "power_supply";
    private const string FanId = "base/fan/f80";
    private const string FanSlot = "slot.fan";
    private const string FanNode = "power_supply_fan";
    private const string MotherboardId = "base/motherboard/mb386";
    private const string MotherboardSlot = "slot.motherboard";
    private const string MotherboardNode = "motherboard";
    private const string SocketNode = "isa_slot";
    private const string CardId = "base/graphics-card/vga16";
    private const string CpuId = "base/cpu/c386";
    private const string MemoryId = "base/memory/simm1m";
    private const string ControllerId = "base/drive-controller/dc16";
    private const string FloppyId = "base/floppy-drive/fd35";
    private const string CardSlot = "slot.isa.1";
    private const string EmptyBay525 = "slot.bay_525_lower";
    private const string CaseId = "base/case/at-desktop";
    private const string UndeclaredSlot = "slot.bay_99";

    // Where the motherboard's plate and its socket stood in the case when the case's model held them, written out from today's model: the box in the case's own frame,
    // in metres, as Godot reads the model (Blender's y is Godot's -z). The card's origin stood at the old slot point (x -0.018, y 0.095, z 0.045 in Blender).
    // The board's mesh is the plate with what stands on it now (0026): the same footprint and underside as the old plate, 25 mm tall (the battery's top is the highest point).
    private static readonly Aabb OldPlateBox = new(new Vector3(-0.22f, 0.037f, -0.20f), new Vector3(0.44f, 0.004f, 0.36f));
    private static readonly Aabb OldSocketBox = new(new Vector3(-0.023f, 0.041f, -0.19f), new Vector3(0.110f, 0.008f, 0.19f)); // the row of six sockets, the first where the one stood
    private static readonly Vector3 OldCardOrigin = new(-0.018f, 0.045f, -0.095f);

    // Where the disk (its cage included) stood in the case when the case's model held it, written out from today's model: the box in the case's own frame, in metres,
    // as Godot reads the model (Blender's y is Godot's -z). Not read from the new files.
    private static readonly Aabb OldDiskBox = new(new Vector3(0.055f, 0.041f, 0.021f), new Vector3(0.150f, 0.104f, 0.152f));

    // Where the power supply (the box, its inlet's shroud and its pins) and the fan stood in the case when the case's model held them, written out from today's
    // model: the box in the case's own frame, in metres, as Godot reads the model (Blender's y is Godot's -z). Not read from the new files.
    private static readonly Aabb OldPowerSupplyBox = new(new Vector3(0.0784f, 0.0635f, -0.2115f), new Vector3(0.1746f, 0.0862f, 0.1985f));
    private static readonly Aabb OldFanBox = new(new Vector3(0.251f, 0.072f, -0.16625f), new Vector3(0.007f, 0.068f, 0.068f));

    private static Node3D Fitted(ISceneRunner runner, string id = DiskId) =>
        BenchOf(runner).FittedParts.Single(node => node.SceneFilePath == MachineAssembly.ModelPath(id));

    private static Aabb InCase(ISceneRunner runner, string id, string node)
    {
        var mesh = Nodes.Find<MeshInstance3D>(Fitted(runner, id), node);
        return BenchOf(runner).CaseBody.GlobalTransform.AffineInverse() * (mesh.GlobalTransform * mesh.GetAabb());
    }

    private static void AssertBox(Aabb box, Aabb expected)
    {
        var tolerance = new Vector3(Tolerances.Placed, Tolerances.Placed, Tolerances.Placed);
        AssertThat(box.Position).IsEqualApprox(expected.Position, tolerance);
        AssertThat(box.Size).IsEqualApprox(expected.Size, tolerance);
    }

    // AC17: the case's model is checked against its data both ways, like every other part's. Its slot covers are a mesh whose name starts like a slot point's
    // (slot_covers), which must not count as one; a real point the data does not list must.
    [TestCase]
    public void The_cases_model_is_checked_against_its_slots_both_ways()
    {
        var part = ShopLoader.Catalogue().Find(CaseId).Value;
        var model = GD.Load<PackedScene>(CasePath).Instantiate<Node3D>();
        try
        {
            AssertThat(Nodes.FindAll<MeshInstance3D>(model, "slot_covers", atLeast: 1).Count).IsEqual(1);
            AssertThat(MachineAssembly.SlotProblem(part, model)).IsNull();
            model.AddChild(new Node3D { Name = ModelNames.ToGodotName(UndeclaredSlot) });
            AssertThat(MachineAssembly.SlotProblem(part, model)).IsEqual($"{CaseId}: the model has the slot point '{ModelNames.ToGodotName(UndeclaredSlot)}' but the data does not declare it");
        }
        finally
        {
            model.Free();
        }
    }

    [TestCase]
    public async Task The_hard_disk_is_loaded_from_its_own_model_and_stands_at_its_slot_in_the_case()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var node = Fitted(runner);
        var cage = Fitted(runner, CageId);
        var slot = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(SlotName));
        AssertThat(node.SceneFilePath).IsEqual(MachineAssembly.ModelPath(DiskId));
        AssertThat(cage.GetParent()).IsEqual(slot);
        AssertThat(node.GetParent()).IsEqual(Nodes.Find<Node3D>(cage, ModelNames.ToGodotName(DiskSlotName)));
        AssertThat(bench.CaseBody.IsAncestorOf(node)).IsTrue();
    }

    // AC5, AC10: all three parts are placed by the one method, each from its own model; the fan stands in the power supply's own slot, which is a point in the
    // power supply's model, and not in the case.
    [TestCase]
    public async Task The_power_supply_is_in_the_cases_slot_and_the_fan_in_the_power_supplys_slot_each_from_its_own_model()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var supply = Fitted(runner, PowerSupplyId);
        var fan = Fitted(runner, FanId);
        AssertThat(supply.SceneFilePath).IsEqual(MachineAssembly.ModelPath(PowerSupplyId));
        AssertThat(fan.SceneFilePath).IsEqual(MachineAssembly.ModelPath(FanId));
        AssertThat(supply.GetParent()).IsEqual(Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(PowerSupplySlot)));
        AssertThat(fan.GetParent()).IsEqual(Nodes.Find<Node3D>(supply, ModelNames.ToGodotName(FanSlot)));
        AssertThat(bench.CaseBody.IsAncestorOf(fan)).IsTrue();
        AssertThat(bench.FittedParts.Select(node => node.SceneFilePath).ToList())
            .IsEqual(new[] { MotherboardId, CpuId, MemoryId, MemoryId, MemoryId, MemoryId, CardId, ControllerId, PowerSupplyId, FanId, CageId, DiskId, FloppyId }.Select(MachineAssembly.ModelPath).ToList());
    }

    [TestCase]
    public void The_case_model_no_longer_holds_the_power_supply_or_its_fan()
    {
        var scene = GD.Load<PackedScene>(CasePath).Instantiate();
        var names = Nodes.FindAll<Node>(scene, "*", atLeast: 0).Select(n => n.Name.ToString()).ToList();
        scene.Free();
        AssertThat(names.Contains(PowerSupplyNode)).OverrideFailureMessage("the case's model still holds the power supply").IsFalse();
        AssertThat(names.Contains(FanNode)).OverrideFailureMessage("the case's model still holds the fan").IsFalse();
        AssertThat(names.Contains("psu_fan")).OverrideFailureMessage("the old unused point psu_fan is still in the model").IsFalse();
    }

    [TestCase]
    public async Task The_power_supply_and_the_fan_stand_where_they_stood_in_the_case_to_a_millimetre()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertBox(InCase(runner, PowerSupplyId, PowerSupplyNode), OldPowerSupplyBox);
        AssertBox(InCase(runner, FanId, FanNode), OldFanBox);
    }

    [TestCase]
    public async Task The_power_supply_and_the_fan_are_still_called_what_they_were_and_the_part_files_say_the_same()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var parts = BenchOf(runner).Shop.Data.Parts.Build.Parts.Where(f => f.Part.Id == PowerSupplyId).ToList();
        var supplyLabel = ModelData.ParseLabel(ModelExtras.Of(Nodes.Find<MeshInstance3D>(Fitted(runner, PowerSupplyId), PowerSupplyNode)));
        var fanLabel = ModelData.ParseLabel(ModelExtras.Of(Nodes.Find<MeshInstance3D>(Fitted(runner, FanId), FanNode)));
        AssertThat(supplyLabel.Value).IsEqual("Power supply");
        AssertThat(fanLabel.Value).IsEqual("Power supply fan");
        AssertThat(parts[0].Part.Name).IsEqual(supplyLabel.Value);
        AssertThat(parts[0].Parts.Single().Part.Name).IsEqual(fanLabel.Value);
    }

    [TestCase]
    public void The_case_model_no_longer_holds_the_disk()
    {
        var scene = GD.Load<PackedScene>(CasePath).Instantiate();
        var names = Nodes.FindAll<Node>(scene, "*", atLeast: 0).Select(n => n.Name.ToString()).ToList();
        scene.Free();
        AssertThat(names.Contains(DiskNode)).OverrideFailureMessage("the case's model still holds the hard disk").IsFalse();
        AssertThat(names.Contains("bay_upper")).OverrideFailureMessage("the old unused point bay_upper is still in the model").IsFalse();
    }

    [TestCase]
    public async Task The_disk_and_its_cage_together_stand_where_they_stood_in_the_case_to_a_millimetre()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertBox(InCase(runner, DiskId, DiskNode).Merge(InCase(runner, CageId, CageNode)), OldDiskBox);
    }

    [TestCase]
    public async Task The_cage_is_called_drive_cage_on_hover_and_the_part_file_says_the_same()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var mesh = Nodes.Find<MeshInstance3D>(Fitted(runner, CageId), CageNode);
        var label = ModelData.ParseLabel(ModelExtras.Of(mesh));
        AssertThat(label.IsValid).IsTrue();
        AssertThat(label.Value).IsEqual("Drive cage");
        AssertThat(BenchOf(runner).Shop.Data.Parts.Build.Parts.Single(f => f.Part.Id == CageId).Part.Name).IsEqual(label.Value);
    }

    [TestCase]
    public async Task The_disk_is_still_called_hard_disk_on_hover_and_the_part_file_says_the_same()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var mesh = Nodes.Find<MeshInstance3D>(Fitted(runner), DiskNode);
        var label = ModelData.ParseLabel(ModelExtras.Of(mesh));
        AssertThat(label.IsValid).IsTrue();
        AssertThat(label.Value).IsEqual("Hard disk");
        AssertThat(BenchOf(runner).Shop.Data.Parts.Build.Parts.Single(f => f.Part.Id == CageId).Parts.Single().Part.Name).IsEqual(label.Value);
    }

    [TestCase]
    public void A_slot_in_the_cases_data_that_the_case_model_has_no_point_for_is_refused_with_its_name()
    {
        // the case's own file lists a bay the model does not have
        var shipped = ShopLoader.Catalogue();
        var caseText = Godot.FileAccess.GetFileAsString("res://assets/parts/base/case/at-desktop/part.json")
            .Replace("slot.bay_525_lower", "slot.bay_9", StringComparison.Ordinal);
        var catalogue = new PartCatalogue(id => id == "base/case/at-desktop" ? caseText : Godot.FileAccess.GetFileAsString($"res://assets/parts/{id}/part.json"));
        var data = ShopData.Parse(Godot.FileAccess.GetFileAsString(ShopDataPath.TestJobFile), catalogue).Value;
        AssertThat(shipped).IsNotNull();
        var turntable = new Node3D();
        var message = string.Empty;
        try
        {
            MachineAssembly.Place(turntable, data);
        }
        catch (InvalidOperationException e)
        {
            message = e.Message;
        }

        turntable.Free();
        AssertThat(message).OverrideFailureMessage("the case without the slot point was accepted").Contains("slot.bay_9");
        AssertThat(message).Contains("at-desktop");
    }

    // AC5, AC8, AC10: the motherboard is in the case's slot from its own model, the card in the motherboard's own slot, each where it always stood.
    [TestCase]
    public async Task The_motherboard_is_in_the_cases_slot_and_the_card_in_the_motherboards_slot_each_from_its_own_model_where_they_stood()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var board = Fitted(runner, MotherboardId);
        AssertThat(board.GetParent()).IsEqual(Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(MotherboardSlot)));
        var card = bench.SlotCard;
        AssertThat(card.GetParent()).IsEqual(Nodes.Find<Node3D>(board, ModelNames.ToGodotName(CardSlot)));
        AssertThat(card.SceneFilePath).IsEqual(MachineAssembly.ModelPath(CardId));
        AssertBox(InCase(runner, MotherboardId, MotherboardNode), OldPlateBox);
        AssertBox(InCase(runner, MotherboardId, SocketNode), OldSocketBox);
        var origin = bench.CaseBody.GlobalTransform.AffineInverse() * card.GlobalPosition;
        AssertThat(origin).IsEqualApprox(OldCardOrigin, new Vector3(Tolerances.Placed, Tolerances.Placed, Tolerances.Placed));
    }

    [TestCase]
    public void The_case_model_no_longer_holds_the_motherboard_its_socket_or_the_old_points()
    {
        var scene = GD.Load<PackedScene>(CasePath).Instantiate();
        var names = Nodes.FindAll<Node>(scene, "*", atLeast: 0).Select(n => n.Name.ToString()).ToList();
        scene.Free();
        AssertThat(names.Contains(SocketNode)).OverrideFailureMessage("the case's model still holds the ISA socket").IsFalse();
        AssertThat(names.Contains(ModelNames.ToGodotName(CardSlot))).OverrideFailureMessage("the card's slot is still in the case's model").IsFalse();
        foreach (var old in new[] { "bay_lower", "floppy" })
        {
            AssertThat(names.Contains(old)).OverrideFailureMessage($"the old unused point {old} is still in the model").IsFalse();
        }
    }

    // 0027 M3 (AC6): the machine check compares boxes it works out from the models' data (PlacedPart), and the engine puts the parts where it puts them: they must agree, or the
    // check would judge a machine that is not the one on the bench. Each part's box is its own meshes' (not those of the parts fitted in it), in the case model's frame.
    [TestCase]
    public void The_machine_checks_boxes_are_the_boxes_of_the_placed_nodes()
    {
        var data = ShopLoader.Load();
        var turntable = new Node3D();
        try
        {
            var assembly = MachineAssembly.Place(turntable, data);
            var rules = MachineRules.Parse(Godot.FileAccess.GetFileAsString("res://data/machine_rules.json")).Value;
            var ranges = PowerRangesConfig.Parse(Godot.FileAccess.GetFileAsString("res://data/typical_power.json")).Value;
            var conditions = MachineConditions.Standard(rules, id => GlbBounds.Read(Godot.FileAccess.GetFileAsBytes(MachineAssembly.ModelPath(id)), id).Value, ranges);
            var everything = PlacedPart.Of(data.Parts.Build, conditions).Skip(1).ToList();
            var placed = everything.Where(part => !part.Part.Part.IsPiece).ToList();
            AssertThat(placed.Count).IsEqual(assembly.Parts.Count);
            for (var index = 0; index < placed.Count; index++)
            {
                AssertBox(OwnBox(assembly.Parts[index], assembly.Parts, assembly.CaseModel, placed[index].Part.Part.PieceNodes.ToList()), placed[index].Box);
            }

            // a piece is the node's own meshes, in the frame of the case model
            foreach (var piece in everything.Where(part => part.Part.Part.IsPiece))
            {
                var parent = assembly.Parts[placed.IndexOf(piece.Holder!)];
                var node = Nodes.FindAll<Node3D>(parent, piece.Part.Slot).Single();
                var meshes = Nodes.FindAll<MeshInstance3D>(node, "*", atLeast: 0).Concat(node is MeshInstance3D own ? [own] : []).ToList();
                AssertBox(meshes.Select(mesh => RelativeTo(mesh, assembly.CaseModel) * mesh.GetAabb()).Aggregate((so, far) => so.Merge(far)), piece.Box);
            }
        }
        finally
        {
            turntable.Free();
        }
    }

    // The box of the meshes of one part's node, not those under a part fitted in it nor those of its pieces (nodes called <pieces>), in the frame of <root>: from the nodes' own transforms, so no tree is needed.
    private static Aabb OwnBox(Node3D part, IReadOnlyList<Node3D> parts, Node3D root, IReadOnlyList<string> pieces)
    {
        Aabb? box = null;
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(part, "*").Where(mesh => OwnedBy(mesh, part, parts) && !InPiece(mesh, part, pieces)))
        {
            var placed = RelativeTo(mesh, root) * mesh.GetAabb();
            box = box is { } so ? so.Merge(placed) : placed;
        }

        return box ?? throw new InvalidOperationException($"{part.Name} has no mesh");
    }

    private static bool InPiece(Node mesh, Node part, IReadOnlyList<string> pieces)
    {
        for (var at = mesh; at is not null && at != part; at = at.GetParent())
        {
            if (pieces.Contains(at.Name.ToString()))
            {
                return true;
            }
        }

        return false;
    }

    private static bool OwnedBy(Node mesh, Node part, IReadOnlyList<Node3D> parts)
    {
        for (var at = mesh.GetParent(); at is not null && at != part; at = at.GetParent())
        {
            if (parts.Contains(at))
            {
                return false;
            }
        }

        return true;
    }

    private static Transform3D RelativeTo(Node3D node, Node3D root)
    {
        var transform = Transform3D.Identity;
        for (Node? at = node; at is Node3D place && place != root; at = at.GetParent())
        {
            transform = place.Transform * transform;
        }

        return transform;
    }

    // R9: the hover names: the bare board is called Motherboard, and the part's own file says the same.
    [TestCase]
    public async Task The_motherboard_and_the_card_are_called_what_their_part_files_say()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var board = ModelData.ParseLabel(ModelExtras.Of(Nodes.Find<MeshInstance3D>(Fitted(runner, MotherboardId), MotherboardNode)));
        AssertThat(board.Value).IsEqual("Motherboard");
        var parts = BenchOf(runner).Shop.Data.Parts;
        AssertThat(parts.Build.Parts[0].Part.Name).IsEqual(board.Value);
        AssertThat(parts.CardPart.Name).IsEqual("VGA card");
    }

    // AC5: the case is not in the main scene: the assembly places it, and its cover, from the case part's own folder, like every other part.
    [TestCase]
    public async Task The_case_and_its_cover_are_placed_from_the_case_parts_own_folder_and_not_by_the_main_scene()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var scene = Godot.FileAccess.GetFileAsString(MainScene);
        AssertThat(scene.Contains("case_at_desktop", StringComparison.Ordinal) || scene.Contains("at-desktop", StringComparison.Ordinal)).OverrideFailureMessage("the main scene names the case").IsFalse();
        AssertThat(bench.Assembly.CaseModel.SceneFilePath).IsEqual(CasePath);
        AssertThat(bench.Assembly.Cover.SceneFilePath).IsEqual(MachineAssembly.CoverPath("base/case/at-desktop"));
        AssertThat(bench.Assembly.CaseModel.GetParent()).IsEqual(bench.Turntable);
        AssertThat(bench.Assembly.CaseBody.IsAncestorOf(bench.Assembly.Cover)).IsTrue();
        AssertThat(bench.Assembly.CaseBody.IsAncestorOf(bench.Assembly.Card)).IsTrue();
    }

    // 0019 review: a part goes in a slot of its owner's own model, found before any part hangs under it. The power supply psu-twin has two fan slots; the fan in the first has a slot named
    // like the second, and the second's fan must still stand in the power supply's own point and not in the first fan's.
    [TestCase]
    public void A_slot_is_found_among_its_own_parts_points_and_not_among_the_parts_already_in_it()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        var data = ShopData.Parse(Godot.FileAccess.GetFileAsString(PartsPaths.TwinJobFile), ShopLoader.Catalogue()).Value;
        var turntable = new Node3D();
        try
        {
            var assembly = MachineAssembly.Place(turntable, data);
            var supply = assembly.Parts.Single(node => node.SceneFilePath == MachineAssembly.ModelPath("test/power-supply/psu-twin"));
            var rear = MachineAssembly.BodyOf(supply).GetChildren().OfType<Node3D>().Single(node => node.Name == ModelNames.ToGodotName("slot.fan_rear"));
            var inRear = rear.GetChildren().OfType<Node3D>().Select(node => node.SceneFilePath).ToList();
            AssertThat(inRear).OverrideFailureMessage("the supply's own second fan slot holds the wrong parts").IsEqual(new List<string> { MachineAssembly.ModelPath("test/fan/fan-gold") });
        }
        finally
        {
            turntable.Free();
        }
    }

    [TestCase]
    public void Null_is_a_programming_error()
    {
        AssertThrown(() => MachineAssembly.Place(null!, ShopLoader.Load())).IsInstanceOf<ArgumentNullException>();
        var turntable = new Node3D();
        AssertThrown(() => MachineAssembly.Place(turntable, null!)).IsInstanceOf<ArgumentNullException>();
        turntable.Free();
    }
}
