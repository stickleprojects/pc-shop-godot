using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>AC13, AC8 (R10): each listed part of the closed case that the tool in hand works on is highlighted and named while the pointer is over it, and both go when it leaves, with the hand, with the screwdriver, and after the Esc menu has been opened and closed.</summary>
[TestSuite]
[RequireGodotRuntime]
public class HoverTest
{
    // Turned right round, the bay that faced the eye faces away.
    private const float AboutFaceDegrees = 180;

    private static readonly Vector2 EmptyBench = BenchPoints.EmptyBench;

    // What hovering the parts box names (the box's own label in the model, not its lettering).
    private const string BoxLabel = "Parts box";

    // The listed parts of the closed case: the node's name in the scene, and the name the game shows.
    private static readonly (string Node, string Label)[] CaseParts =
    {
        ("bay_525_upper", "Blank 5.25-inch cover"),
        ("bay_525_lower", "Blank 5.25-inch cover"),
        ("power_led", "Power LED"),
        ("hard_disk_led", "Hard disk LED"),
        ("key_lock", "Key lock"),
        ("power_switch", "Power switch"),
        ("reset_button", "Reset button"),
        ("turbo_button", "Turbo button"),
        ("front_vents", "Front vents"),
        ("psu_vents", "Power supply vents"),
        ("psu_sticker", "Rating sticker"),
        ("keyboard_socket", "Keyboard socket"),
        ("slot_covers", "Expansion slot covers"),
        ("card_connectors", "Card bracket connectors"),
    };

    // What the tool in hand names: with the hand, the case's labelled parts and the cover (no screw); with the screwdriver, the screws and the power switch only.
    private static List<(Node Part, string Label)> ListedParts(ISceneRunner runner, Tool tool)
    {
        var parts = CaseParts.Select(p => (Nodes.Find<Node>(runner, p.Node), p.Label)).ToList();
        parts.Add((Nodes.Find<Node>(runner, "Cover"), "Cover"));
        foreach (var screw in Nodes.InGroup<Node>(runner.Scene(), Bench.ScrewGroup, atLeast: 0))
        {
            parts.Add((screw, "Screw"));
        }

        return parts.Where(p => ToolUse.Hovers(tool, Things.KindOf(p.Item1), ready: true)).ToList();
    }

    private static bool Related(Node a, Node b) => a == b || a.IsAncestorOf(b) || b.IsAncestorOf(a);

    private static bool UnderToolbar(ISceneRunner runner, Vector2 at) =>
        Nodes.Find<Control>(runner, "Toolbar").GetGlobalRect().Grow(ToolbarClearance).HasPoint(at);

    // A frame position where the eye sees the part, at the view as it is now; null when none.
    private static Vector2? FindPoint(ISceneRunner runner, Node part)
    {
        var camera = CameraOf(runner);
        var picker = PickerOf(runner);
        foreach (var centre in TriangleCentres(part))
        {
            if (camera.IsPositionBehind(centre))
            {
                continue;
            }

            var at = camera.UnprojectPosition(centre);
            if (at.X < 0 || at.Y < 0 || at.X >= TestFrames.Width || at.Y >= TestFrames.Height || UnderToolbar(runner, at))
            {
                continue;
            }

            var found = picker.PickAt(at, out _);
            if (found is not null && Related(found, part))
            {
                return at;
            }
        }

        return null;
    }

    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static void AssertHovered(ISceneRunner runner, Node part, string label)
    {
        var picker = PickerOf(runner);
        var hud = HudOf(runner);
        AssertThat(picker.HoveredLabel).OverrideFailureMessage($"{label}: no hover").IsEqual(label);
        AssertThat(picker.HoveredPart is not null && Related(picker.HoveredPart, part)).OverrideFailureMessage($"{label}: the wrong part is hovered").IsTrue();
        AssertThat(hud.LabelVisible).OverrideFailureMessage($"{label}: label hidden").IsTrue();
        AssertThat(hud.LabelText.Text).IsEqual(label);
        var meshes = part is MeshInstance3D own ? new List<MeshInstance3D> { own } : new List<MeshInstance3D>();
        meshes.AddRange(Nodes.FindAll<MeshInstance3D>(part, "*", atLeast: 0));
        AssertThat(meshes.Count).IsGreater(0);
        foreach (var mesh in meshes)
        {
            AssertThat(mesh.MaterialOverlay is not null).OverrideFailureMessage($"{label}: not highlighted").IsTrue();
        }

        AssertThat(Nodes.Find<Outlines>(runner, "Outlines").Highlighted is not null).IsTrue();
    }

    private static void AssertNothingHovered(ISceneRunner runner)
    {
        AssertThat(PickerOf(runner).HoveredPart).IsNull();
        AssertThat(PickerOf(runner).HoveredLabel).IsNull();
        AssertThat(HudOf(runner).LabelVisible).IsFalse();
        AssertThat(Nodes.Find<Outlines>(runner, "Outlines").Highlighted).IsNull();
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(runner.Scene(), "*", atLeast: 0))
        {
            AssertThat(mesh.MaterialOverlay).IsNull();
        }
    }

    // Moves the pointer over every listed part (turning the case to its face when needed), checking
    // the highlight and name, then off it, checking both are gone.
    private static async Task HoverEveryPart(ISceneRunner runner, Tool tool)
    {
        var listed = ListedParts(runner, tool);
        AssertThat(listed.Count).IsGreater(1);
        foreach (var (part, label) in listed)
        {
            Vector2? at = null;
            for (var turn = 0; turn < SidesOfCase && at is null; turn++)
            {
                at = FindPoint(runner, part);
                if (at is null)
                {
                    await TurnBy(runner, SideTurnDegrees);
                }
            }

            AssertThat(at is not null).OverrideFailureMessage($"{label} ({part.Name}) is not under the pointer from any side").IsTrue();
            await MoveTo(runner, at!.Value);
            AssertHovered(runner, part, label);

            await MoveTo(runner, EmptyBench);
            AssertNothingHovered(runner);
        }
    }

    [TestCase]
    public async Task With_the_hand_every_listed_part_but_the_screws_is_highlighted_and_named_while_hovered()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await HoverEveryPart(runner, Tool.Hand);
    }

    [TestCase]
    public async Task With_the_screwdriver_only_the_screws_and_the_power_switch_are_highlighted_and_named_while_hovered()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await Click(runner, HudOf(runner).Toolbar.ScrewdriverButton);
        AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(Tool.Screwdriver);
        await HoverEveryPart(runner, Tool.Screwdriver);
    }

    [TestCase]
    public async Task After_the_menu_is_opened_and_closed_the_hover_works_without_other_input()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var tree = runner.Scene().GetTree();
        try
        {
            await runner.SimulateFrames(TestFrames.CaptureFrames);
            var part = Nodes.Find<Node>(runner, "bay_525_upper");
            var at = FindPoint(runner, part);
            AssertThat(at is not null).IsTrue();
            await MoveTo(runner, at!.Value);
            AssertHovered(runner, part, "Blank 5.25-inch cover");

            // While the menu is open the hover is cleared; closing it brings it back with the pointer still.
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(TestFrames.SettleFrames);
            AssertNothingHovered(runner);
            runner.SimulateKeyPress(Key.Escape);
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(TestFrames.SettleFrames);
            AssertHovered(runner, part, "Blank 5.25-inch cover");

            await HoverEveryPart(runner, Tool.Hand);
        }
        finally
        {
            tree.Paused = false;
        }
    }

    [TestCase]
    public async Task The_hover_follows_the_part_when_the_view_turns_under_a_still_pointer()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var part = Nodes.Find<Node>(runner, "bay_525_upper");
        await MoveTo(runner, FindPoint(runner, part)!.Value);
        AssertThat(PickerOf(runner).HoveredLabel).IsEqual("Blank 5.25-inch cover");
        await TurnBy(runner, AboutFaceDegrees);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        // the pointer has not moved since the drag, but the case has: it is not over the bay any more
        AssertThat(PickerOf(runner).HoveredPart is not null && Related(PickerOf(runner).HoveredPart!, part)).IsFalse();
    }

    [TestCase]
    public void The_label_font_is_tall_enough_to_read()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var text = HudOf(runner).LabelText;
        var font = text.GetThemeFont("font");
        var size = text.GetThemeFontSize("font_size");
        AssertThat(font.GetAscent(size) + font.GetDescent(size)).IsGreaterEqual(Tolerances.MinGlyphHeight);
        AssertThat(font.GetStringSize("H", HorizontalAlignment.Left, -1, size).Y).IsGreaterEqual(Tolerances.MinGlyphHeight);
    }

    [TestCase]
    public async Task Over_the_tool_bar_nothing_is_hovered()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await MoveTo(runner, Nodes.Find<Control>(runner, "Toolbar").GetGlobalRect().GetCenter());
        AssertNothingHovered(runner);
    }

    // A frame position where the eye sees the parts box and no panel is in the way, at the view as it is now; null when none.
    private static Vector2? ClearPointOn(ISceneRunner runner, Node part)
    {
        var camera = CameraOf(runner);
        var panels = Nodes.FindAll<PanelContainer>(HudOf(runner), "*", atLeast: 0).Where(p => p.IsVisibleInTree()).ToList();
        foreach (var centre in TriangleCentres(part))
        {
            var at = camera.UnprojectPosition(centre);
            if (!camera.IsPositionBehind(centre) && at.X >= 0 && at.Y >= 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height
                && !panels.Any(panel => panel.GetGlobalRect().Grow(ToolbarClearance).HasPoint(at))
                && PickerOf(runner).PickAt(at, out _) is { } found && Related(found, part))
            {
                return at;
            }
        }

        return null;
    }

    // The pointer over the parts box names it "Parts box" and highlights it, and off it both go.
    private static async Task AssertBoxIsNamed(ISceneRunner runner, string when)
    {
        var box = BenchOf(runner).PartsBox;
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker's load frames to end");
        var at = ClearPointOn(runner, box);
        AssertThat(at is not null).OverrideFailureMessage($"{when}: no point of the parts box can be hovered").IsTrue();
        await MoveTo(runner, at!.Value);
        AssertHovered(runner, box, BoxLabel);
        await MoveTo(runner, EmptyBench);
        AssertNothingHovered(runner);
    }

    [TestCase]
    public async Task The_parts_box_is_named_before_the_job_is_accepted_during_the_move_in_and_after_it()
    {
        using var runner = SceneRunners.Load(GameScene);
        await AssertBoxIsNamed(runner, "before the job is accepted");

        await AcceptJobMidMove(runner);
        AssertThat(CameraOf(runner).View!.IsMoving).IsTrue();
        await AssertBoxIsNamed(runner, "during the move in");
        AssertThat(CameraOf(runner).View!.IsMoving).OverrideFailureMessage("the move ended while the box was looked at").IsTrue();

        await FinishMoveIn(runner);
        await AssertBoxIsNamed(runner, "after the move in");
    }

    // The frame position of the middle of the lettering's plate on the box's front, as the view is now.
    private static Vector2 LetteringPoint(ISceneRunner runner)
    {
        var lettering = Nodes.Find<MeshInstance3D>(BenchOf(runner).PartsBox, PartsLettering.MeshName);
        var plate = OwnBox(lettering);
        // the face towards the eye is the one on the camera's side of the plate
        var camera = CameraOf(runner);
        var front = camera.GlobalPosition.Z > plate.GetCenter().Z ? plate.End.Z : plate.Position.Z;
        return camera.UnprojectPosition(new Vector3(plate.GetCenter().X, plate.GetCenter().Y, front));
    }

    // The pointer on the lettering itself, not on the wall behind it, names the box.
    private static async Task AssertLetteringNamesTheBox(ISceneRunner runner, string when)
    {
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker's load frames to end");
        var lettering = Nodes.Find<MeshInstance3D>(BenchOf(runner).PartsBox, PartsLettering.MeshName);
        var at = LetteringPoint(runner);
        var inFrame = at.X >= 0 && at.Y >= 0 && at.X < TestFrames.Width && at.Y < TestFrames.Height;
        AssertThat(inFrame).OverrideFailureMessage($"{when}: the lettering at {at} is not in the picture").IsTrue();
        // the point is on the plate's own face, and the plate stands proud of the wall, so the eye's ray meets the lettering before the wall
        var plate = OwnBox(lettering);
        var wall = OwnBox(Nodes.Find<MeshInstance3D>(BenchOf(runner).PartsBox, "parts_box"));
        var eyeIsInFront = CameraOf(runner).GlobalPosition.Z > plate.GetCenter().Z;
        AssertThat(eyeIsInFront ? plate.End.Z > wall.End.Z : plate.Position.Z < wall.Position.Z).OverrideFailureMessage($"{when}: the lettering does not stand proud of the box's wall").IsTrue();
        await MoveTo(runner, at);
        AssertHovered(runner, BenchOf(runner).PartsBox, BoxLabel);
        await MoveTo(runner, EmptyBench);
        AssertNothingHovered(runner);
    }

    [TestCase]
    public async Task The_parts_boxs_lettering_names_the_box_before_the_job_part_way_through_the_move_in_and_after_it_zoomed_back_out()
    {
        using var runner = SceneRunners.Load(GameScene);
        await AssertLetteringNamesTheBox(runner, "before the job is accepted");

        await AcceptJobMidMove(runner);
        AssertThat(CameraOf(runner).View!.IsMoving).IsTrue();
        await AssertLetteringNamesTheBox(runner, "during the move in");
        AssertThat(CameraOf(runner).View!.IsMoving).OverrideFailureMessage("the move ended while the lettering was looked at").IsTrue();

        await FinishMoveIn(runner);
        await ZoomOutFully(runner);
        runner.SimulateMouseButtonRelease(MouseButton.WheelDown);
        await runner.AwaitInputProcessed();
        await AssertLetteringNamesTheBox(runner, "after the move in, zoomed back out");
    }
}
