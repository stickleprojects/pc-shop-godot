using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Support;

/// <summary>What the card suites share: taking the cover off, undoing the bracket screw with the screwdriver, and moving a card with the mouse.</summary>
public static class CardHelpers
{
    // Chosen, not derived: how far past the lift threshold a card is dragged up to be sure it lifts, in pixels.
    private const float PastThreshold = 10;

    // The name of the card model's body mesh, which carries its label.
    private const string BodyName = "vga_card";

    /// <summary>The name of the drive controller card model's body mesh.</summary>
    public const string ControllerBodyName = "drive_controller_card";

    /// <summary>The name of the empty hole a removed screw leaves on a card; the card model names it so, and tests find the hole by it.</summary>
    public const string HoleName = "ScrewHole";

    /// <summary>The screws taken out, then the cover pulled right off its rails and put in the background, as a test's setup (the cover's own drag is CoverTest's).</summary>
    public static async Task TakeCoverOff(ISceneRunner runner)
    {
        await TakeScrewsOut(runner);
        var view = BenchOf(runner).CoverControl;
        var travel = view.State.Travel;
        // a pull of more than the whole travel goes past the end of the rails and sets the cover aside
        if (BenchOf(runner).Shop.Machine.Chassis.DragCover(travel + travel) == CoverDragOutcome.SetAside)
        {
            view.Trip.SendToBackground();
        }

        await Wait.Until(runner, () => !view.Trip.Running, CoverTripTimeout, "the cover to reach the background");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// The cover fetched back from the background and slid back on, and every screw done up, set up through state as <see cref="TakeCoverOff"/> sets the case up:
    /// the reverse of it. The same through the mouse is <see cref="CoverHelpers.CloseCaseByHand"/>.
    /// </summary>
    public static async Task CloseCase(ISceneRunner runner)
    {
        var view = BenchOf(runner).CoverControl;
        if (view.Trip.CanFetch)
        {
            view.Trip.FetchBack();
            await CoverHelpers.AwaitTrip(runner);
        }

        BenchOf(runner).Shop.Machine.Chassis.DragCover(-view.State.Travel);
        foreach (var screw in Screws(runner))
        {
            var screwView = Nodes.ScrewViewOf(screw);
            screwView.State.Refit(ScrewState.MaxHoldSeconds);
            screwView.Apply();
        }

        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Takes the screwdriver or puts it back by clicking its button, the pointer having arrived there first, as a hand does.</summary>
    public static async Task ToggleScrewdriver(ISceneRunner runner)
    {
        var button = HudOf(runner).Toolbar.ScrewdriverButton;
        runner.SimulateMouseMove(button.GetGlobalRect().GetCenter());
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await Click(runner, button);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Presses the left button at <paramref name="at"/> after the pointer has arrived there, as a hand does.</summary>
    public static async Task PressAt(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    /// <summary>A click at <paramref name="at"/>: press and release, as lets go of a part still in the hand after a refused drop.</summary>
    public static async Task ClickAt(ISceneRunner runner, Vector2 at)
    {
        await PressAt(runner, at);
        await Release(runner);
    }

    /// <summary>Lets go of the left button.</summary>
    public static async Task Release(ISceneRunner runner)
    {
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Undoes the card's bracket screw with the screwdriver, a real hold, waits for it to land in the tray and puts the screwdriver back. The cover must be off.</summary>
    public static async Task UndoBracketScrew(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var view = bench.BracketScrew;
        var before = HudOf(runner).Tray.Tray.Count;
        await ToggleScrewdriver(runner);
        var at = await ShowPart(runner, view.Labelled) ?? throw new InvalidOperationException("no view of the case shows the bracket screw");
        await PressAt(runner, at);
        await Wait.Until(runner, () => view.State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "the bracket screw to come out");
        await Release(runner);
        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the bracket screw to land in the tray");
        await ToggleScrewdriver(runner);
    }

    /// <summary>A frame position where the eye sees the card model <paramref name="card"/> (its body), turning the case to show it, or null.</summary>
    public static Task<Vector2?> ShowCard(ISceneRunner runner, Node3D card) =>
        ShowPart(runner, Nodes.Find<Node3D>(card, Nodes.FindAll<Node3D>(card, ControllerBodyName, atLeast: 0).Count > 0 ? ControllerBodyName : BodyName));

    /// <summary>A frame position where the eye sees the drive controller card model <paramref name="card"/> (its body), turning the case to show it, or null.</summary>
    public static Task<Vector2?> ShowController(ISceneRunner runner, Node3D card) => ShowPart(runner, Nodes.Find<Node3D>(card, ControllerBodyName));

    /// <summary>The frame position of the case's slot point <paramref name="connector"/> now (the graphics card's by default).</summary>
    public static Vector2 SlotPoint(ISceneRunner runner, string connector = ChassisStates.CardConnector)
    {
        var slot = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, ModelNames.ToGodotName(connector));
        return CameraOf(runner).UnprojectPosition(slot.GlobalPosition);
    }

    /// <summary>
    /// The frame position where a card let go lands on the slots' plane right over the point <paramref name="point"/> of the case (a drive bay's, say): the card follows the
    /// pointer along the plane level with the card slots, so the point is taken at that level.
    /// </summary>
    public static Vector2 OnSlotPlaneOver(ISceneRunner runner, string point)
    {
        var level = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, ModelNames.ToGodotName(ChassisStates.CardConnector)).GlobalPosition.Y;
        var at = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, ModelNames.ToGodotName(point)).GlobalPosition;
        return CameraOf(runner).UnprojectPosition(new Vector3(at.X, level, at.Z));
    }

    /// <summary>A frame position right over where the case stands on the bench, at the level of the card slots: where a carried case lands when it is let go "at home".</summary>
    public static Vector2 OverTheDesk(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var level = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(ChassisStates.CardConnector)).GlobalPosition.Y;
        var at = bench.Turntable.GlobalPosition;
        return CameraOf(runner).UnprojectPosition(new Vector3(at.X, level, at.Z));
    }

    /// <summary>The frame position of the middle of the bin panel.</summary>
    public static Vector2 BinPoint(ISceneRunner runner) => HudOf(runner).Bin.GetGlobalRect().GetCenter();

    /// <summary>Presses on a card and drags it up past the lift threshold, leaving the button down (the card is then carried).</summary>
    public static async Task LiftCard(ISceneRunner runner, Vector2 from, bool largePart = false)
    {
        await PressAt(runner, from);
        runner.SimulateMouseMove(from + (Vector2.Up * ((float)(largePart ? CardLift.LargePartThreshold : CardLift.Threshold) + PastThreshold)));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Drags a card from <paramref name="from"/>, up past the lift threshold (the longer one of a large part, the board or the case, when <paramref name="largePart"/>), to <paramref name="to"/>, and lets go there.</summary>
    public static async Task DragCard(ISceneRunner runner, Vector2 from, Vector2 to, bool largePart = false)
    {
        await LiftCard(runner, from, largePart);
        runner.SimulateMouseMove(to);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await Release(runner);
    }

    /// <summary>Drags the card in the slot to the bin with the mouse (its screw must be out and the cover off, the power off).</summary>
    public static async Task BinTheSlotCard(ISceneRunner runner)
    {
        var from = await ShowCard(runner, BenchOf(runner).SlotCard) ?? throw new InvalidOperationException("no view of the case shows the card in the slot");
        await DragCard(runner, from, BinPoint(runner));
    }

    /// <summary>Takes the working card from stock (the Take button) and drags it from the rest spot to the slot's place.</summary>
    public static async Task FitBoughtCard(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        // the rest spot is out to the right of the case: the whole bench has to be in view to see it
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, BenchOf(runner).RestCard) ?? throw new InvalidOperationException("the resting card cannot be seen");
        await DragCard(runner, from, SlotPoint(runner));
        await ZoomInFully(runner);
    }

    /// <summary>Zooms out so the whole bench is in view (the parts box and the rest place are out to the right of the case), and lets go of the wheel.</summary>
    public static async Task ShowWholeBench(ISceneRunner runner)
    {
        await ZoomOutFully(runner);
        // the wheel presses are never let go by ZoomOutFully, and a wheel button left down changes the mask of every click after
        runner.SimulateMouseButtonRelease(MouseButton.WheelDown);
        await runner.AwaitInputProcessed();
    }

    /// <summary>The frame position of the middle of the parts box's inside, as the view is now: over the box, whatever lies in it.</summary>
    public static Vector2 BoxPoint(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        return CameraOf(runner).UnprojectPosition(bench.PartsBox.GlobalTransform * bench.BoxView.Inside.GetCenter());
    }

    /// <summary>With the whole bench in view, a frame position on the card lying in the parts box as part number <paramref name="index"/>.</summary>
    public static async Task<Vector2> BoxCardPoint(ISceneRunner runner, int index)
    {
        await ShowWholeBench(runner);
        var card = BenchOf(runner).BoxView.Cards[index];
        return await ShowCard(runner, card) ?? throw new InvalidOperationException($"no view shows card {index} in the parts box");
    }

    /// <summary>With the whole bench in view, drags the card in the slot into the parts box and lets it go there (its screw must be out and the cover off, the power off).</summary>
    public static async Task DragSlotCardToBox(ISceneRunner runner)
    {
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, BenchOf(runner).SlotCard) ?? throw new InvalidOperationException("no view of the case shows the card in the slot");
        await DragCard(runner, from, BoxPoint(runner));
    }

    /// <summary>
    /// Drags the card in the slot into the parts box as <see cref="DragSlotCardToBox"/> does, which opens the close view on it, and puts it down at once with Esc, so that a test that
    /// is not about the close view carries on with the bench as it was. The close view is shown to have opened, as the game's rule says.
    /// </summary>
    public static async Task DragSlotCardToBoxAndPutDown(ISceneRunner runner)
    {
        await DragSlotCardToBox(runner);
        await PutDownHeldPart(runner);
    }

    /// <summary>Puts down the part held in the close view with Esc, and fails if none is held.</summary>
    public static async Task PutDownHeldPart(ISceneRunner runner)
    {
        if (!HandViewOf(runner).IsOpen)
        {
            throw new InvalidOperationException("no part is held in the close view");
        }

        runner.SimulateKeyPress(Key.Escape);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// With the whole bench in view, drags part number <paramref name="index"/> of the parts box (the model whose body node is named <paramref name="body"/>) to <paramref name="to"/> and lets it go there.
    /// </summary>
    public static async Task DragBoxPartTo(ISceneRunner runner, int index, string body, Vector2 to, bool largePart = false)
    {
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(BenchOf(runner).BoxView.Cards[index], body)) ?? throw new InvalidOperationException("the part in the box cannot be seen");
        await DragCard(runner, from, to, largePart);
    }

    /// <summary>With the whole bench in view, drags part number <paramref name="index"/> out of the parts box to <paramref name="to"/> and lets it go there.</summary>
    public static async Task DragBoxCardTo(ISceneRunner runner, int index, Vector2 to)
    {
        var from = await BoxCardPoint(runner, index);
        await DragCard(runner, from, to);
    }

    // The wheel the other way, as many presses as ZoomOutFully makes, so the eye is back at the closest zoom.
    private static async Task ZoomInFully(ISceneRunner runner)
    {
        var limits = CameraOf(runner).View?.Limits ?? throw new InvalidOperationException("the camera has no view yet, so there are no zoom limits");
        for (var i = 0; i < BenchPoints.ZoomLimitPresses(limits); i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelUp);
            runner.SimulateMouseButtonRelease(MouseButton.WheelUp);
        }

        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Does up the bracket screw of a seated card with the screwdriver, a real hold on its empty hole, waits for the tray to give the screw up and puts the screwdriver back.</summary>
    public static async Task DoUpBracketScrew(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var before = HudOf(runner).Tray.Tray.Count;
        await ToggleScrewdriver(runner);
        var hole = Nodes.Find<Node3D>(bench.SlotCard, HoleName);
        var at = await ShowPart(runner, hole) ?? throw new InvalidOperationException("no view of the case shows the bracket screw's hole");
        await PressAt(runner, at);
        await Wait.Until(runner, () => !bench.BracketScrew.State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "the bracket screw to go back in");
        await Release(runner);
        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before - 1, TestTimings.Slack, "the tray to give the screw up");
        await ToggleScrewdriver(runner);
    }

    /// <summary>Swaps the dead card for a bought working one through the mouse, cover off (set up through state, as the other card suites do): screw out, card pulled and binned, a card taken, fitted and screwed. Stops short of powering on.</summary>
    public static async Task SwapCard(ISceneRunner runner)
    {
        await TakeCoverOff(runner);
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        await FitBoughtCard(runner);
        await DoUpBracketScrew(runner);
    }
}
