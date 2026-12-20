using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>AC6, AC7, AC7c, AC8, AC9 (R3, R4): the hover follows the tool in hand. The screwdriver outlines and names only screws, empty holes it can refit and the power switch; the hand names the rest, and never a screw.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ToolHoverTest
{
    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static bool Related(Node a, Node b) => a == b || a.IsAncestorOf(b) || b.IsAncestorOf(a);

    // Turns the case until the part is seen, puts the pointer on it and waits for the hover to settle.
    private static async Task HoverOn(ISceneRunner runner, Node3D part)
    {
        var at = await ShowPart(runner, part);
        AssertThat(at is not null).OverrideFailureMessage($"no view of the case shows {part.Name}").IsTrue();
        await MoveTo(runner, at!.Value);
    }

    private static void AssertOutlined(ISceneRunner runner, Node part, string label)
    {
        var picker = PickerOf(runner);
        AssertThat(picker.HoveredLabel).OverrideFailureMessage($"{label}: not named").IsEqual(label);
        AssertThat(picker.HoveredPart is not null && Related(picker.HoveredPart, part)).OverrideFailureMessage($"{label}: the wrong part is hovered").IsTrue();
        AssertThat(HudOf(runner).LabelVisible).IsTrue();
        AssertThat(HudOf(runner).LabelText.Text).IsEqual(label);
        AssertThat(Nodes.Find<Outlines>(runner, "Outlines").Highlighted is not null).OverrideFailureMessage($"{label}: no outline").IsTrue();
        var meshes = PartPicker.OwnMeshes(picker.HoveredPart!).ToList();
        AssertThat(meshes.Count).IsGreater(0);
        AssertThat(meshes.All(mesh => mesh.MaterialOverlay is not null)).OverrideFailureMessage($"{label}: not tinted").IsTrue();
    }

    private static void AssertNothingOutlined(ISceneRunner runner, string what)
    {
        AssertThat(PickerOf(runner).HoveredPart).OverrideFailureMessage($"{what}: a part is hovered").IsNull();
        AssertThat(PickerOf(runner).HoveredLabel).OverrideFailureMessage($"{what}: a name is set").IsNull();
        AssertThat(HudOf(runner).LabelVisible).OverrideFailureMessage($"{what}: the label shows").IsFalse();
        AssertThat(Nodes.Find<Outlines>(runner, "Outlines").Highlighted).OverrideFailureMessage($"{what}: an outline is drawn").IsNull();
        AssertThat(HudOf(runner).Bin.Highlighted).OverrideFailureMessage($"{what}: the bin is highlighted").IsFalse();
        AssertThat(Nodes.FindAll<MeshInstance3D>(runner.Scene(), "*", atLeast: 0).All(mesh => mesh.MaterialOverlay is null)).OverrideFailureMessage($"{what}: a mesh is tinted").IsTrue();
    }

    private static Node3D Named(ISceneRunner runner, string name) => Nodes.Find<Node3D>(runner, name);

    [TestCase]
    public async Task The_screwdriver_outlines_and_names_a_screw()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var screw = Screws(runner)[0];
        await HoverOn(runner, screw);
        AssertOutlined(runner, screw, "Screw");
    }

    [TestCase]
    public async Task The_screwdriver_outlines_and_names_an_empty_hole_it_can_refit()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeScrewsOut(runner);
        await ChooseScrewdriver(runner);
        AssertThat(HudOf(runner).Tray.Tray.Count).IsGreater(0);
        var hole = CaseHoles(runner)[0];
        await HoverOn(runner, hole);
        AssertOutlined(runner, hole, "Screw hole");
    }

    [TestCase]
    public async Task The_screwdriver_leaves_an_empty_hole_alone_when_no_screw_can_go_into_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeScrewsOut(runner);
        var tray = HudOf(runner).Tray.Tray;
        while (tray.TryTake())
        {
        }

        await ChooseScrewdriver(runner);
        var hole = CaseHoles(runner)[0];
        var at = await ShowPart(runner, hole);
        AssertThat(at is not null).IsTrue();
        await MoveTo(runner, at!.Value);
        AssertNothingOutlined(runner, "an empty hole with the tray emptied");
    }

    [TestCase]
    public async Task The_screwdriver_outlines_and_names_the_power_switch()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var rocker = Named(runner, PowerSwitch.PartName);
        await HoverOn(runner, rocker);
        AssertOutlined(runner, rocker, "Power switch");
    }

    [TestCase]
    public async Task The_screwdriver_ignores_the_cover_a_card_the_bin_and_the_dressing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);

        foreach (var name in new[] { "Cover", "bay_525_upper", "bay_525_lower", "front_vents", "psu_sticker", "keyboard_socket" })
        {
            var at = await ShowPart(runner, Named(runner, name));
            AssertThat(at is not null).OverrideFailureMessage($"no view shows {name}").IsTrue();
            await MoveTo(runner, at!.Value);
            AssertNothingOutlined(runner, name);
        }

        await MoveTo(runner, HudOf(runner).Bin.GetGlobalRect().GetCenter());
        AssertNothingOutlined(runner, "the bin");

        await TakeCoverOff(runner);
        var card = BenchOf(runner).SlotCard;
        var onCard = await ShowPart(runner, card);
        AssertThat(onCard is not null).IsTrue();
        await MoveTo(runner, onCard!.Value);
        AssertNothingOutlined(runner, "a card");
    }

    // The case opened and its card out, so that the parts inside show (the ISA slot).
    private static async Task OpenTheCase(ISceneRunner runner)
    {
        await StartAt.DeadCardBinned(runner);
    }

    // A frame position where the eye sees the part, turning the case to find it.
    private static async Task<Vector2> PointOn(ISceneRunner runner, DressingParts.Part part)
    {
        var node = Named(runner, part.Node);
        var at = await ShowPart(runner, node);
        AssertThat(at is not null).OverrideFailureMessage($"no view of the case shows {part.Node}").IsTrue();
        return at!.Value;
    }

    [TestCase]
    public async Task The_hand_outlines_and_names_every_dressing_part()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await OpenTheCase(runner);
        foreach (var part in DressingParts.All)
        {
            var at = await PointOn(runner, part);
            await MoveTo(runner, at);
            AssertOutlined(runner, Named(runner, part.Node), part.Label);
        }
    }

    [TestCase]
    public async Task The_screwdriver_ignores_every_dressing_part_the_hand_names_at_the_same_point()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await OpenTheCase(runner);
        foreach (var part in DressingParts.All)
        {
            var at = await PointOn(runner, part);
            // the hand first: the pointer is over this part, so a blank hover below is the screwdriver's doing
            await MoveTo(runner, at);
            AssertOutlined(runner, Named(runner, part.Node), part.Label);
            await ChooseScrewdriver(runner);
            await MoveTo(runner, at);
            AssertNothingOutlined(runner, part.Node);
            HudOf(runner).Toolbar.PutToolDown();
            await runner.SimulateFrames(TestFrames.SettleFrames);
        }
    }

    [TestCase]
    public void The_list_of_dressing_parts_holds_every_labelled_dressing_node_in_the_scene()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var found = bench.PickRoots
            .SelectMany(root => Nodes.FindAll<Node3D>(root, "*", atLeast: 0))
            .Where(node => ModelData.ParseLabel(ModelExtras.Of(node)).IsValid && Things.KindOf(node) == ThingKind.Dressing)
            .Select(node => node.Name.ToString())
            .Distinct()
            .OrderBy(name => name, System.StringComparer.Ordinal)
            .ToList();
        var listed = DressingParts.All.Select(part => part.Node).OrderBy(name => name, System.StringComparer.Ordinal).ToList();
        AssertThat(found).OverrideFailureMessage($"a labelled dressing part is missing from DressingParts, or listed but not in the scene: in the scene {string.Join('/', found)}; listed {string.Join('/', listed)}").IsEqual(listed);
    }

    [TestCase]
    public async Task The_hand_outlines_and_names_the_cover_the_switch_the_bin_and_a_card()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = Named(runner, "Cover");
        await HoverOn(runner, cover);
        AssertOutlined(runner, cover, "Cover");

        var rocker = Named(runner, PowerSwitch.PartName);
        await HoverOn(runner, rocker);
        AssertOutlined(runner, rocker, "Power switch");

        await MoveTo(runner, HudOf(runner).Bin.GetGlobalRect().GetCenter());
        AssertThat(HudOf(runner).Bin.Highlighted).IsTrue();
        AssertThat(HudOf(runner).LabelVisible).IsTrue();
        AssertThat(HudOf(runner).LabelText.Text).IsEqual("Bin");
        AssertThat(Nodes.Find<Outlines>(runner, "Outlines").Highlighted).IsNull();

        await MoveTo(runner, BenchPoints.EmptyBench);
        AssertThat(HudOf(runner).Bin.Highlighted).IsFalse();

        await TakeCoverOff(runner);
        await ChooseHand(runner);
        var card = BenchOf(runner).SlotCard;
        await HoverOn(runner, card);
        AssertOutlined(runner, card, "VGA card");
    }

    // A card put in the box is a model made on demand: the picker primes it again, and hovers only once that is over.
    private static async Task PutInBox(ISceneRunner runner, Card card)
    {
        BenchOf(runner).Shop.Box.Put(card);
        await Wait.Until(runner, () => PickerOf(runner).Primed, TestTimings.Slack, "the picker to prime the card in the box");
    }

    [TestCase]
    public async Task The_screwdriver_ignores_the_parts_box_and_a_card_lying_in_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        await ChooseScrewdriver(runner);
        await ShowWholeBench(runner);
        await HoverOn(runner, bench.PartsBox);
        AssertNothingOutlined(runner, "the parts box");

        await PutInBox(runner, Card.DeadVga);
        await HoverOn(runner, bench.BoxView.Cards[0]);
        AssertNothingOutlined(runner, "a card in the parts box");
    }

    [TestCase]
    public async Task The_hand_outlines_and_names_the_parts_box_a_card_in_it_and_the_card_on_the_rest_place()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        await ShowWholeBench(runner);
        await HoverOn(runner, bench.PartsBox);
        AssertOutlined(runner, bench.PartsBox, "Parts box");

        await PutInBox(runner, Card.DeadVga);
        await HoverOn(runner, bench.BoxView.Cards[0]);
        AssertOutlined(runner, bench.BoxView.Cards[0], "VGA card");
        AssertThat(Things.KindOf(bench.BoxView.Cards[0])).IsEqual(ThingKind.Card);

        bench.Shop.RestPlace.TryPlace(Card.WorkingVga);
        await HoverOn(runner, bench.RestCard);
        AssertOutlined(runner, bench.RestCard, "VGA card");
    }

    [TestCase]
    public async Task The_hand_names_the_dressing_parts()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        foreach (var (name, label) in new[] { ("bay_525_upper", "Blank 5.25-inch cover"), ("front_vents", "Front vents"), ("psu_sticker", "Rating sticker") })
        {
            var part = Named(runner, name);
            await HoverOn(runner, part);
            AssertOutlined(runner, part, label);
        }
    }

    [TestCase]
    public async Task The_hand_does_not_outline_or_name_a_case_screw_or_the_bracket_screw()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var screw = Screws(runner)[0];
        var at = await ShowPart(runner, screw);
        AssertThat(at is not null).IsTrue();
        await MoveTo(runner, at!.Value);
        AssertNothingOutlined(runner, "a case screw");

        await TakeCoverOff(runner);
        var bracket = BenchOf(runner).BracketScrew.Labelled;
        var onBracket = await ShowPart(runner, bracket);
        AssertThat(onBracket is not null).IsTrue();
        await MoveTo(runner, onBracket!.Value);
        AssertNothingOutlined(runner, "the bracket screw");
    }

    [TestCase]
    public async Task Putting_the_screwdriver_down_makes_the_hover_follow_the_hand_at_once()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var screw = Screws(runner)[0];
        await HoverOn(runner, screw);
        AssertOutlined(runner, screw, "Screw");
        HudOf(runner).Toolbar.PutToolDown();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertNothingOutlined(runner, "a screw after the tool is put down");
    }

    // every ThingKind is one the hover can end up asking about
    [TestCase]
    public void Every_kind_the_game_maps_a_node_to_is_a_known_kind()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var kinds = new List<ThingKind>
        {
            Things.KindOf(Screws(runner)[0]),
            Things.KindOf(CaseHoles(runner)[0]),
            Things.KindOf(Named(runner, "Cover")),
            Things.KindOf(BenchOf(runner).SlotCard),
            Things.KindOf(BenchOf(runner).BracketScrew.Screw),
            Things.KindOf(Named(runner, PowerSwitch.PartName)),
            Things.KindOf(Named(runner, "bay_525_lower")),
            Things.KindOf(BenchOf(runner).PartsBox),
        };
        AssertThat(kinds).ContainsExactly(ThingKind.Screw, ThingKind.ScrewHole, ThingKind.Cover, ThingKind.Card, ThingKind.Screw, ThingKind.PowerSwitch, ThingKind.Dressing, ThingKind.PartsBox);
    }
}
