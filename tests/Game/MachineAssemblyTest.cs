using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>
/// 0019 M1 (AC5, AC8, AC10, AC17, AC18 for the hard disk): the disk is loaded from its own folder and put in the case's slot by <see cref="MachineAssembly"/>,
/// stands where it always stood, comes out of the front, is still called "Hard disk", and a case model without the slot its data declares is refused.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MachineAssemblyTest
{
    private const string DiskId = "base/hard-disk/hd40";
    private const string SlotName = "slot.bay_525_upper";
    private const string CasePath = "res://assets/models/case_at_desktop.glb";
    private const string DiskNode = "hard_disk";

    // Where the disk (its cage included) stood in the case when the case's model held it, written out from today's model: the box in the case's own frame, in metres,
    // as Godot reads the model (Blender's y is Godot's -z). Not read from the new files.
    private static readonly Aabb OldDiskBox = new(new Vector3(0.055f, 0.041f, 0.021f), new Vector3(0.150f, 0.104f, 0.152f));

    private static Node3D Fitted(ISceneRunner runner) => BenchOf(runner).FittedParts.Single();

    [TestCase]
    public async Task The_hard_disk_is_loaded_from_its_own_model_and_stands_at_its_slot_in_the_case()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var node = Fitted(runner);
        var slot = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(SlotName));
        AssertThat(node.SceneFilePath).IsEqual(MachineAssembly.ModelPath(DiskId));
        AssertThat(node.GetParent()).IsEqual(slot);
        AssertThat(bench.CaseBody.IsAncestorOf(node)).IsTrue();
        AssertThat(bench.Shop.Data.Parts.FittedParts.Single().Part.Id).IsEqual(DiskId);
    }

    [TestCase]
    public void The_case_model_no_longer_holds_the_disk_and_has_the_slot_point()
    {
        var scene = GD.Load<PackedScene>(CasePath).Instantiate();
        var names = Nodes.FindAll<Node>(scene, "*", atLeast: 0).Select(n => n.Name.ToString()).ToList();
        scene.Free();
        AssertThat(names.Contains(DiskNode)).OverrideFailureMessage("the case's model still holds the hard disk").IsFalse();
        AssertThat(names.Contains(ModelNames.ToGodotName(SlotName))).IsTrue();
        AssertThat(names.Contains("bay_upper")).OverrideFailureMessage("the old unused point bay_upper is still in the model").IsFalse();
    }

    [TestCase]
    public async Task The_disk_with_its_cage_stands_where_it_stood_in_the_case_to_a_millimetre()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var body = BenchOf(runner).CaseBody;
        var mesh = Nodes.Find<MeshInstance3D>(Fitted(runner), DiskNode);
        var box = body.GlobalTransform.AffineInverse() * (mesh.GlobalTransform * mesh.GetAabb());
        AssertThat(box.Position).IsEqualApprox(OldDiskBox.Position, new Vector3(Tolerances.Placed, Tolerances.Placed, Tolerances.Placed));
        AssertThat(box.Size).IsEqualApprox(OldDiskBox.Size, new Vector3(Tolerances.Placed, Tolerances.Placed, Tolerances.Placed));
    }

    // The slot's up axis (+Y in Godot) points the way the part comes out: for a drive bay, out of the front of the case (the way the case faces, +Z in Godot).
    [TestCase]
    public async Task The_slots_up_axis_points_out_of_the_front_of_the_case()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var body = BenchOf(runner).CaseBody;
        var slot = Nodes.Find<Node3D>(body, ModelNames.ToGodotName(SlotName));
        var up = slot.GlobalBasis.Y;
        var front = body.GlobalBasis.Z;
        AssertThat(up.Dot(front)).OverrideFailureMessage($"the slot's up axis {up} does not point out of the front {front}").IsEqualApprox(1.0f, Tolerances.Placed);
    }

    [TestCase]
    public async Task The_disk_is_still_called_hard_disk_on_hover_and_the_part_file_says_the_same()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var mesh = Nodes.Find<MeshInstance3D>(Fitted(runner), DiskNode);
        var label = ModelData.ParseLabel(ModelExtras.Of(mesh));
        AssertThat(label.IsValid).IsTrue();
        AssertThat(label.Value).IsEqual("Hard disk");
        AssertThat(BenchOf(runner).Shop.Data.Parts.FittedParts.Single().Part.Name).IsEqual(label.Value);
    }

    [TestCase]
    public void The_disks_own_model_has_no_slot_points_and_the_data_declares_none()
    {
        var scene = GD.Load<PackedScene>(MachineAssembly.ModelPath(DiskId)).Instantiate();
        var names = Nodes.FindAll<Node>(scene, "*", atLeast: 0).Select(n => n.Name.ToString()).ToList();
        scene.Free();
        AssertThat(SlotPoints.MissingFromData(DiskId, Array.Empty<string>(), names)).IsNull();
    }

    [TestCase]
    public void A_slot_in_the_data_that_the_case_model_has_no_point_for_is_refused_with_its_name()
    {
        using var fixture = ShopDataPath.Use("res://tests/Game/Fixtures/bay_missing_in_model_shop.json");
        var data = ShopLoader.Load();
        var scene = GD.Load<PackedScene>(CasePath).Instantiate<Node3D>();
        var body = Nodes.Find<Node3D>(scene, "case_at_desktop");
        var message = string.Empty;
        try
        {
            MachineAssembly.Place(body, data);
        }
        catch (InvalidOperationException e)
        {
            message = e.Message;
        }

        scene.Free();
        AssertThat(message).OverrideFailureMessage("the case without the slot point was accepted").Contains("slot.bay_9");
        AssertThat(message).Contains("at-desktop");
    }

    [TestCase]
    public void Null_is_a_programming_error()
    {
        AssertThrown(() => MachineAssembly.Place(null!, ShopLoader.Load())).IsInstanceOf<ArgumentNullException>();
        var body = new Node3D();
        AssertThrown(() => MachineAssembly.Place(body, null!)).IsInstanceOf<ArgumentNullException>();
        body.Free();
    }
}
