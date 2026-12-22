using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Core.Audio;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Audio;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Tools;

namespace PcShop.Tests.Support;

/// <summary>What the bench tests share: finding the parts of the main scene, and driving the mouse.</summary>
public static class BenchHelpers
{
    /// <summary>
    /// The scene the bench tests load: the game's main scene with the job already accepted, so the case and the monitor are
    /// on the bench (the game itself starts at the ticket, <see cref="GameScene"/>).
    /// </summary>
    public const string MainScene = "res://Support/accepted_bench.tscn";

    /// <summary>The game's main scene as a player gets it: at the ticket, before the job is accepted.</summary>
    public const string GameScene = "res://scenes/main.tscn";

    /// <summary>How far, in pixels, a point must be from the tool bar's edge to count as clear of the bar.</summary>
    public const float ToolbarClearance = 8;

    /// <summary>The degrees in a full turn.</summary>
    public const float CircleDegrees = 360;

    /// <summary>The sides of the case a player turns it through to see all round: front, back and the two ends.</summary>
    public const int SidesOfCase = 4;

    /// <summary>The turn that brings the next side of the case into view.</summary>
    public const float SideTurnDegrees = CircleDegrees / SidesOfCase;

    // Half of the turn from one side to the next: the looks between the sides.
    private const float HalfASide = 0.5f;

    /// <summary>The vertices of one triangle in a mesh's face list.</summary>
    public const int VerticesPerTriangle = 3;

    /// <summary>
    /// The longest a cover trip is waited for: the eye easing out (<see cref="OrbitView.EaseSeconds"/>), the cover's
    /// <see cref="CoverSequence.TravelSeconds"/> of travel, and the eye easing back, plus the shared slack.
    /// </summary>
    public static readonly TimeSpan CoverTripTimeout =
        TestTimings.Beyond(OrbitView.EaseSeconds + CoverSequence.TravelSeconds + OrbitView.EaseSeconds);

    /// <summary>The scene's root, as the <see cref="Bench"/> it is.</summary>
    public static Bench BenchOf(ISceneRunner runner) => (Bench)runner.Scene();

    /// <summary>The scene's <c>Camera</c> node, as the <see cref="CameraRig"/> it is.</summary>
    public static CameraRig CameraOf(ISceneRunner runner) => Nodes.Find<CameraRig>(runner, "Camera");

    /// <summary>The scene's <c>PartPicker</c> node.</summary>
    public static PartPicker PickerOf(ISceneRunner runner) => Nodes.Find<PartPicker>(runner, "PartPicker");

    /// <summary>The scene's <c>HandView</c> node.</summary>
    public static HandView HandViewOf(ISceneRunner runner) => Nodes.Find<HandView>(runner, "HandView");

    /// <summary>The scene's <c>Hud</c> node.</summary>
    public static Hud HudOf(ISceneRunner runner) => Nodes.Find<Hud>(runner, "Hud");

    /// <summary>The world box of one mesh node (not its children).</summary>
    public static Aabb OwnBox(MeshInstance3D mesh) => mesh.GlobalTransform * mesh.GetAabb();

    /// <summary>The union of the world boxes of <paramref name="root"/> (when it is a mesh) and every mesh under it.</summary>
    public static Aabb MeshBox(Node root)
    {
        var first = true;
        var box = new Aabb();
        void Add(MeshInstance3D mesh)
        {
            box = first ? OwnBox(mesh) : box.Merge(OwnBox(mesh));
            first = false;
        }

        if (root is MeshInstance3D own)
        {
            Add(own);
        }

        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(root, "*", atLeast: 0))
        {
            Add(mesh);
        }

        return box;
    }

    /// <summary>Angle in degrees between where the camera looks and the direction to <paramref name="point"/>.</summary>
    public static double AngleToDegrees(Camera3D camera, Vector3 point)
    {
        var forward = -camera.GlobalBasis.Z;
        var toPoint = (point - camera.GlobalPosition).Normalized();
        return Mathf.RadToDeg(forward.AngleTo(toPoint));
    }

    /// <summary>How far, in degrees, the camera's view direction is from the middle of the case.</summary>
    public static double AngleToCase(ISceneRunner runner) =>
        AngleToDegrees(CameraOf(runner), MeshBox(BenchOf(runner).CaseBody).GetCenter());

    /// <summary>Presses <paramref name="button"/> at <paramref name="from"/>, moves to <paramref name="to"/> and lets go.</summary>
    public static async Task Drag(ISceneRunner runner, MouseButton button, Vector2 from, Vector2 to)
    {
        runner.SimulateMouseMove(from);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(button);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(to);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(button);
        await runner.AwaitInputProcessed();
    }

    /// <summary>Zooms right out, to the whole-bench limit, with the wheel (the way the player does).</summary>
    public static async Task ZoomOutFully(ISceneRunner runner)
    {
        var limits = CameraOf(runner).View?.Limits ?? throw new InvalidOperationException("the camera has no view yet, so there are no zoom limits");
        var presses = BenchPoints.ZoomLimitPresses(limits);
        for (var i = 0; i < presses; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        }

        // the wheel has no release of its own, and a wheel button left pressed stops the next left drag from turning the view
        runner.SimulateMouseButtonRelease(MouseButton.WheelDown);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Turns the case by about <paramref name="degrees"/> with a left drag, at the camera's own turn scale, that starts on empty bench (a press on the cover is the cover's), then lets the view settle.</summary>
    public static async Task TurnBy(ISceneRunner runner, float degrees)
    {
        var from = BenchPoints.EmptyBench;
        await Drag(runner, MouseButton.Left, from, from + new Vector2(degrees / (float)OrbitView.DegreesPerPixelTurn, 0));
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>The world positions of the centres of every triangle of the meshes at or under <paramref name="root"/>.</summary>
    public static List<Vector3> TriangleCentres(Node root)
    {
        var centres = new List<Vector3>();
        var meshes = new List<MeshInstance3D>();
        if (root is MeshInstance3D own)
        {
            meshes.Add(own);
        }

        meshes.AddRange(Nodes.FindAll<MeshInstance3D>(root, "*", atLeast: 0));

        foreach (var mesh in meshes)
        {
            var faces = mesh.Mesh.GetFaces();
            for (var i = 0; i + VerticesPerTriangle <= faces.Length; i += VerticesPerTriangle)
            {
                var sum = Vector3.Zero;
                for (var corner = 0; corner < VerticesPerTriangle; corner++)
                {
                    sum += faces[i + corner];
                }

                centres.Add(mesh.GlobalTransform * (sum / VerticesPerTriangle));
            }
        }

        return centres;
    }

    /// <summary>
    /// Accepts the job the way a player does, by clicking Accept on the ticket, and waits (on the condition, never a fixed time) until the
    /// job is accepted and the view has finished its move in to the start view.
    /// </summary>
    /// <param name="runner">The scene runner of the game's main scene, at the ticket.</param>
    /// <returns>The task that ends once the view has settled.</returns>
    public static async Task AcceptJob(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Ticket.Accept);
        await FinishMoveIn(runner);
    }

    /// <summary>
    /// Accepts the job by clicking Accept with the camera's own frame step paused, then lets the move in get under way and pauses it
    /// again: it returns with the machine on the bench and the view part way through its move, held there until
    /// <see cref="FinishMoveIn"/>. The move cannot run out between the click and what the test looks at.
    /// </summary>
    /// <param name="runner">The scene runner of the game's main scene, at the ticket.</param>
    /// <returns>The task that ends once the view is part way in.</returns>
    public static async Task AcceptJobMidMove(ISceneRunner runner)
    {
        var camera = CameraOf(runner);
        var view = camera.View ?? throw new InvalidOperationException("the camera has no view yet");
        camera.SetProcess(false);
        await Click(runner, HudOf(runner).Ticket.Accept);
        if (!view.IsMoving)
        {
            throw new InvalidOperationException("accepting the job did not start the move in");
        }

        var from = view.Distance;
        camera.SetProcess(true);
        await Wait.Until(runner, () => view.Distance < from, TestTimings.Beyond(OrbitView.MoveInSeconds), "the move in to get under way");
        camera.SetProcess(false);
        if (!view.IsMoving)
        {
            throw new InvalidOperationException("the move in was over before it could be held part way");
        }
    }

    /// <summary>Lets the camera run again and waits until the job is accepted and the view has finished moving in.</summary>
    /// <param name="runner">The scene runner whose camera is held or running.</param>
    /// <returns>The task that ends once the view has settled.</returns>
    public static async Task FinishMoveIn(ISceneRunner runner)
    {
        CameraOf(runner).SetProcess(true);
        var view = CameraOf(runner).View!;
        var bench = BenchOf(runner);
        await Wait.Until(runner, () => bench.Shop.Job.State != JobState.Offered && !view.IsMoving, TestTimings.Beyond(OrbitView.MoveInSeconds), "the job to be accepted and the view to move in");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>The view the move in ends at: today's start view, which a new <see cref="OrbitView"/> has.</summary>
    /// <param name="runner">The scene runner whose camera's limits are used.</param>
    /// <returns>A view at the start.</returns>
    public static OrbitView StartViewOf(ISceneRunner runner) => new(CameraOf(runner).View!.Limits);

    /// <summary>The mark the ticket shows beside the criterion with <paramref name="check"/>.</summary>
    /// <param name="runner">The scene runner of the bench.</param>
    /// <param name="check">The check of one of the job's criteria.</param>
    /// <returns>The mark now on the ticket.</returns>
    public static CriterionMark MarkOf(ISceneRunner runner, CriterionCheck check)
    {
        var criteria = BenchOf(runner).Shop.Job.Criteria;
        var index = criteria.ToList().FindIndex(criterion => criterion.Check == check);
        return index < 0
            ? throw new InvalidOperationException($"the job has no criterion with the check {check}")
            : HudOf(runner).Ticket.Marks[index].Mark;
    }

    /// <summary>Clicks the middle of <paramref name="control"/> with the left button.</summary>
    public static async Task Click(ISceneRunner runner, Control control)
    {
        runner.SetMousePosition(control.GetGlobalRect().GetCenter());
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    /// <summary>A frame position (outside the tool bar, the ticket and the bin's list, so a click there never presses Hand back) where the eye sees <paramref name="part"/> now, or null.</summary>
    public static Vector2? PointOn(ISceneRunner runner, Node3D part)
    {
        var camera = CameraOf(runner);
        var picker = PickerOf(runner);
        var bar = HudOf(runner).Toolbar.GetGlobalRect().Grow(ToolbarClearance);
        var ticket = HudOf(runner).Ticket.GetGlobalRect().Grow(ToolbarClearance);
        var binList = HudOf(runner).BinList is { Visible: true } list ? list.GetGlobalRect().Grow(ToolbarClearance) : default;
        foreach (var centre in TriangleCentres(part))
        {
            var at = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && at.X > 0 && at.Y > 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height
                && !bar.HasPoint(at) && !ticket.HasPoint(at) && !binList.HasPoint(at) && NamesPart(picker, at, part))
            {
                return at;
            }
        }

        return null;
    }

    // A part fitted in another part's slot (the disk in the cage) is below it in the tree but is not it: it has a model of its own.
    private static bool NamesPart(PartPicker picker, Vector2 at, Node3D part) =>
        picker.PickAt(at, out _) is { } found && (found == part || (part.IsAncestorOf(found) && ModelOf(found) == ModelOf(part)));

    private static Node? ModelOf(Node node)
    {
        for (var up = node; up is not null; up = up.GetParent())
        {
            if (!string.IsNullOrEmpty(up.SceneFilePath))
            {
                return up;
            }
        }

        return null;
    }

    /// <summary>The screws, in the order of their points.</summary>
    public static List<Node3D> Screws(ISceneRunner runner) =>
        Nodes.InGroup<Node3D>(runner.Scene(), Bench.ScrewGroup, atLeast: 0).ToList();

    /// <summary>The empty-hole markers of the case's own screws (the cover's), not the card's bracket screw's.</summary>
    /// <param name="runner">The scene runner whose bench the holes are on.</param>
    /// <returns>The holes, in the order of their screws' points.</returns>
    public static List<Node3D> CaseHoles(ISceneRunner runner) =>
        Nodes.InGroup<Node3D>(runner.Scene(), ScrewView.HoleGroup, atLeast: 0).Where(h => Nodes.ScrewViewOfHole(h).Screw.IsInGroup(Bench.ScrewGroup)).ToList();

    /// <summary>
    /// Turns the case until <paramref name="screw"/> can be seen and returns where; the screw's own
    /// screen position, or null when no turn shows it.
    /// </summary>
    public static Task<Vector2?> ShowScrew(ISceneRunner runner, Node3D screw) => ShowPart(runner, screw);

    /// <summary>Turns the case until <paramref name="part"/> can be seen and returns a frame position on it, or null when no turn shows it.</summary>
    /// <param name="runner">The scene runner whose case is turned.</param>
    /// <param name="part">The part's node, as the picker names it.</param>
    /// <returns>A point the eye sees the part at.</returns>
    public static async Task<Vector2?> ShowPart(ISceneRunner runner, Node3D part)
    {
        // the starting view and a look after each turn all the way round the case; then the same again from half way between those, for a part whose one
        // quarter view a panel of the HUD covers (a low hint level's parts bin covered a screw hole's), as a player turns the case to any angle
        var looks = SidesOfCase + 1;
        foreach (var offset in new[] { 0f, SideTurnDegrees * HalfASide })
        {
            if (offset != 0)
            {
                await TurnBy(runner, offset);
            }

            for (var turn = 0; turn < looks; turn++)
            {
                if (PointOn(runner, part) is { } at)
                {
                    return at;
                }

                await TurnBy(runner, SideTurnDegrees);
            }
        }

        return null;
    }

    /// <summary>
    /// Clicks the case's power switch with no tool in hand, as a player does: turns the case until the rocker shows, then presses and
    /// lets go on it.
    /// </summary>
    /// <param name="runner">The scene runner whose bench the switch is on.</param>
    /// <returns>The task that ends once the click has been handled.</returns>
    public static async Task ClickPowerSwitch(ISceneRunner runner)
    {
        var rocker = Nodes.Find<Node3D>(BenchOf(runner).CaseBody, PowerSwitch.PartName);
        var at = await ShowPart(runner, rocker) ?? throw new InvalidOperationException("no view of the case shows the power switch");
        await Drag(runner, MouseButton.Left, at, at);
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>
    /// Puts the working card in the machine's slot, through the chassis and Core (a card can be fitted by hand only from M5): the screw out, the dead card
    /// pulled, the working one seated and screwed. Nothing is left drawn differently.
    /// </summary>
    /// <param name="runner">The scene runner of the accepted bench, with its power off.</param>
    /// <returns>The task that ends once the card is in.</returns>
    public static async Task FitWorkingCard(ISceneRunner runner)
    {
        await ChassisStates.PullSlotCard(runner);
        ChassisStates.SeatWorkingCard(BenchOf(runner).Shop.Machine);
        await StartAt.BracketScrewIn(runner);
    }

    /// <summary>
    /// Passes the machine's whole start-up delay to it at once, so a test that is not about the delay does not wait for it: the power-on checks run now
    /// (a machine that is off, or whose checks have run, ignores it). Tests of the delay itself wait for the real time instead.
    /// </summary>
    /// <param name="machine">The machine on the bench, switched on.</param>
    public static void FinishStartUp(Machine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        machine.Advance(machine.Chassis.Motherboard!.StartUpSeconds);
    }

    /// <summary>
    /// Waits, on the real clock, for the machine's start-up delay to pass and its power-on checks to run (the machine must be switched on).
    /// </summary>
    /// <param name="runner">The scene runner of the bench.</param>
    /// <returns>The task that ends once the checks have run.</returns>
    public static async Task WaitForChecks(ISceneRunner runner)
    {
        var machine = BenchOf(runner).Shop.Machine;
        await Wait.Until(runner, () => !machine.IsStartingUp, TestTimings.Beyond(machine.Chassis.Motherboard!.StartUpSeconds), "the start-up delay to pass and the checks to run");
    }

    /// <summary>Passes the start-up delay to the bench's machine (see <see cref="FinishStartUp(Machine)"/>).</summary>
    /// <param name="runner">The scene runner of the bench.</param>
    public static void FinishStartUp(ISceneRunner runner) => FinishStartUp(BenchOf(runner).Shop.Machine);

    /// <summary>The tones of the stream the sound player last played, as <see cref="ToneEnvelope"/> measures them.</summary>
    /// <param name="sound">The sound player, which has played a beep code.</param>
    /// <returns>The tones in order, with their lengths in seconds.</returns>
    public static IReadOnlyList<ToneRun> TonesPlayed(SoundPlayer sound)
    {
        var stream = sound.LastStream as AudioStreamWav ?? throw new InvalidOperationException("the last sound played is not a beep stream");
        return ToneEnvelope.Measure(SoundPlayer.SamplesOf(stream), stream.MixRate);
    }

    /// <summary>What the tones of a beep code must be, in seconds, from the data's pattern and lengths.</summary>
    /// <param name="data">The shop data the game ran on.</param>
    /// <param name="kind">The beep code.</param>
    /// <returns>One length per tone, in the order they sound.</returns>
    public static double[] ToneSeconds(ShopData data, BeepKind kind) =>
        data.Beeps.PatternFor(kind)
            .Select(symbol => (symbol == BeepCode.LongSymbol ? data.Beeps.Timings.LongMs : data.Beeps.Timings.ShortMs) / FrameStats.MillisPerSecond)
            .ToArray();

    /// <summary>
    /// Lets one full hold's time pass, for a test that holds a button where nothing is to be seen to happen (so there
    /// is no event to wait for): the time is the game's own hold setting, and the wait ends in <see cref="Wait.Until"/>.
    /// </summary>
    /// <param name="runner">The scene runner whose scene is left to run.</param>
    /// <param name="what">What the time is for, named should the wait fail.</param>
    /// <returns>The task that ends once the hold's time has passed.</returns>
    public static async Task PassHold(ISceneRunner runner, string what)
    {
        var seconds = Bench.HoldSeconds();
        await Wait.ForGameSeconds(runner, seconds, what);
    }

    /// <summary>
    /// Takes every screw out and waits for them all to land in the tray: each is held for the longest hold the
    /// game allows, as a full hold with the screwdriver would (ScrewsTest holds them for real).
    /// </summary>
    /// <param name="runner">The scene runner whose bench the screws are on.</param>
    /// <returns>The task that ends once the tray holds every screw.</returns>
    public static async Task TakeScrewsOut(ISceneRunner runner)
    {
        // a scene just loaded draws its first frames slowly (every shader compiles, seconds on a software renderer with no shader cache), so they are
        // let pass by count first: the timed wait below would else give up inside one of them
        await runner.SimulateFrames(TestFrames.LoadFrames);
        foreach (var screw in Screws(runner))
        {
            var view = Nodes.ScrewViewOf(screw);
            view.State.Hold(ScrewState.MaxHoldSeconds);
            view.Apply();
        }

        // each screw falls into the tray, and the count goes up as it lands
        var screws = Screws(runner).Count;
        await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == screws, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "every screw to land in the tray");
    }

    /// <summary>Chooses the screwdriver by clicking its button.</summary>
    public static async Task ChooseScrewdriver(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Toolbar.ScrewdriverButton);
    }

    /// <summary>Chooses the empty hand by clicking its button.</summary>
    public static async Task ChooseHand(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Toolbar.HandButton);
    }

    /// <summary>Chooses the Cable tool by clicking its button (change 0038).</summary>
    public static async Task ChooseCable(ISceneRunner runner)
    {
        await Click(runner, HudOf(runner).Toolbar.CableButton);
    }
}
