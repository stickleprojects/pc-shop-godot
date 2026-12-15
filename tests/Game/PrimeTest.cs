using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>
/// AC22 (decision 7): the first drag must not hitch. The one-off costs of the first pointer event (reading every
/// mesh's triangles for the ray test, and the highlight shaders' first draw) are paid while the scene loads.
/// A frame time cannot show this reliably (CI's renderer is far slower than a hitch), so the test checks the
/// causes: the tables are built before any pointer exists, the load frames end by themselves, and nothing
/// is left highlighted afterwards.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PrimeTest
{
    // Every mesh the picker can hit: the case and what stands on the bench, shown or not.
    private static List<MeshInstance3D> PickableMeshes(ISceneRunner runner) =>
        BenchOf(runner).PickRoots.SelectMany(root => Nodes.FindAll<MeshInstance3D>(root, "*", atLeast: 0)).ToList();

    [TestCase]
    public async Task The_face_tables_exist_before_the_first_pointer_event()
    {
        using var runner = SceneRunners.Load(MainScene);
        var picker = PickerOf(runner);
        var meshes = PickableMeshes(runner).Count;
        AssertThat(meshes).IsGreater(0);
        AssertThat(picker.FacesCached).IsEqual(meshes);
        await runner.SimulateFrames(1);
        AssertThat(picker.FacesCached).IsEqual(meshes);
    }

    [TestCase]
    public async Task The_load_frames_end_and_leave_nothing_highlighted()
    {
        using var runner = SceneRunners.Load(MainScene);
        var picker = PickerOf(runner);
        var meshes = PickableMeshes(runner);
        AssertThat(picker.Primed).IsFalse();
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsTrue();
        // the priming runs for a few frames of the game's own, so it ends within the slack alone
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the picker's load frames to end");
        AssertThat(picker.Primed).IsTrue();
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsFalse();
        AssertThat(picker.HoveredPart is null).IsTrue();
    }

    [TestCase]
    public async Task The_meshes_hidden_until_accepting_are_cached_at_load_and_primed_when_shown()
    {
        using var runner = SceneRunners.Load(GameScene);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        var meshes = PickableMeshes(runner);
        AssertThat(picker.FacesCached).IsEqual(meshes.Count);
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the picker's load frames to end");
        // accepted in the same frame it is checked in: no frame can end the priming in between (the click itself is TicketTest's)
        bench.Shop.Job.Accept();
        AssertThat(picker.Primed).OverrideFailureMessage("accepting did not start the priming again").IsFalse();
        var shown = Nodes.FindAll<MeshInstance3D>(bench.Monitor, "*");
        AssertThat(shown.Any(m => m.MaterialOverlay is not null)).IsTrue();
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the priming after accepting to end");
        // the pointer is left over the bench, where accepting put it: take it to empty bench so nothing is hovered
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await Wait.Until(runner, () => picker.HoveredPart is null, TestTimings.Slack, "the hover to clear");
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsFalse();
        AssertThat(picker.FacesCached).IsEqual(meshes.Count);
    }

    [TestCase]
    public async Task The_card_nodes_meshes_are_cached_shown_or_not_and_the_carried_card_can_be_picked_once_shown()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        var pickable = PickableMeshes(runner);
        foreach (var card in new[] { bench.SlotCard, bench.RestCard, bench.CarriedCard })
        {
            foreach (var mesh in Nodes.FindAll<MeshInstance3D>(card, "*"))
            {
                AssertThat(pickable.Contains(mesh)).OverrideFailureMessage($"{mesh.Name} of {card.Name} is not among the picker's meshes").IsTrue();
            }
        }

        AssertThat(picker.FacesCached).IsEqual(pickable.Count);
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the picker's load frames to end");
        bench.CarriedCard.Visible = true;
        bench.CarriedCard.GlobalTransform = bench.RestCard.GlobalTransform;
        await ZoomOutFully(runner);
        var at = await CardHelpers.ShowCard(runner, bench.CarriedCard);
        AssertThat(at is not null).OverrideFailureMessage("the carried card cannot be picked").IsTrue();
    }

    // A card in the parts box is a model made when the part arrives: its meshes are read and its shaders primed before the first hover.
    [TestCase]
    public async Task A_card_put_in_the_box_is_cached_and_primed_then_left_unhighlighted()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the picker's load frames to end");
        bench.Shop.Box.Put(PcShop.Core.Card.DeadVga);
        AssertThat(picker.Primed).OverrideFailureMessage("a model made for the box did not start the priming again").IsFalse();
        var meshes = Nodes.FindAll<MeshInstance3D>(bench.BoxView.Cards[0], "*");
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsTrue();
        await Wait.Until(runner, () => picker.Primed, TestTimings.Slack, "the priming after the part arrived to end");
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await Wait.Until(runner, () => picker.HoveredPart is null, TestTimings.Slack, "the hover to clear");
        AssertThat(meshes.Any(m => m.MaterialOverlay is not null)).IsFalse();
        AssertThat(picker.FacesCached).IsEqual(PickableMeshes(runner).Count);
    }
}
