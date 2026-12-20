using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Controller;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class HandHoldTests
{
    // A card-sized part and a small one, as the tests' own choice of box sizes in metres: neither is the card's real model.
    private static readonly Vector3 LargeSize = new(0.30f, 0.10f, 0.02f);
    private static readonly Vector3 SmallSize = new(0.01f, 0.01f, 0.005f);

    private const double Fov = 40;

    // The card model and its burnt patch (AC6): the camera's field of view is the scene's own, and the picture the game's 640x480.
    private const string CardPart = "base/graphics-card/vga16";
    private const string CardModel = "vga_card"; // the card model's own root node
    private const string BurntPatchMesh = "scorch";
    private const string SootMesh = "scorch_soot";
    private const string CardScene = "src/Game/scenes/main.tscn";
    private const int FrameHeight = 480;

    // The picture spans the view's field from its top edge to its bottom edge: twice the distance times the tangent of half the angle.
    private const double BothEdges = 2;

    // Chosen, not derived: how wide the burnt patch must be, in pixels of the 640x480 picture, at the nearest, to be seen clearly.
    private const double PatchPixels = 60;
    private const double DragPixels = 50;
    private const double RollSeconds = 0.5;
    private const int SmallTurnsInARun = 1500;
    private const int ManyZoomSteps = 200;
    private const int TurnsOnEveryAxis = 4;
    private const float QuarterTurn = 90;
    private const float HalfTurn = 180;

    // Chosen, not derived: a different turn on each axis (degrees), so that taking them in another order gives another result.
    private static readonly Vector3 LopsidedTurn = new(40, -75, 20);
    private const double FullTurn = 360;
    private const double Half = 0.5;
    private const double VeryLongDrag = 100000;
    private const float Tolerance = 1e-4f;

    // Where the part was picked up from, and how: a transform that is not the identity, so a wrong give-back shows.
    private static readonly Transform3D Origin = new(Basis.FromEuler(new Vector3(0.3f, 0.7f, -0.2f)), new Vector3(0.4f, 0.1f, -0.25f));

    private static HandHold Hold(Vector3? size = null, Vector3? startTurn = null, PartPlace place = PartPlace.Bench) =>
        new(place, Origin, size ?? LargeSize, Fov, startTurn ?? Vector3.Zero);

    // Where a point on the part's front (towards the player) goes when it is turned: it follows the screen's own axes.
    private static Vector3 Front(HandHold hold) => hold.Orientation * Vector3.Back;

    [Fact]
    public void A_drag_right_turns_the_front_right()
    {
        var hold = Hold();
        hold.Turn(new Vector2((float)DragPixels, 0));
        Assert.True(Front(hold).X > 0);
        Assert.Equal(0, Front(hold).Y, Tolerance);
    }

    [Fact]
    public void A_drag_left_turns_the_front_left()
    {
        var hold = Hold();
        hold.Turn(new Vector2(-(float)DragPixels, 0));
        Assert.True(Front(hold).X < 0);
    }

    [Fact]
    public void A_drag_down_brings_the_front_down_and_up_brings_it_up()
    {
        var down = Hold();
        down.Turn(new Vector2(0, (float)DragPixels));
        Assert.True(Front(down).Y < 0);
        var up = Hold();
        up.Turn(new Vector2(0, -(float)DragPixels));
        Assert.True(Front(up).Y > 0);
    }

    [Fact]
    public void A_drag_turns_by_the_set_amount_per_pixel()
    {
        var hold = Hold();
        hold.Turn(new Vector2((float)DragPixels, 0));
        var expected = Mathf.DegToRad((float)(DragPixels * HandHold.DegreesPerPixel));
        Assert.Equal(Mathf.Sin(expected), Front(hold).X, Tolerance);
        Assert.Equal(Mathf.Cos(expected), Front(hold).Z, Tolerance);
    }

    [Fact]
    public void Q_rolls_counterclockwise_and_E_clockwise_by_the_set_speed()
    {
        var q = Hold();
        q.RollCounterclockwise(RollSeconds);
        var angle = Mathf.DegToRad((float)(RollSeconds * HandHold.RollDegreesPerSecond));
        // the part's own right-hand side goes up when it is rolled counterclockwise
        Assert.Equal(Mathf.Sin(angle), (q.Orientation * Vector3.Right).Y, Tolerance);
        var e = Hold();
        e.RollClockwise(RollSeconds);
        Assert.Equal(-Mathf.Sin(angle), (e.Orientation * Vector3.Right).Y, Tolerance);
    }

    [Fact]
    public void Turning_is_about_the_screen_s_axes_also_after_the_part_has_been_turned_over()
    {
        var upright = Hold();
        var before = upright.Orientation;
        upright.Turn(new Vector2((float)DragPixels, 0));
        var turned = Hold(startTurn: new Vector3(0, HalfTurn, 0));
        var turnedBefore = turned.Orientation;
        turned.Turn(new Vector2((float)DragPixels, 0));
        // the same drag makes the same turn on the screen, whichever way up the part is
        Assert.True((upright.Orientation * before.Inverse()).IsEqualApprox(turned.Orientation * turnedBefore.Inverse()));
    }

    [Fact]
    public void The_part_comes_up_turned_as_its_data_says()
    {
        var hold = Hold(startTurn: new Vector3(0, -QuarterTurn, 0));
        // a quarter turn to the left about the upright axis: the part's front now faces to the left
        Assert.Equal(-1, hold.Orientation.Z.X, Tolerance);
        Assert.Equal(0, hold.Orientation.Z.Z, Tolerance);
    }

    [Fact]
    public void A_start_turn_on_all_three_axes_is_taken_in_the_order_godot_turns_a_node()
    {
        var degrees = LopsidedTurn;
        var radians = new Vector3(Mathf.DegToRad(degrees.X), Mathf.DegToRad(degrees.Y), Mathf.DegToRad(degrees.Z));
        Assert.True(Hold(startTurn: degrees).Orientation.IsEqualApprox(Basis.FromEuler(radians)));
    }

    [Fact]
    public void More_than_a_full_turn_works_on_every_axis_and_the_part_stays_a_pure_turn()
    {
        var hold = Hold();
        var fullTurnPixels = FullTurn / HandHold.DegreesPerPixel;
        for (var i = 0; i < TurnsOnEveryAxis; i++)
        {
            hold.Turn(new Vector2((float)fullTurnPixels, 0));
            hold.Turn(new Vector2(0, (float)fullTurnPixels));
            hold.RollClockwise(FullTurn / HandHold.RollDegreesPerSecond);
        }

        Assert.Equal(1, hold.Orientation.Determinant(), Tolerance);
        Assert.True(hold.Orientation.IsEqualApprox(Basis.Identity));
    }

    [Fact]
    public void Every_side_can_be_brought_to_face_the_player()
    {
        // a half turn each way about the screen's axes puts the back, and the top and bottom, to the front
        var around = Hold();
        around.Turn(new Vector2((float)(HalfTurn / HandHold.DegreesPerPixel), 0));
        Assert.Equal(-1, Front(around).Z, Tolerance);
        var over = Hold();
        over.Turn(new Vector2(0, (float)(QuarterTurn / HandHold.DegreesPerPixel)));
        Assert.Equal(-1, Front(over).Y, Tolerance);
    }

    [Fact]
    public void Many_small_turns_do_not_drift()
    {
        var hold = Hold();
        for (var i = 0; i < SmallTurnsInARun; i++)
        {
            hold.Turn(new Vector2(1, 1));
            hold.RollCounterclockwise(RollSeconds / SmallTurnsInARun);
        }

        Assert.Equal(1, hold.Orientation.Determinant(), Tolerance);
    }

    [Fact]
    public void It_starts_where_the_whole_part_fits_at_any_turn_with_room_to_zoom_out()
    {
        var hold = Hold();
        var radius = LargeSize.Length() * Half;
        var fits = radius / Math.Sin(Fov * Math.PI / HalfTurn * Half);
        Assert.Equal(fits, hold.Distance, TestValues.Precision);
        Assert.Equal(hold.Limits.Start, hold.Distance);
        Assert.True(hold.Limits.Furthest > hold.Distance);
    }

    [Fact]
    public void The_nearest_stops_short_of_the_part_reaching_the_eye()
    {
        var radius = LargeSize.Length() * Half;
        Assert.True(Hold().Limits.Nearest > radius);
        Assert.True(Hold().Limits.Nearest < Hold().Limits.Start);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Any_size_fits_so_the_limits_follow_the_part(bool large)
    {
        var size = large ? LargeSize : SmallSize;
        var limits = HandHold.LimitsFor(size, Fov);
        var radius = size.Length() * Half;
        Assert.InRange(limits.Start, limits.Nearest, limits.Furthest);
        Assert.True(limits.Nearest > radius);
        Assert.True(limits.Furthest > limits.Start);
    }

    [Fact]
    public void A_small_part_is_held_nearer_than_a_large_one()
    {
        Assert.True(HandHold.LimitsFor(SmallSize, Fov).Furthest < HandHold.LimitsFor(LargeSize, Fov).Furthest);
    }

    [Fact]
    public void A_narrower_view_needs_more_distance_to_fit_the_same_part()
    {
        // a narrower field of view needs more distance to fit the same part
        Assert.True(HandHold.LimitsFor(LargeSize, Fov * Half).Furthest > HandHold.LimitsFor(LargeSize, Fov).Furthest);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    [InlineData(180.0)]
    [InlineData(200.0)]
    public void A_field_of_view_outside_0_to_180_is_refused(double fov)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HandHold.LimitsFor(LargeSize, fov));
    }

    [Fact]
    public void A_part_with_no_size_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HandHold.LimitsFor(Vector3.Zero, Fov));
    }

    [Fact]
    public void Zooming_in_by_a_step_brings_it_nearer_by_the_shared_fraction_and_out_again()
    {
        var hold = Hold();
        var start = hold.Distance;
        hold.ZoomStep(nearer: true);
        Assert.Equal(start * (1 - OrbitView.ZoomPerStep), hold.Distance, TestValues.TightPrecision);
        hold.ZoomStep(nearer: false);
        Assert.Equal(start * (1 - OrbitView.ZoomPerStep) * (1 + OrbitView.ZoomPerStep), hold.Distance, TestValues.TightPrecision);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void It_zooms_out_from_where_it_starts_by_wheel_and_right_drag_for_a_large_and_a_small_part(bool large)
    {
        var hold = Hold(large ? LargeSize : SmallSize);
        var start = hold.Distance;
        hold.ZoomStep(nearer: false);
        Assert.True(hold.Distance > start);
        var stepped = hold.Distance;
        hold.ZoomDrag(new Vector2(0, (float)DragPixels));
        Assert.True(hold.Distance > stepped);
        Assert.True(hold.Distance <= hold.Limits.Furthest);
    }

    [Fact]
    public void A_right_drag_to_the_right_rolls_it_clockwise_and_to_the_left_counterclockwise_by_the_set_amount_without_zooming()
    {
        var angle = Mathf.DegToRad((float)(DragPixels * HandHold.DegreesPerPixel));
        var right = Hold();
        right.RightDrag(new Vector2((float)DragPixels, 0));
        Assert.Equal(-Mathf.Sin(angle), (right.Orientation * Vector3.Right).Y, Tolerance);
        Assert.Equal(right.Limits.Start, right.Distance, TestValues.Precision);
        var left = Hold();
        left.RightDrag(new Vector2(-(float)DragPixels, 0));
        Assert.Equal(Mathf.Sin(angle), (left.Orientation * Vector3.Right).Y, Tolerance);
    }

    [Fact]
    public void A_right_drag_up_and_down_zooms_without_rolling()
    {
        var hold = Hold();
        var before = hold.Orientation;
        hold.RightDrag(new Vector2(0, -(float)DragPixels));
        Assert.True(hold.Distance < hold.Limits.Start);
        Assert.True(hold.Orientation.IsEqualApprox(before));
    }

    [Fact]
    public void Reset_brings_back_the_turn_and_the_distance_it_came_up_with()
    {
        var hold = Hold(startTurn: new Vector3(QuarterTurn, 0, 0));
        var before = hold.Orientation;
        hold.Turn(new Vector2((float)DragPixels, (float)DragPixels));
        hold.RightDrag(new Vector2((float)DragPixels, -(float)DragPixels));
        Assert.False(hold.Orientation.IsEqualApprox(before));
        hold.Reset();
        Assert.True(hold.Orientation.IsEqualApprox(before));
        Assert.Equal(hold.Limits.Start, hold.Distance, TestValues.Precision);
    }

    [Fact]
    public void A_right_drag_up_brings_it_nearer_and_down_further()
    {
        var hold = Hold();
        hold.ZoomDrag(new Vector2(0, -(float)DragPixels));
        var nearer = hold.Distance;
        Assert.Equal(hold.Limits.Start * (1 - (DragPixels * OrbitView.ZoomPerPixel)), nearer, TestValues.Precision);
        hold.ZoomDrag(new Vector2(0, (float)DragPixels));
        Assert.True(hold.Distance > nearer);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Zoom_stops_at_both_limits_for_a_large_and_a_small_part(bool large)
    {
        var hold = Hold(large ? LargeSize : SmallSize);
        for (var i = 0; i < ManyZoomSteps; i++)
        {
            hold.ZoomStep(nearer: true);
        }

        Assert.Equal(hold.Limits.Nearest, hold.Distance);
        hold.ZoomDrag(new Vector2(0, -(float)VeryLongDrag));
        Assert.Equal(hold.Limits.Nearest, hold.Distance);
        for (var i = 0; i < ManyZoomSteps; i++)
        {
            hold.ZoomStep(nearer: false);
        }

        Assert.Equal(hold.Limits.Furthest, hold.Distance);
        hold.ZoomDrag(new Vector2(0, (float)VeryLongDrag));
        Assert.Equal(hold.Limits.Furthest, hold.Distance);
    }

    [Theory]
    [InlineData(PartPlace.Bench)]
    [InlineData(PartPlace.Box)]
    public void Putting_down_gives_back_the_place_and_transform_as_recorded(PartPlace place)
    {
        var hold = Hold(place: place);
        hold.Turn(new Vector2((float)DragPixels, (float)DragPixels));
        hold.RollClockwise(RollSeconds);
        hold.ZoomStep(nearer: true);

        Assert.True(hold.IsHeld);
        var back = hold.PutDown();
        Assert.False(hold.IsHeld);
        Assert.Equal(place, back.Place);
        Assert.Equal(Origin, back.Origin);
    }

    [Fact]
    public void A_part_that_has_been_put_down_can_not_be_used_again()
    {
        var hold = Hold();
        hold.PutDown();
        Assert.Throws<InvalidOperationException>(hold.PutDown);
        Assert.Throws<InvalidOperationException>(() => hold.Turn(Vector2.One));
        Assert.Throws<InvalidOperationException>(hold.Reset);
        Assert.Throws<InvalidOperationException>(() => hold.RollClockwise(RollSeconds));
        Assert.Throws<InvalidOperationException>(() => hold.Zoom(OrbitView.ZoomPerStep));
    }

    // The vertical field of view of the bench's camera, which the hand view's camera takes, from the scene file itself.
    private static double SceneFov()
    {
        var scene = System.IO.File.ReadAllText(System.IO.Path.Combine(GlbModel.RepoRoot(), CardScene));
        var match = System.Text.RegularExpressions.Regex.Match(scene, @"name=""Camera""[^\[]*?\bfov = ([0-9.]+)", System.Text.RegularExpressions.RegexOptions.Singleline);
        return match.Success ? double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : throw new InvalidOperationException("the scene has no camera field of view");
    }

    [Fact]
    public void At_the_nearest_the_cards_burnt_patch_is_at_least_sixty_pixels_wide_in_the_640x480_picture()
    {
        using var card = GlbModel.OpenPart(CardPart);
        var patch = card.NodeBounds(BurntPatchMesh).Size;
        var width = Math.Max(Math.Max(patch.X, patch.Y), patch.Z);
        var fov = SceneFov();
        var nearest = HandHold.LimitsFor(card.MeshBounds(Transform3D.Identity).Size, fov).Nearest;

        // the picture's height is what the field of view spans at the part's distance
        var pixels = width / (BothEdges * nearest * Math.Tan(fov * Math.PI / HalfTurn * Half)) * FrameHeight;

        Assert.True(pixels >= PatchPixels, $"the patch is {pixels:F1} pixels wide at the nearest, less than {PatchPixels}");
    }

    // Chosen, not derived: how far in metres a burn's layer may stand clear of the part it lies on (the layers are a fraction of a millimetre thick).
    private const float LayerReach = 0.002f;

    [Fact]
    public void The_burnt_patch_that_AC6_measures_is_the_burn_on_the_chip_and_the_soot_round_it_is_a_mesh_of_its_own_on_the_board()
    {
        using var card = GlbModel.OpenPart(CardPart);
        var burn = card.NodeBounds(BurntPatchMesh);
        var soot = card.NodeBounds(SootMesh);

        Assert.True(card.NodeBounds("gpu_chip").Grow(LayerReach).Encloses(burn), "the measured patch reaches beyond the graphics chip, so it is more than the burn on it");
        Assert.True(card.NodeBounds("vga_card").Grow(LayerReach).Encloses(soot), "the soot reaches beyond the board, into the air beside it");
        Assert.True(Math.Max(soot.Size.Y, soot.Size.Z) > Math.Max(burn.Size.Y, burn.Size.Z), "the soot is not wider than the burn");
    }

    // Everything the player can see of the shop that a held part must leave alone: the cards by identity, the box in order, the slot, the machine and the money.
    private sealed record ShopState(int Money, Card? Resting, IReadOnlyList<IPart> Box, SlotState Slot, Card? Fitted, bool PoweredOn, bool Picture, bool Booted, bool Showed);

    private static ShopState StateOf(Shop shop) => new(
        shop.Wallet.Money,
        shop.RestPlace.Card,
        Enumerable.Range(0, shop.Box.Count).Select(shop.Box.At).ToList(),
        shop.Machine.Slot.State,
        shop.Machine.Slot.Card,
        shop.Machine.IsPoweredOn,
        shop.Machine.HasPicture,
        shop.Machine.BootedSinceChange,
        shop.Machine.ShowedPictureSinceChange);

    private static void AssertSameState(ShopState before, ShopState after)
    {
        Assert.Equal(before.Money, after.Money);
        Assert.Same(before.Resting, after.Resting);
        Assert.Equal(before.Box.Count, after.Box.Count);
        for (var i = 0; i < before.Box.Count; i++)
        {
            Assert.Same(before.Box[i], after.Box[i]);
        }

        Assert.Equal(before.Slot, after.Slot);
        Assert.Same(before.Fitted, after.Fitted);
        Assert.Equal(before.PoweredOn, after.PoweredOn);
        Assert.Equal(before.Picture, after.Picture);
        Assert.Equal(before.Booted, after.Booted);
        Assert.Equal(before.Showed, after.Showed);
    }

    [Theory]
    [InlineData(PartPlace.Bench)]
    [InlineData(PartPlace.Box)]
    public void Holding_turning_zooming_and_putting_down_a_part_leaves_the_shop_s_cards_box_slot_machine_and_money_as_they_were(PartPlace place)
    {
        var shop = Shop.Open(ShopTests.Shipped());
        Assert.Null(shop.Stock.TryTake());
        shop.Box.Put(Card.DeadVga);
        Assert.Null(shop.Machine.TryUnscrew(true));
        shop.Machine.PowerOn();
        var before = StateOf(shop);
        Assert.NotNull(before.Resting);
        Assert.Single(before.Box);
        Assert.True(before.PoweredOn);
        var hold = Hold(place: place);

        hold.Turn(new Vector2((float)DragPixels, -(float)DragPixels));
        hold.RollCounterclockwise(RollSeconds);
        hold.Zoom(Half);
        hold.ZoomStep(true);
        hold.ZoomDrag(new Vector2(0, (float)DragPixels));
        var during = StateOf(shop);
        hold.PutDown();

        AssertSameState(before, during);
        AssertSameState(before, StateOf(shop));
    }
}
