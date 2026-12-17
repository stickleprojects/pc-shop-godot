using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

/// <summary>AC13 to AC20 (R6 to R9): the parts box stands open on the bench in view and clear of the cover; a removed card goes into it, lies inside it, and is dragged out to the slot or the bin; the rest place holds only the bought card.</summary>
[TestSuite]
[RequireGodotRuntime]
public class PartsBoxTest
{
    private const int BoxCorners = 8;
    private const int RemovedCards = 2; // the dead card and the bought card, both taken out of the machine
    private const int VerticesPerTriangle = 3; // a face table lists each triangle's corners one after the other
    private const int LastVertex = 2;
    private const int YawStepDegrees = 15;
    private const int TripSamples = 20;

    // the box's own place in the bench model
    private const string PartsBoxPlace = "place.parts_box";

    private static Aabb WorldBounds(Bench bench) => bench.PartsBox.GlobalTransform * bench.BoxView.Bounds;

    // The dead card out of the slot and into the box, with the mouse: cover off, bracket screw out, drag, let go over the box.
    private static async Task DeadCardIntoBox(ISceneRunner runner)
    {
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await DragSlotCardToBoxAndPutDown(runner);
    }

    private static Aabb CardBox(Node3D card) => MeshBox(card);

    private static void AssertInsideBox(Bench bench, Node3D card)
    {
        var inside = (bench.PartsBox.GlobalTransform * bench.BoxView.Inside).Grow(Tolerances.Computed);
        AssertThat(inside.Encloses(CardBox(card))).OverrideFailureMessage($"{card.Name} does not lie inside the box").IsTrue();
    }

    [TestCase]
    public void The_box_is_in_the_scene_at_its_place_in_the_bench_model_and_in_its_group()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var place = ModelPoints.Find(Nodes.Find<Node3D>(bench, "BenchModel"), PartsBoxPlace);
        AssertThat(bench.PartsBox.GetParent()).IsEqual(bench.Stage);
        AssertThat(bench.PartsBox.IsInGroup(Things.PartsBoxGroup)).IsTrue();
        AssertThat(bench.PartsBox.GlobalPosition.DistanceTo(place.GlobalPosition)).IsLess(Tolerances.Placed);
    }

    [TestCase]
    public void The_box_is_open_and_its_floor_is_what_the_eye_sees_through_the_top()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var view = bench.BoxView;
        var inside = view.Inside;
        var floor = Nodes.Find<MeshInstance3D>(bench.PartsBox, PartsBoxView.FloorName);
        var above = bench.PartsBox.GlobalTransform * (inside.GetCenter() + (Vector3.Up * inside.Size.Y));
        // a ray straight down from above the middle of the inside reaches the floor and meets nothing else on the way
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(bench.PartsBox, "*"))
        {
            var toMesh = mesh.GlobalTransform.AffineInverse();
            var from = toMesh * above;
            var along = toMesh.Basis * Vector3.Down;
            var faces = mesh.Mesh.GetFaces();
            var hits = 0;
            for (var i = 0; i + LastVertex < faces.Length; i += VerticesPerTriangle)
            {
                hits += Geometry3D.RayIntersectsTriangle(from, along, faces[i], faces[i + 1], faces[i + LastVertex]).VariantType == Variant.Type.Nil ? 0 : 1;
            }

            AssertThat(mesh == floor ? hits > 0 : hits == 0).OverrideFailureMessage($"{mesh.Name}: {hits} triangles above the middle of the box's inside").IsTrue();
        }

        // and the pointer over the middle finds the box
        var picked = PickerOf(runner).PickAt(BoxPoint(runner), out var label);
        AssertThat(picked is not null && (picked == bench.PartsBox || bench.PartsBox.IsAncestorOf(picked))).OverrideFailureMessage("the middle of the box does not show the box").IsTrue();
        AssertThat(label).IsEqual("Parts box");
    }

    [TestCase]
    public async Task The_box_is_wholly_in_frame_in_the_bottom_right_and_under_no_panel_at_the_whole_bench_view()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ShowWholeBench(runner);
        var camera = CameraOf(runner);
        var world = WorldBounds(BenchOf(runner));
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = new Vector2(float.MinValue, float.MinValue);
        for (var corner = 0; corner < BoxCorners; corner++)
        {
            var point = world.GetEndpoint(corner);
            AssertThat(camera.IsPositionBehind(point)).IsFalse();
            var at = camera.UnprojectPosition(point);
            low = new Vector2(Mathf.Min(low.X, at.X), Mathf.Min(low.Y, at.Y));
            high = new Vector2(Mathf.Max(high.X, at.X), Mathf.Max(high.Y, at.Y));
        }

        var rect = new Rect2(low, high - low);
        AssertThat(rect.Position.X >= 0 && rect.Position.Y >= 0 && rect.End.X <= TestFrames.Width && rect.End.Y <= TestFrames.Height)
            .OverrideFailureMessage($"the box is not wholly in frame: {rect}").IsTrue();
        var middle = rect.GetCenter();
        AssertThat(middle.X >= TestFrames.Width * TestFrames.Middle && middle.Y >= TestFrames.Height * TestFrames.Middle)
            .OverrideFailureMessage($"the box is not in the bottom right: {rect}").IsTrue();
        var hud = HudOf(runner);
        foreach (var panel in new Control[] { hud.Toolbar, hud.Tray, hud.Ticket, hud.Money, hud.Stock, hud.Bin, hud.Message, hud.Captions })
        {
            if (panel.IsVisibleInTree())
            {
                AssertThat(panel.GetGlobalRect().Intersects(rect)).OverrideFailureMessage($"{panel.Name} covers the box ({panel.GetGlobalRect()} against {rect})").IsFalse();
            }
        }
    }

    [TestCase]
    public async Task The_hand_over_the_box_shows_its_label()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ShowWholeBench(runner);
        runner.SimulateMouseMove(BoxPoint(runner));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(HudOf(runner).LabelVisible).IsTrue();
        AssertThat(HudOf(runner).LabelText.Text).IsEqual("Parts box");
    }

    [TestCase]
    public async Task Pulling_the_dead_card_and_letting_go_over_the_box_puts_it_in_the_box_and_it_lies_inside()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await DeadCardIntoBox(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.Cards.Carry.Carried).IsNull();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Empty);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(1);
        AssertInsideBox(bench, bench.BoxView.Cards[0]);
        AssertThat(Nodes.Find<Node3D>(bench.BoxView.Cards[0], CardView.ScorchName).Visible).IsTrue();
    }

    [TestCase]
    public async Task A_card_in_the_box_dragged_to_the_slot_is_seated_the_box_is_empty_and_its_screw_fits_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await DeadCardIntoBox(runner);
        await DragBoxCardTo(runner, 0, SlotPoint(runner));
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Seated);
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(0);
        await DoUpBracketScrew(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
    }

    [TestCase]
    public async Task A_card_in_the_box_dragged_to_the_bin_is_gone()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await DeadCardIntoBox(runner);
        await DragBoxCardTo(runner, 0, BinPoint(runner));
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(0);
        AssertThat(bench.CarriedCard.Visible).IsFalse();
    }

    [TestCase]
    public async Task Two_removed_cards_both_lie_inside_the_box_at_different_places_and_each_can_be_dragged_out()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await DeadCardIntoBox(runner);
        await FitBoughtCard(runner);
        await DragSlotCardToBoxAndPutDown(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(RemovedCards);
        var cards = bench.BoxView.Cards;
        foreach (var card in cards)
        {
            AssertInsideBox(bench, card);
        }

        AssertThat(cards[0].GlobalPosition.DistanceTo(cards[1].GlobalPosition)).IsGreater(Tolerances.Moved);
        var removed = bench.Shop.Box.At(0);
        await DragBoxCardTo(runner, 1, BinPoint(runner));
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.Shop.Box.At(0)).IsSame(removed);
        await DragBoxCardTo(runner, 0, SlotPoint(runner));
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(bench.Shop.Machine.Slot.Card).IsSame(removed);
    }

    [TestCase]
    public void The_bench_has_one_rest_place_and_the_scene_none_for_a_second()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var places = Nodes.FindAll<Node3D>(Nodes.Find<Node3D>(bench, "BenchModel"), ModelNames.ToGodotName("place.loose_card") + "*");
        AssertThat(places.Count).IsEqual(1);
        AssertThat(bench.RestCard.GlobalPosition.DistanceTo(places[0].GlobalPosition)).IsLess(Tolerances.Placed);
    }

    [TestCase]
    public async Task The_bought_card_rests_alone_while_the_removed_card_lies_in_the_box()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        AssertThat(bench.Shop.RestPlace.Card).IsSame(Card.WorkingVga);
        await DeadCardIntoBox(runner);
        AssertThat(bench.Shop.RestPlace.Card).IsSame(Card.WorkingVga);
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.RestCard.GlobalPosition.DistanceTo(bench.BoxView.Cards[0].GlobalPosition)).IsGreater(Tolerances.Moved);
        AssertInsideBox(bench, bench.BoxView.Cards[0]);
        var rest = CardBox(bench.RestCard);
        AssertThat((bench.PartsBox.GlobalTransform * bench.BoxView.Bounds).Intersects(rest)).OverrideFailureMessage("the rest card lies in the box").IsFalse();
    }

    [TestCase]
    public async Task A_card_let_go_elsewhere_goes_to_the_box_and_taking_the_card_then_succeeds()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BenchPoints.EmptyBench);
        await PutDownHeldPart(runner);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.Shop.RestPlace.Card).IsNull();
        await Click(runner, HudOf(runner).Stock.Take);
        AssertThat(HudOf(runner).Message.Visible).OverrideFailureMessage($"the take was refused: {HudOf(runner).Message.Text.Text}").IsFalse();
        AssertThat(bench.Shop.RestPlace.Card).IsSame(Card.WorkingVga);
    }

    // Whether any part of the cover, as the pose puts it, is in the box: a vertex inside it, or one of its twelve edges through a triangle.
    private static bool CoverMeetsBox(List<(Transform3D InCover, Vector3[] Faces)> parts, Transform3D pose, Aabb box)
    {
        var edges = new List<(Vector3, Vector3)>();
        for (var corner = 0; corner < BoxCorners; corner++)
        {
            for (var other = corner + 1; other < BoxCorners; other++)
            {
                var a = box.GetEndpoint(corner);
                var b = box.GetEndpoint(other);
                // two corners share an edge when they differ on exactly one axis
                var differing = (Mathf.IsEqualApprox(a.X, b.X) ? 0 : 1) + (Mathf.IsEqualApprox(a.Y, b.Y) ? 0 : 1) + (Mathf.IsEqualApprox(a.Z, b.Z) ? 0 : 1);
                if (differing == 1)
                {
                    edges.Add((a, b));
                }
            }
        }

        foreach (var (inCover, faces) in parts)
        {
            var toWorld = pose * inCover;
            var world = faces.Select(f => toWorld * f).ToArray();
            if (world.Any(v => box.HasPoint(v)))
            {
                return true;
            }

            for (var i = 0; i + LastVertex < world.Length; i += VerticesPerTriangle)
            {
                foreach (var (a, b) in edges)
                {
                    if (Geometry3D.SegmentIntersectsTriangle(a, b, world[i], world[i + 1], world[i + LastVertex]).VariantType != Variant.Type.Nil)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    [TestCase]
    public async Task The_cover_at_its_slide_off_place_and_all_along_its_trip_stays_clear_of_the_box_at_any_yaw()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        var view = bench.CoverControl;
        var box = WorldBounds(bench);
        var toCover = view.Cover.GlobalTransform.AffineInverse();
        var parts = Nodes.FindAll<MeshInstance3D>(view.Cover, "*").Select(mesh => (toCover * mesh.GlobalTransform, mesh.Mesh.GetFaces())).ToList();
        for (var degrees = 0; degrees < CircleDegrees; degrees += YawStepDegrees)
        {
            bench.Turntable.Rotation = new Vector3(0, Mathf.DegToRad(degrees), 0);
            for (var step = 0; step <= TripSamples; step++)
            {
                var pose = view.TripPose(toBackground: true, step / (float)TripSamples);
                AssertThat(CoverMeetsBox(parts, pose, box)).OverrideFailureMessage($"the cover meets the box at yaw {degrees}, step {step}").IsFalse();
            }
        }
    }
}
