using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// AC17 and AC5 (M4: turned by real drags and the wheel): the picture, opened by the test, not yet by a click: a held card is drawn large over a softly blurred bench, in a 640x480 viewport of its own,
/// every colour of the frame in the palette, with a dark edge round it. A frame suite: it draws, so it runs only under make frames.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandViewFramesTest
{
    // Chosen, not derived: the fewest board-coloured pixels in the card's area that show the board is drawn, not a stray pixel or two.
    private const int BoardPixels = 200;

    // Chosen, not derived: the fewest extra near-black pixels the part's outline adds to its area, so a drawn edge, not a stray pixel, passes.
    private const int OutlinePixels = 100;

    // Chosen, not derived: the least share of the frame the held card covers for it to count as drawn large (on the bench it covers far less).
    private const double LargeShare = 0.1;

    // The share of the card's area, taken from each side, that is the card's middle: the bench's blur must not reach it.
    private const double MiddleInset = 0.3;

    // Chosen, not derived: the background must keep at most this share of the fine detail it has unblurred.
    private const double BlurredDetailShare = 0.7;

    // Chosen, not derived: how far round the card's area, in pixels, is left out of the background's detail, where its outline and shadow are.
    private const int CardMargin = 8;

    // The card on the rest place, its model as a part: the part held in these tests.
    private static Node3D CardOf(ISceneRunner runner) => BenchOf(runner).RestCard;

    private static async Task<(Image Frame, Rect2I Card)> HoldCard(ISceneRunner runner, string name)
    {
        var hand = HandViewOf(runner);
        hand.Open(CardOf(runner));
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        var frame = await Capture(runner);
        Save(frame, name);
        return (frame, ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size));
    }

    // How much the pixels change from one to the next, along rows and columns, outside the card: the fine detail of the background.
    private static double Detail(Image frame, Rect2I card)
    {
        var around = card.Grow(CardMargin);
        var total = 0.0;
        for (var y = 0; y < TestFrames.Height - 1; y++)
        {
            for (var x = 0; x < TestFrames.Width - 1; x++)
            {
                if (around.HasPoint(new Vector2I(x, y)))
                {
                    continue;
                }

                var here = Luminance(frame.GetPixel(x, y));
                total += System.Math.Abs(here - Luminance(frame.GetPixel(x + 1, y))) + System.Math.Abs(here - Luminance(frame.GetPixel(x, y + 1)));
            }
        }

        return total;
    }

    private static int NearBlack(Image frame, Rect2I area) =>
        Enumerable.Range(area.Position.Y, area.Size.Y).Sum(y => Enumerable.Range(area.Position.X, area.Size.X).Count(x => IsNearBlack(frame.GetPixel(x, y))));

    [TestCase]
    public async Task A_held_card_is_drawn_large_in_a_640x480_viewport_with_every_colour_in_the_palette()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        BenchOf(runner).Shop.Box.Put(PcShop.Core.Parts.Card.DeadVga);
        var (frame, card) = await HoldCard(runner, "hand_view.png");
        var hand = HandViewOf(runner);

        AssertThat(hand.Viewport.Size).IsEqual(TestFrames.Size);
        AssertThat(card.Size.X * card.Size.Y).OverrideFailureMessage("the held card is not drawn large").IsGreater((int)(TestFrames.Width * TestFrames.Height * LargeShare));
        var palette = LoadPalette();
        var stray = Colours(frame).Select(Unpack).Where(c => !palette.Contains((byte)c.R8, (byte)c.G8, (byte)c.B8)).ToList();
        AssertThat(stray.Count).OverrideFailureMessage($"{stray.Count} colours of the frame are not in the palette").IsEqual(0);
        var green = 0;
        for (var y = card.Position.Y; y < card.End.Y; y++)
        {
            for (var x = card.Position.X; x < card.End.X; x++)
            {
                var c = frame.GetPixel(x, y);
                green += c.G > c.R && c.G > c.B ? 1 : 0;
            }
        }

        AssertThat(green).OverrideFailureMessage("the card's board is not drawn in its green").IsGreater(BoardPixels);
    }

    [TestCase]
    public async Task A_held_card_has_a_dark_edge_round_it()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var (withEdge, card) = await HoldCard(runner, "hand_view_edges_on.png");
        Nodes.Find<Outlines>(HandViewOf(runner).Viewport, "PartOutlines").SetVisible(false);
        var without = await Capture(runner);
        Save(without, "hand_view_edges_off.png");

        AssertThat(NearBlack(withEdge, card) - NearBlack(without, card)).OverrideFailureMessage("the held card has no dark edge").IsGreater(OutlinePixels);
    }

    // AC8 (R4): the pixels that change when a piece is highlighted are its yellow edge; none may be on what stands beside it (the capacitors by the contacts, the board round a chip).
    [TestCase("edge_fingers", 0)]
    [TestCase("edge_fingers", NearerNotches)]
    [TestCase("memory_chip_1", 0)]
    [TestCase("memory_chip_1", NearerNotches)]
    public async Task Highlighting_a_piece_of_the_held_card_colours_its_own_edge_and_nothing_beside_it(string piece, int notches)
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var hand = HandViewOf(runner);
        hand.Open(CardOf(runner));
        await Turn(runner, new Vector2(0, TiltDrag));
        for (var i = 0; i < notches; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            await runner.AwaitInputProcessed();
        }

        var outlines = Nodes.Find<Outlines>(hand.Viewport, "PartOutlines");
        var mesh = Nodes.Find<MeshInstance3D>(hand.Held!, piece);
        // the label would lie over the picture, so the outlines are told directly
        outlines.SetHighlight(null);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var plain = hand.Viewport.GetTexture().GetImage();
        outlines.SetHighlight(mesh);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var lit = hand.Viewport.GetTexture().GetImage();
        Save(lit, $"hand_view_highlight_{piece}_{notches}.png");

        var own = ScreenRect(hand.Camera, MeshBox(mesh), TestFrames.Size).Grow(EdgePixels);
        var whole = new Rect2I(Vector2I.Zero, TestFrames.Size);
        var inside = Differing(plain, lit, own.Intersection(whole));
        GD.Print($"HIGHLIGHT {piece} {notches}: {inside} of its own, {Differing(plain, lit, whole) - inside} beside it, {LitBesideBlue(plain, lit)} on capacitors, rect {own}");
        AssertThat(inside).OverrideFailureMessage($"{piece} has no yellow edge").IsGreater(OutlinePixels);
        AssertThat(Differing(plain, lit, whole) - inside).OverrideFailureMessage($"the highlight of {piece} colours edges beside it").IsEqual(0);
        AssertThat(LitBesideBlue(plain, lit)).OverrideFailureMessage($"the highlight of {piece} colours a capacitor's edge").IsEqual(0);
    }

    // The pixels of a highlight that touch a capacitor (the only blue on the card): the capacitors overlap the contacts' area on screen.
    private static int LitBesideBlue(Image plain, Image lit)
    {
        var count = 0;
        for (var y = 1; y < TestFrames.Height - 1; y++)
        {
            for (var x = 1; x < TestFrames.Width - 1; x++)
            {
                if (plain.GetPixel(x, y) != lit.GetPixel(x, y) && (IsBlue(plain.GetPixel(x - 1, y)) || IsBlue(plain.GetPixel(x + 1, y)) || IsBlue(plain.GetPixel(x, y - 1)) || IsBlue(plain.GetPixel(x, y + 1))))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool IsBlue(Color colour) => colour.B > colour.R + BlueLead && colour.B > colour.G + BlueLead;

    // Chosen, not derived: how much stronger than red and green the blue of a capacitor is.
    private const float BlueLead = 0.1f;

    // Chosen, not derived: how far outside a piece's own box on screen its edge may be drawn.
    private const int EdgePixels = 2;

    // Chosen, not derived: a drag that tips the card so that the capacitors stand clear of the contacts in the picture, and wheel notches to a close look.
    private const float TiltDrag = 40;
    private const int NearerNotches = 4;

    [TestCase]
    public async Task The_bench_behind_a_held_card_is_blurred_and_the_card_is_not()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        // the HUD's lettering is sharp text, which would swamp the bench's own detail
        HudOf(runner).Visible = false;
        var (blurred, card) = await HoldCard(runner, "hand_view_blur_on.png");
        HandViewOf(runner).Blurred = false;
        var sharp = await Capture(runner);
        Save(sharp, "hand_view_blur_off.png");

        AssertThat(Differing(blurred, sharp, Inset(card, MiddleInset))).OverrideFailureMessage("the blur reaches the card").IsEqual(0);
        var detail = Detail(blurred, card);
        var unblurred = Detail(sharp, card);
        AssertThat(detail).OverrideFailureMessage($"the background keeps {detail:0} of its {unblurred:0} detail").IsLess(unblurred * BlurredDetailShare);
    }

    // Chosen, not derived: how far the drag goes that turns the card a quarter turn (90 degrees at HandHold's degrees a pixel), and how many wheel notches carry it past its nearest.
    private static readonly float QuarterTurnDrag = (float)(90 / PcShop.Controller.HandHold.DegreesPerPixel);
    private static readonly float HalfTurnDrag = 2 * QuarterTurnDrag;
    private const int NotchesToTheNearest = 60;

    // Chosen, not derived: how far in from the frame's edge a drag starts, on the background and inside the frame.
    private const float EdgeInset = 5;

    private static async Task Turn(ISceneRunner runner, Vector2 delta)
    {
        var from = new Vector2(delta.X >= 0 ? EdgeInset : TestFrames.Width - EdgeInset, delta.Y >= 0 ? EdgeInset : TestFrames.Height - EdgeInset);
        await Drag(runner, MouseButton.Left, from, from + delta);
    }

    private static void AssertDrawn(Image frame, Rect2I card, string what)
    {
        var palette = LoadPalette();
        var stray = Colours(frame).Select(Unpack).Where(c => !palette.Contains((byte)c.R8, (byte)c.G8, (byte)c.B8)).ToList();
        AssertThat(stray.Count).OverrideFailureMessage($"{stray.Count} colours of the {what} frame are not in the palette").IsEqual(0);
        var area = card.Intersection(new Rect2I(Vector2I.Zero, TestFrames.Size));
        AssertThat(NearBlack(frame, area)).OverrideFailureMessage($"the {what} frame has no dark edge round the card").IsGreater(OutlinePixels);
    }

    [TestCase]
    public async Task A_card_turned_by_drags_and_brought_near_by_the_wheel_is_drawn_in_the_palette_with_its_edge_from_every_side()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var (chip, chipRect) = await HoldCard(runner, "hand_view_chip_side.png");
        var hand = HandViewOf(runner);
        AssertDrawn(chip, chipRect, "chip side");

        await Turn(runner, Vector2.Up * QuarterTurnDrag);
        AssertDrawn(await Capture(runner), ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size), "contact edge");
        Save(await Capture(runner), "hand_view_contact_edge.png");
        await Turn(runner, Vector2.Down * QuarterTurnDrag);

        await Turn(runner, Vector2.Left * QuarterTurnDrag);
        var bracket = await Capture(runner);
        Save(bracket, "hand_view_bracket.png");
        AssertDrawn(bracket, ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size), "bracket");
        await Turn(runner, Vector2.Right * QuarterTurnDrag);

        await Turn(runner, Vector2.Right * HalfTurnDrag);
        var back = await Capture(runner);
        Save(back, "hand_view_back.png");
        AssertDrawn(back, ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size), "back");
        await Turn(runner, Vector2.Left * HalfTurnDrag);

        for (var i = 0; i < NotchesToTheNearest; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
        var nearest = await Capture(runner);
        Save(nearest, "hand_view_nearest.png");
        var nearRect = ScreenRect(hand.Camera, MeshBox(hand.Held!), TestFrames.Size);
        AssertDrawn(nearest, nearRect, "nearest");
        AssertThat(nearRect.Size.X * nearRect.Size.Y).OverrideFailureMessage("the card is not larger at the nearest than at the start").IsGreater(chipRect.Size.X * chipRect.Size.Y);
    }

    // Chosen, not derived: the burnt patch must be at least this wide, in pixels of the 640x480 picture, at the nearest (AC6).
    private const int PatchPixels = 60;

    // Chosen, not derived: the share of the patch's pixels that must differ between the dead card and the working one, so that the patch's colours are drawn on the dead card only (AC7).
    private const double PatchDiffShare = 0.3;

    // The card's parts the frames look at.
    private const string BurntPatchName = "scorch";
    private const string MemoryChipName = "memory_chip_1";

    // The card held up as the player has it: the dead card from the parts box, or the working one bought; the panels are put away, as they are for the player.
    private static async Task<Node3D> HoldFor(ISceneRunner runner, bool dead)
    {
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        Node3D body;
        if (dead)
        {
            bench.Shop.Box.Put(PcShop.Core.Parts.Card.DeadVga);
            await runner.SimulateFrames(TestFrames.SettleFrames);
            body = Nodes.Find<Node3D>(bench.BoxView.Cards[0], "vga_card");
        }
        else
        {
            await Click(runner, HudOf(runner).Stock.Take);
            await runner.SimulateFrames(TestFrames.SettleFrames);
            body = Nodes.Find<Node3D>(bench.RestCard, "vga_card");
        }

        HandViewOf(runner).TakeUp(body, dead ? PcShop.Controller.PartPlace.Box : PcShop.Controller.PartPlace.Bench);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        return body;
    }

    private static async Task BringNearest(ISceneRunner runner)
    {
        for (var i = 0; i < NotchesToTheNearest; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
    }

    private static Rect2I PatchRect(HandView hand) => ScreenRect(hand.Camera, OwnBox(Nodes.Find<MeshInstance3D>(hand.Held!, BurntPatchName)), TestFrames.Size);  // the burn's own mesh, not the soot under it

    [TestCase]
    public async Task At_the_nearest_the_dead_cards_burnt_patch_is_at_least_sixty_pixels_wide_and_the_working_card_has_none_of_its_colours()
    {
        Image dead;
        Rect2I patch;
        using (var runner = SceneRunners.Load(MainScene))
        {
            await HoldFor(runner, dead: true);
            var hand = HandViewOf(runner);
            Save(await Capture(runner), "hand_view_dead_start.png");
            // a chip's name on hover, as the player sees it (the panels are put away by the hand view itself)
            var chip = Nodes.Find<MeshInstance3D>(hand.Held!, MemoryChipName);
            runner.SimulateMouseMove(hand.Camera.UnprojectPosition(MeshBox(chip).GetCenter()));
            await runner.AwaitInputProcessed();
            Save(await Capture(runner), "hand_view_dead_start_chip_name.png");
            runner.SimulateMouseMove(BenchPoints.EmptyBench);
            await BringNearest(runner);
            dead = await Capture(runner);
            Save(dead, "hand_view_dead_nearest.png");
            patch = PatchRect(hand);
            AssertThat(HudOf(runner).PanelsShown).IsFalse();
        }

        AssertThat(patch.Size.X).OverrideFailureMessage($"the burnt patch is {patch.Size.X} pixels wide at the nearest ({patch})").IsGreaterEqual(PatchPixels);
        using var working = SceneRunners.Load(MainScene);
        await HoldFor(working, dead: false);
        await BringNearest(working);
        var clean = await Capture(working);
        Save(clean, "hand_view_working_nearest.png");

        var differing = Differing(dead, clean, patch);
        AssertThat(differing).OverrideFailureMessage($"only {differing} of the patch's {patch.Size.X * patch.Size.Y} pixels differ between the dead card and the working one").IsGreater((int)(patch.Size.X * patch.Size.Y * PatchDiffShare));
    }

    // Chosen, not derived: how far a drag turns the card for the frame that shows the burn at an angle, in degrees: well short of edge-on.
    private const double TiltDegrees = 35;

    // Chosen, not derived: the pointer goes this fraction of the burn's width in from its left edge, level with its middle, on the chip.
    private const int ChipCornerDivisor = 8;

    [TestCase]
    public async Task The_dead_cards_burn_is_drawn_tilted_and_under_the_pointer_and_in_the_parts_box_for_the_player_to_judge()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        bench.Shop.Box.Put(PcShop.Core.Parts.Card.DeadVga);
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker to prime the card in the box");
        // the dead card lying in the parts box, with the box in view (frame only: what the player sees on the bench)
        await ShowWholeBench(runner);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        Save(await Capture(runner), "hand_view_dead_in_box.png");

        var body = Nodes.Find<Node3D>(bench.BoxView.Cards[0], "vga_card");
        var hand = HandViewOf(runner);
        hand.TakeUp(body, PcShop.Controller.PartPlace.Box);
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await BringNearest(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        // the pointer on the graphics chip: its name and its yellow edges, with the soot round it
        var burn = PatchRect(hand);
        runner.SimulateMouseMove(new Vector2I(burn.Position.X + (burn.Size.X / ChipCornerDivisor), burn.GetCenter().Y));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(HudOf(runner).LabelVisible).OverrideFailureMessage("pointing at the graphics chip names nothing").IsTrue();
        Save(await Capture(runner), "hand_view_dead_nearest_pointer_on_chip.png");
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();

        // the burn at an angle
        await Turn(runner, Vector2.Up * (float)(TiltDegrees / PcShop.Controller.HandHold.DegreesPerPixel));
        Save(await Capture(runner), "hand_view_dead_nearest_tilted.png");
        // and from the other sides, for the soot's colour as the light on it changes
        var tilt = (float)(TiltDegrees / PcShop.Controller.HandHold.DegreesPerPixel);
        await Turn(runner, Vector2.Down * tilt);
        foreach (var (side, name) in new[] { (Vector2.Down, "down"), (Vector2.Left, "left"), (Vector2.Right, "right") })
        {
            await Turn(runner, side * tilt);
            Save(await Capture(runner), $"hand_view_dead_nearest_tilted_{name}.png");
            await Turn(runner, -side * tilt);
        }
    }
}
