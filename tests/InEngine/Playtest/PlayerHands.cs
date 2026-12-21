using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using CoreChassis = PcShop.Core.Chassis.Chassis;

namespace PcShop.Tests.Playtest;

/// <summary>
/// What the feature playtest suite does as the player's hands do it, through the real input path only: the screwdriver pressed and held on each screw, a real drag to pull a part out and let it go
/// over the box, a click on a row of the parts bin's list, the hand view turned with the mouse and Q, E and Z, a part carried from the box and let go over a slot, a click on Hand back. Nothing
/// here sets a state through the chassis (no <c>StartAt</c>); the helpers of <c>tests/InEngine/Support</c> that play with the mouse are used as they are.
/// </summary>
public static class PlayerHands
{
    // Chosen, not derived: a turn of the hand view by the mouse, in pixels, from the middle of the picture.
    private const float TurnPixels = 40;

    // Chosen, not derived: frames a roll key is held for, long enough to roll the part by more than rounding.
    private const int RollFrames = 20;

    // Chosen, not derived: the pointer's position as a share of the frame's width and height, the middle.
    private const float Half = 0.5f;

    /// <summary>The overlap of two parts, in cubic metres, that counts as no more than at the job's start: the boxes of meshes that touch share a sliver.</summary>
    public const double OverlapSlack = 0.00001;

    /// <summary>The node the bench draws the part at <paramref name="place"/> with.</summary>
    public static Node3D NodeAt(Bench bench, Place place)
    {
        var assembly = bench.Assembly;
        return assembly.Cards.Concat(assembly.Drives).Concat(assembly.FixedParts).Append(assembly.OnDesk).First(seated => seated.Place == place).Node;
    }

    /// <summary>The screws that hold the part at <paramref name="place"/>: a card's bracket screw, the fixing screws of a drive, the cage, the supply or the board, none for the case.</summary>
    public static IReadOnlyList<ScrewView> ScrewsAt(Bench bench, Place place)
    {
        if (place.Takes == PcShop.Core.Parts.Motherboard.IsaTakes)
        {
            return [bench.BracketScrewAt(place.Point)];
        }

        return bench.Shop.Machine.Chassis.ScrewedPlaces.Contains(place) ? bench.FixingScrewsAt(place) : [];
    }

    /// <summary>The hidden id of the part fitted at <paramref name="place"/>.</summary>
    public static UnitId UnitAt(Bench bench, Place place) => bench.Shop.Machine.Chassis.PartAt(place)?.Unit ?? throw new InvalidOperationException($"no part is fitted at '{place.Point}'");

    /// <summary>The cover's screws undone with the screwdriver and the cover dragged off its rails: the case open, as a player opens it.</summary>
    public static async Task OpenTheCase(ISceneRunner runner)
    {
        await CoverHelpers.UndoCoverScrewsByHand(runner);
        await CoverHelpers.DragCoverOff(runner);
    }

    /// <summary>Undoes <paramref name="screws"/> one after the other with the screwdriver, a real hold on each, waits for each to land in the tray, and puts the screwdriver back.</summary>
    public static async Task UndoScrews(ISceneRunner runner, IReadOnlyList<ScrewView> screws)
    {
        if (screws.Count == 0)
        {
            return;
        }

        await ToggleScrewdriver(runner);
        foreach (var view in screws)
        {
            var before = HudOf(runner).Tray.Tray.Count;
            var at = await ShowPart(runner, view.Labelled) ?? throw new InvalidOperationException("no view of the case shows a screw to undo");
            await PressAt(runner, at);
            await Wait.Until(runner, () => view.State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "a screw to come out");
            await Release(runner);
            await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screw to land in the tray");
        }

        await ToggleScrewdriver(runner);
    }

    /// <summary>Does up each of <paramref name="screws"/> that is out, with the screwdriver, a real hold on its empty hole, waits for the tray to give each up, and puts the screwdriver back.</summary>
    public static async Task DoUpScrews(ISceneRunner runner, IEnumerable<ScrewView> screws)
    {
        var undone = screws.Where(view => view.State.IsOut).ToList();
        if (undone.Count == 0)
        {
            return;
        }

        await ToggleScrewdriver(runner);
        foreach (var view in undone)
        {
            var before = HudOf(runner).Tray.Tray.Count;
            var at = await ShowPart(runner, view.Hole) ?? throw new InvalidOperationException("no view of the case shows a screw's empty hole");
            await PressAt(runner, at);
            await Wait.Until(runner, () => !view.State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "a screw to go back in");
            await Release(runner);
            await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before - 1, TestTimings.Slack, "the tray to give the screw up");
        }

        await ToggleScrewdriver(runner);
    }

    /// <summary>The hidden id of the part in the parts bin that came out of <paramref name="place"/>.</summary>
    public static UnitId UnitIn(Bench bench, Place place) =>
        Enumerable.Range(0, bench.Shop.Box.Count).Select(index => bench.Shop.Box.At(index)).First(part => bench.Shop.Box.WasIn(part.Unit) == place).Unit;

    /// <summary>The index in the parts bin of the part with <paramref name="unit"/>.</summary>
    public static int IndexInBin(Bench bench, UnitId unit) => Enumerable.Range(0, bench.Shop.Box.Count).First(index => bench.Shop.Box.At(index).Unit == unit);

    /// <summary>
    /// Takes the part at <paramref name="place"/> out as the player does: its screws undone with the screwdriver, then a real pull up from the part over the parts box, let go there. The close
    /// view that opens on the part is put down with Esc. Returns the part's hidden id.
    /// </summary>
    public static async Task<UnitId> TakeOutByHand(ISceneRunner runner, Place place, string body, bool large)
    {
        var bench = BenchOf(runner);
        var unit = UnitAt(bench, place);
        await UndoScrews(runner, ScrewsAt(bench, place));
        await ShowWholeBench(runner);
        var node = place == CoreChassis.DeskPlace ? bench.CaseBody : Nodes.Find<Node3D>(NodeAt(bench, place), body);
        var from = await ShowPart(runner, node) ?? throw new InvalidOperationException($"the part at '{place.Point}' cannot be seen");
        await DragCard(runner, from, BoxPoint(runner), large);
        AssertThat(bench.Shop.Box.Find(unit)).OverrideFailureMessage($"the part at '{place.Point}' did not come out into the bin: {HudOf(runner).Message.Text.Text}").IsNotNull();
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }

        return unit;
    }

    /// <summary>Clicks the row of the part with <paramref name="unit"/> in the parts bin's list, turns the part in the hand view with the mouse, rolls it with E and Q, brings it back with Z and turns it again; puts it down with Esc.</summary>
    /// <returns>The hand view's turn when the part was put down.</returns>
    public static async Task<Basis> PickFromList(ISceneRunner runner, UnitId unit)
    {
        var hand = HandViewOf(runner);
        var button = HudOf(runner).BinList.ButtonOf(unit) ?? throw new InvalidOperationException("the part has no row in the list");
        await Click(runner, button);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hand.IsOpen).OverrideFailureMessage("the row clicked in the list did not bring the part up in the hand view").IsTrue();
        var rest = hand.Pivot.Basis;
        var middle = new Vector2(TestFrames.Width, TestFrames.Height) * Half;
        await Drag(runner, MouseButton.Left, middle, middle + new Vector2(TurnPixels, TurnPixels));
        AssertThat(hand.Pivot.Basis.IsEqualApprox(rest)).OverrideFailureMessage("a drag of the mouse did not turn the part in the hand view").IsFalse();
        var dragged = hand.Pivot.Basis;
        foreach (var key in new[] { Key.E, Key.Q, Key.Q })
        {
            var before = hand.Pivot.Basis;
            await HoldKey(runner, key);
            AssertThat(hand.Pivot.Basis.IsEqualApprox(before)).OverrideFailureMessage($"{key} did not roll the part").IsFalse();
        }

        AssertThat(hand.Pivot.Basis.IsEqualApprox(dragged)).IsFalse();
        runner.SimulateKeyPress(Key.Z);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hand.Pivot.Basis.IsEqualApprox(rest)).OverrideFailureMessage("Z did not bring the part back").IsTrue();
        await Drag(runner, MouseButton.Left, middle, middle + new Vector2(TurnPixels, TurnPixels));
        var turned = hand.Pivot.Basis;
        await PutDownHeldPart(runner);
        return turned;
    }

    private static async Task HoldKey(ISceneRunner runner, Key key)
    {
        var viewport = runner.Scene().GetViewport();
        viewport.PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        await runner.SimulateFrames(RollFrames);
        viewport.PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        await runner.SimulateFrames(1);
    }

    /// <summary>With the whole bench in view, presses on the part with <paramref name="unit"/> lying in the parts bin and pulls it up into the hand, the button still down. Returns where the part was.</summary>
    public static async Task<Vector2> LiftFromBin(ISceneRunner runner, UnitId unit, string body, bool large)
    {
        var bench = BenchOf(runner);
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(bench.BoxView.Cards[IndexInBin(bench, unit)], body)) ?? throw new InvalidOperationException("the part in the bin cannot be seen");
        await LiftCard(runner, from, large);
        return from;
    }

    /// <summary>The frame position over the slot point <paramref name="slot"/> as a part follows the pointer there (the desk when empty).</summary>
    public static Vector2 Over(ISceneRunner runner, string slot) => slot.Length == 0 ? OverTheDesk(runner) : OnSlotPlaneOver(runner, slot);

    /// <summary>Moves the pointer to <paramref name="at"/> with the button still down, as a hand does.</summary>
    public static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Takes the part out of the bin (with <paramref name="unit"/>) and drags it to the slot <paramref name="slot"/>, letting go there, in one go.</summary>
    public static async Task RefitFromBin(ISceneRunner runner, UnitId unit, string body, string slot, bool large)
    {
        await LiftFromBin(runner, unit, body, large);
        await MoveTo(runner, Over(runner, slot));
        await Release(runner);
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }
    }

    /// <summary>Presses Hand back on the ticket, as the player does, so that every line is judged afresh.</summary>
    public static async Task PressHandBack(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>A refusal the game words: the text on the message line is the reason of some refusal.</summary>
    public static bool ShowsARefusal(ISceneRunner runner)
    {
        var text = HudOf(runner).Message.Text.Text;
        return text.Length > 0 && Enum.GetValues<Refusal>().Any(refusal => refusal.Reason() == text);
    }

    /// <summary>What a part of the machine stands as: where it is in the world.</summary>
    public readonly record struct Stance(Basis Basis, Vector3 Position);

    /// <summary>Where every part of the machine stands now.</summary>
    public static Dictionary<Place, Stance> Stances(Bench bench)
    {
        var assembly = bench.Assembly;
        return assembly.Cards.Concat(assembly.Drives).Concat(assembly.FixedParts).Append(assembly.OnDesk).ToDictionary(seated => seated.Place, seated => new Stance(seated.Node.GlobalBasis, seated.Node.GlobalPosition));
    }

    // The meshes drawn for the part itself: the ones under its node that are visible and not under a part fitted in it (the disk in the cage, the card on the board).
    private static List<MeshInstance3D> OwnMeshes(Node3D node, IEnumerable<Node3D> all)
    {
        var meshes = Nodes.FindAll<MeshInstance3D>(node, "*", atLeast: 0).ToList();
        if (node is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        return [.. meshes.Where(mesh => mesh.IsVisibleInTree() && !all.Any(other => other != node && node.IsAncestorOf(other) && other.IsAncestorOf(mesh)))];
    }

    /// <summary>
    /// How much the meshes of the part at <paramref name="place"/> overlap those of every other part of the machine, in cubic metres: the sum of the volumes where the world box of one of its meshes
    /// meets the box of a mesh of another part, each box drawn in by the placing tolerance. A part drawn in the wrong place (half through the supply) overlaps more than it did at the job's start.
    /// </summary>
    public static double OverlapOf(Bench bench, Place place)
    {
        var assembly = bench.Assembly;
        var seated = assembly.Cards.Concat(assembly.Drives).Concat(assembly.FixedParts).Append(assembly.OnDesk).ToList();
        var all = seated.Select(part => part.Node).ToList();
        var mine = OwnMeshes(NodeAt(bench, place), all);
        var total = 0.0;
        foreach (var other in seated.Where(part => part.Place != place))
        {
            foreach (var theirs in OwnMeshes(other.Node, all))
            {
                foreach (var ours in mine)
                {
                    var meet = OwnBox(ours).Intersection(OwnBox(theirs));
                    var size = meet.Size - (Vector3.One * (Tolerances.Placed + Tolerances.Placed));
                    total += Math.Max(size.X, 0) * Math.Max(size.Y, 0) * Math.Max(size.Z, 0);
                }
            }
        }

        return total;
    }

    /// <summary>The mark the ticket now shows for the criterion that judges the parts held by screws.</summary>
    public static CriterionMark PartsSecureMark(ISceneRunner runner) => MarkOf(runner, CriterionCheck.CardSecure);
}
