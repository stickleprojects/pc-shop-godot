using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Display;

/// <summary>
/// Playtest 15 Dec 2026 (Kieron): the hover highlight on the card ran along the case's back panel and the motherboard's back edge, far
/// beyond the card. The card is outlined by a box for each of its own meshes (its board and its bracket), and the screw in its bracket,
/// a part of its own, is left to its own hover.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CardHoverTest
{
    private const string BodyName = "vga_card";
    private const string BracketName = "card_bracket";
    private const string ChipName = "gpu_chip";

    private static Vector3 CentreOf(Node3D mesh) => mesh.GlobalTransform * ((MeshInstance3D)mesh).GetAabb().GetCenter();

    [TestCase]
    public async Task Hovering_the_card_outlines_its_board_and_its_bracket_and_not_the_space_beside_the_board()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var at = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var outlines = Nodes.Find<Outlines>(runner, "Outlines");
        AssertThat(PickerOf(runner).HoveredLabel).IsEqual("VGA card");
        var body = Nodes.Find<Node3D>(bench.SlotCard, BodyName);
        var bracket = Nodes.Find<Node3D>(bench.SlotCard, BracketName);
        AssertThat(outlines.Claims(CentreOf(Nodes.Find<Node3D>(bench.SlotCard, ChipName)))).OverrideFailureMessage("the graphics chip is not outlined").IsTrue();
        AssertThat(outlines.Claims(CentreOf(bracket))).OverrideFailureMessage("the bracket is not outlined").IsTrue();
        // the point level with the bracket's side and half way up the board: inside the card's one big box, but in the air beside the board
        var bracketAt = body.ToLocal(CentreOf(bracket));
        var boardAt = ((MeshInstance3D)body).GetAabb().GetCenter();
        var beside = body.ToGlobal(new Vector3(bracketAt.X, boardAt.Y, boardAt.Z));
        AssertThat(outlines.Claims(beside)).OverrideFailureMessage("the highlight claims the space beside the board, where the panel's and the motherboard's edges lie").IsFalse();
    }

    [TestCase]
    public void The_outline_shaders_arrays_are_as_long_as_the_boxes_the_card_has_meshes_for()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var meshes = PartPicker.OwnMeshes(BenchOf(runner).SlotCard).Count();
        var shader = Godot.FileAccess.GetFileAsString("res://shaders/outline.gdshader");

        AssertThat(meshes).OverrideFailureMessage($"the card has {meshes} meshes, more than the {Outlines.MaxBoxes} boxes the outline has").IsLessEqual(Outlines.MaxBoxes);
        AssertThat(shader.Contains($"highlight_min[{Outlines.MaxBoxes}]", System.StringComparison.Ordinal)).OverrideFailureMessage("the shader's arrays are not MaxBoxes long").IsTrue();
        AssertThat(shader.Contains($"highlight_max[{Outlines.MaxBoxes}]", System.StringComparison.Ordinal)).IsTrue();
    }

    [TestCase]
    public async Task Hovering_the_card_tints_its_meshes_but_not_the_screw_in_its_bracket()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var at = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        foreach (var name in new[] { BodyName, BracketName, ChipName })
        {
            AssertThat(Nodes.Find<MeshInstance3D>(bench.SlotCard, name).MaterialOverlay is not null).OverrideFailureMessage($"{name} is not tinted").IsTrue();
        }

        var screw = bench.BracketScrew.Screw;
        var screwMeshes = Nodes.FindAll<MeshInstance3D>(screw, "*", atLeast: 0).ToList();
        if (screw is MeshInstance3D own)
        {
            screwMeshes.Add(own);
        }

        AssertThat(screwMeshes.Count).IsGreater(0);
        foreach (var mesh in screwMeshes)
        {
            AssertThat(mesh.MaterialOverlay).OverrideFailureMessage("the screw is tinted with the card").IsNull();
        }

    }
}
