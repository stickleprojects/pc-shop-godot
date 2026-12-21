using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// 0017 (R1 to R5, R14, R15): with the cover off, the power supply, its fan and the hard disk are in the case, named on hover and look-only;
/// the card, its slot and its screw still show and can be picked; a card swapped by hand gives today's start-up text; and nothing the player sees
/// gives the fault away.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class InsidePartsTest
{
    // The new parts: node and the name the game shows. Written out here, not read from the model.
    private static readonly (string Node, string Label)[] Inside =
    {
        ("power_supply", "Power supply"),
        ("power_supply_fan", "Power supply fan"),
        ("drive_cage", "Drive cage"),
        ("hard_disk", "Hard disk"),
        ("cpu", "CPU"),
        ("memory", "Memory module"),
        ("floppy_drive", "Floppy drive"),
        ("drive_controller_card", "Drive controller card"),
    };

    // The board's ISA slots that the first job leaves empty (the job fills the first and the third).
    private static readonly string[] EmptyIsaSlots = ["slot.isa.2", "slot.isa.4", "slot.isa.5", "slot.isa.6"];

    // Chosen, not derived: how far up, in pixels, a part is dragged: well past the lift threshold.
    private const float DragUp = 80;

    // Chosen, not derived: the words the player must never read (the fault's id and its giveaways), in lower case.
    private static readonly string[] Giveaways = { "dead", "burnt", "fault code" };

    private static async Task MoveTo(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    private static Node3D Named(ISceneRunner runner, string name) => Nodes.Find<Node3D>(runner, name);

    private static bool Related(Node a, Node b) => a == b || a.IsAncestorOf(b) || b.IsAncestorOf(a);

    [TestCase]
    public async Task With_the_cover_off_the_power_supply_its_fan_and_the_hard_disk_are_visible_meshes_of_the_case()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var body = BenchOf(runner).CaseBody;
        await TakeCoverOff(runner);
        foreach (var (node, _) in Inside)
        {
            var mesh = Nodes.Find<MeshInstance3D>(runner, node);
            AssertThat(body.IsAncestorOf(mesh)).OverrideFailureMessage($"{node} is not part of the case").IsTrue();
            AssertThat(mesh.IsVisibleInTree()).OverrideFailureMessage($"{node} is hidden").IsTrue();
            AssertThat(mesh.Mesh is not null && mesh.GetAabb().Size.Length() > 0).OverrideFailureMessage($"{node} has no mesh").IsTrue();
            AssertThat(await ShowPart(runner, mesh) is not null).OverrideFailureMessage($"no view of the case shows {node}").IsTrue();
        }

        AssertThat(Named(runner, "power_supply").IsAncestorOf(Named(runner, "power_supply_fan"))).OverrideFailureMessage("the fan is not the power supply's child").IsTrue();
    }

    // The fan is on the power supply's right side face, behind a round opening in the cover's right wall (plan amendment, 16 Dec 2026): with the
    // cover on, some turned view of the case lets the picker through the hole to the fan, and hovering it names it. It is still look-only.
    // The coiled mains cable is on the stage, shown once it is out of the machine: it is not part of the case, and turning the case leaves it exactly where it
    // was.
    [TestCase]
    public async Task The_loose_cable_is_not_the_cases_and_stays_put_when_the_case_turns()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        bench.Shop.Machine.PowerSupply!.Unplug();
        var cable = bench.PowerCable;
        AssertThat(bench.CaseBody.IsAncestorOf(cable) || bench.Turntable.IsAncestorOf(cable)).OverrideFailureMessage("the cable is a child of the case").IsFalse();
        var before = cable.GlobalTransform;
        await TurnBy(runner, TurnDegrees);
        AssertThat(cable.GlobalTransform).OverrideFailureMessage("the cable moved when the case turned").IsEqual(before);
        AssertThat(cable.IsVisibleInTree()).IsTrue();
    }

    // The drive cage is a 5.25-inch one (Kieron, 16 Dec 2026): as wide as the bay covers on the front, on the same x.
    [TestCase]
    public async Task The_drive_cage_is_as_wide_as_the_bay_and_on_the_same_x()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var disk = Nodes.Find<MeshInstance3D>(runner, "drive_cage");
        var bay = Nodes.Find<MeshInstance3D>(runner, "bay_525_upper");
        var cage = disk.GlobalTransform * disk.GetAabb();
        var cover = bay.GlobalTransform * bay.GetAabb();
        AssertThat(cage.Size.X).OverrideFailureMessage($"the cage is {cage.Size.X} m wide, the bay {cover.Size.X} m").IsEqualApprox(cover.Size.X, WidthTolerance);
        AssertThat(cage.GetCenter().X).OverrideFailureMessage("the cage is not on the bay's x").IsEqualApprox(cover.GetCenter().X, WidthTolerance);
    }

    // The fan sits on the power supply's right side face: wholly within the supply's height, and its centre level with the supply's centre
    // (a loop variable once leaked into the fan's height and hung it below the case's floor).
    [TestCase]
    public async Task The_fan_is_level_with_the_power_supply_and_inside_its_height()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var psu = Nodes.Find<MeshInstance3D>(runner, "power_supply");
        var fan = Nodes.Find<MeshInstance3D>(runner, "power_supply_fan");
        var supply = psu.GlobalTransform * psu.GetAabb();
        var blades = fan.GlobalTransform * fan.GetAabb();
        AssertThat(blades.Position.Y).OverrideFailureMessage($"the fan reaches {blades.Position.Y}, below the supply's bottom {supply.Position.Y}").IsGreaterEqual(supply.Position.Y - HeightTolerance);
        AssertThat(blades.End.Y).OverrideFailureMessage($"the fan reaches {blades.End.Y}, above the supply's top {supply.End.Y}").IsLessEqual(supply.End.Y + HeightTolerance);
        AssertThat(blades.GetCenter().Y).OverrideFailureMessage("the fan is not level with the supply's centre").IsEqualApprox(supply.GetCenter().Y, HeightTolerance);
    }

    // Chosen, not derived: how far, in metres, the fan may differ in height from the supply (the models are built to the millimetre).
    private const float HeightTolerance = 0.002f;

    // Chosen, not derived: how far, in metres, the cage may differ from the bay (the models are built to the millimetre).
    private const float WidthTolerance = 0.002f;

    // Chosen, not derived: a turn, in degrees, that moves the case clearly.
    private const float TurnDegrees = 90;

    // 0019 M3: the bare motherboard is a part of its own now: named on hover, and only its own meshes are highlighted, not the card's in its slot.
    [TestCase]
    public async Task The_bare_motherboard_is_named_Motherboard_on_hover_and_only_its_own_meshes_are_highlighted()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await TakeCoverOff(runner);
        var boardModel = BenchOf(runner).FittedParts.Single(node => node.SceneFilePath == MachineAssembly.ModelPath("base/motherboard/mb386"));
        var board = Nodes.Find<Node3D>(boardModel, "motherboard"); // the labelled mesh, under the model's root
        var own = PartPicker.OwnMeshes(board).ToList();
        AssertThat(own.Count).IsGreater(0);
        var picker = PickerOf(runner);
        Vector2? at = null;
        for (var turn = 0; turn < SidesOfCase + 1 && at is null; turn++)
        {
            at = own.SelectMany(TriangleCentres).Select(centre => (centre, point: CameraOf(runner).UnprojectPosition(centre)))
                .Where(c => !CameraOf(runner).IsPositionBehind(c.centre) && c.point.X > 0 && c.point.Y > 0 && c.point.X < TestFrames.Width && c.point.Y < TestFrames.Height)
                .Where(c => !HudOf(runner).Toolbar.GetGlobalRect().Grow(ToolbarClearance).HasPoint(c.point) && !HudOf(runner).Ticket.GetGlobalRect().Grow(ToolbarClearance).HasPoint(c.point))
                .Where(c => picker.PickAt(c.point, out _) == board)
                .Select(c => (Vector2?)c.point).FirstOrDefault();
            if (at is null)
            {
                await TurnBy(runner, SideTurnDegrees);
            }
        }

        AssertThat(at is not null).OverrideFailureMessage("no view shows the bare board").IsTrue();
        await MoveTo(runner, at!.Value);
        AssertThat(picker.HoveredLabel).IsEqual("Motherboard");
        AssertThat(picker.HoveredPart).IsEqual(board);
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(boardModel, "*", atLeast: 1))
        {
            AssertThat(mesh.MaterialOverlay is not null).OverrideFailureMessage($"{mesh.Name}: {(own.Contains(mesh) ? "the board's own mesh is not highlighted" : "a mesh of a part on the board is highlighted")}").IsEqual(own.Contains(mesh));
        }
    }

    [TestCase]
    public async Task With_the_cover_on_the_fan_is_seen_and_named_through_the_hole_in_the_cover()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var fan = Named(runner, "power_supply_fan");
        var at = await ShowPart(runner, fan) ?? throw new InvalidOperationException("no view shows the fan through the cover's hole");
        await MoveTo(runner, at);
        var picker = PickerOf(runner);
        AssertThat(picker.HoveredLabel).IsEqual("Power supply fan");
        AssertThat(picker.HoveredPart is not null && Related(picker.HoveredPart, fan)).OverrideFailureMessage("the fan is not the hovered part").IsTrue();
        var transform = fan.GlobalTransform;
        await DragCard(runner, at, at + (Vector2.Up * DragUp));
        AssertThat(fan.GlobalTransform).OverrideFailureMessage("the fan moved").IsEqual(transform);
        AssertThat(BenchOf(runner).CarriedCard.Visible).OverrideFailureMessage("the fan was carried").IsFalse();
    }

    [TestCase]
    public async Task With_the_cover_off_the_mouse_over_each_part_names_it_with_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeCoverOff(runner);
        foreach (var (node, label) in Inside)
        {
            var part = Named(runner, node);
            var at = await ShowPart(runner, part) ?? throw new InvalidOperationException($"no view shows {node}");
            await MoveTo(runner, at);
            var picker = PickerOf(runner);
            AssertThat(picker.HoveredLabel).OverrideFailureMessage($"{node}: not named, hovered {picker.HoveredLabel ?? "nothing"}").IsEqual(label);
            AssertThat(picker.HoveredPart is not null && Related(picker.HoveredPart, part)).OverrideFailureMessage($"{node}: the wrong part is hovered").IsTrue();
            AssertThat(HudOf(runner).LabelText.Text).IsEqual(label);
        }
    }

    [TestCase]
    public async Task A_drag_up_on_each_part_with_the_hand_or_the_screwdriver_moves_nothing_and_carries_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var trayBefore = HudOf(runner).Tray.Tray.Count;
        foreach (var screwdriver in new[] { false, true })
        {
            if (screwdriver)
            {
                await ToggleScrewdriver(runner);
            }

            foreach (var (node, _) in Inside)
            {
                var part = Named(runner, node);
                var at = await ShowPart(runner, part) ?? throw new InvalidOperationException($"no view shows {node}");
                var transform = part.GlobalTransform;
                var parent = part.GetParent();
                await DragCard(runner, at, at + (Vector2.Up * DragUp));
                var what = $"{node} with the {(screwdriver ? "screwdriver" : "hand")}";
                AssertThat(part.GlobalTransform).OverrideFailureMessage($"{what}: moved").IsEqual(transform);
                AssertThat(part.GetParent()).OverrideFailureMessage($"{what}: reparented").IsEqual(parent);
                AssertThat(part.Visible).OverrideFailureMessage($"{what}: hidden").IsTrue();
                AssertThat(bench.CarriedCard.Visible).OverrideFailureMessage($"{what}: something is carried").IsFalse();
                AssertThat(bench.Shop.Machine.SlotState()).OverrideFailureMessage($"{what}: the card moved").IsEqual(SlotState.Fitted);
                AssertThat(HudOf(runner).Tray.Tray.Count).OverrideFailureMessage($"{what}: the tray changed").IsEqual(trayBefore);
            }
        }
    }

    [TestCase]
    public async Task With_the_cover_off_the_picker_still_finds_the_card_its_slot_and_its_screw_at_the_pointer()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        await TakeCoverOff(runner);
        var picker = PickerOf(runner);
        var card = Nodes.Find<Node3D>(bench.SlotCard, "vga_card");
        var onCard = await ShowPart(runner, card) ?? throw new InvalidOperationException("no view shows the card");
        AssertThat(picker.PickAt(onCard, out _) is { } found && Related(found, card)).OverrideFailureMessage("the card is not found").IsTrue();

        await UndoBracketScrew(runner);
        var hole = Nodes.Find<Node3D>(bench.SlotCard, HoleName);
        var onHole = await ShowPart(runner, hole) ?? throw new InvalidOperationException("no view shows the screw's hole");
        AssertThat(picker.PickAt(onHole, out _) is { } foundHole && Related(foundHole, hole)).OverrideFailureMessage("the screw's hole is not found").IsTrue();

        await BinTheSlotCard(runner);
        var slot = Named(runner, "isa_slot");
        var onSlot = await ShowPart(runner, slot) ?? throw new InvalidOperationException("no view shows the slot");
        AssertThat(picker.PickAt(onSlot, out _) is { } foundSlot && Related(foundSlot, slot)).OverrideFailureMessage("the slot is not found").IsTrue();
    }

    [TestCase]
    public async Task A_card_swapped_through_the_mouse_gives_todays_start_up_text_ending_at_the_prompt()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await SwapCard(runner);
        await CloseCase(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        var post = bench.Shop.Data.Post;
        var seconds = post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds);
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith("C:\\>", StringComparison.Ordinal), TestTimings.Beyond(seconds), "the prompt");
        var text = bench.MonitorDisplay.Text;
        string[] today = { "Millbrook System ROM v1.04", "Keyboard ... found", "Fixed disk 0 ... 40 MB", "Floppy drive 0 ... 1440 KB", "Video ... VGA found" };
        var at = 0;
        foreach (var line in today)
        {
            var found = text.IndexOf(line, at, StringComparison.Ordinal);
            AssertThat(found).OverrideFailureMessage($"'{line}' is not in the text, in order: {text}").IsGreaterEqual(0);
            at = found + line.Length;
        }

        AssertThat(text.Split('\n').Count(l => l.StartsWith("Fixed disk", StringComparison.Ordinal))).IsEqual(1);
        AssertThat(text.Split('\n').Count(l => l.StartsWith("Floppy drive", StringComparison.Ordinal))).IsEqual(1);
    }

    [TestCase]
    public async Task With_the_dead_card_nothing_the_player_reads_names_the_fault()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await ClickPowerSwitch(runner);
        FinishStartUp(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var ticket = HudOf(runner).Ticket;
        var seen = new List<string> { bench.MonitorDisplay.Text, ticket.Customer.Text, ticket.Machine.Text, ticket.Complaint.Text, ticket.Pay.Text, ticket.State.Text };
        seen.AddRange(ticket.Criteria.Select(c => c.Text));
        seen.AddRange(bench.Shop.Data.NotDoneReplies.Values.SelectMany(replies => replies));
        seen.AddRange(DressingParts.All.Select(part => part.Label));
        seen.AddRange(bench.PickRoots.SelectMany(root => Nodes.FindAll<Node3D>(root, "*", atLeast: 0)).Select(node => ModelData.ParseLabel(ModelExtras.Of(node))).Where(label => label.IsValid).Select(label => label.Value));
        foreach (var text in seen)
        {
            var lower = text.ToLowerInvariant();
            foreach (var word in Giveaways)
            {
                AssertThat(lower.Contains(word, StringComparison.Ordinal)).OverrideFailureMessage($"'{text}' contains '{word}'").IsFalse();
            }
        }
    }

    // A screw drawn on a part (the bracket screw, a cage screw) is the screw prop's own model, one for each screw, with the one Mesh resource: it is not part of the part.
    private static bool InScrew(Node node)
    {
        for (var up = node; up is not null; up = up.GetParent())
        {
            if (up.IsInGroup(BenchProps.BracketScrewGroup))
            {
                return true;
            }
        }

        return false;
    }

    // 0026 (AC18): every new part's meshes are inside its own node, each part has its own label, and no Mesh resource is used by two parts.
    [TestCase]
    public async Task Every_part_has_its_own_label_and_its_own_mesh_resources()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var owner = new Dictionary<Mesh, string>();
        foreach (var model in bench.FittedParts)
        {
            // the meshes that belong to this model and not to a part fitted in one of its slots
            var own = Nodes.FindAll<MeshInstance3D>(model, "*", atLeast: 1).Where(m => bench.FittedParts.All(other => other == model || !other.IsAncestorOf(m) || !model.IsAncestorOf(other))).Where(m => !InScrew(m)).ToList();
            AssertThat(own.Any(m => ModelData.ParseLabel(ModelExtras.Of(m)).IsValid)).OverrideFailureMessage($"{model.Name}: no mesh carries a label").IsTrue();
            foreach (var mesh in own)
            {
                AssertThat(mesh.Mesh is not null).OverrideFailureMessage($"{model.Name}/{mesh.Name}: no mesh").IsTrue();
                if (owner.TryGetValue(mesh.Mesh!, out var other) && other != model.Name.ToString())
                {
                    AssertThat(false).OverrideFailureMessage($"{model.Name}/{mesh.Name} shares its Mesh resource with {other}").IsTrue();
                }

                owner[mesh.Mesh!] = model.Name;
            }
        }
    }

    // 0026 (AC11): the case's front has the two blank 5.25-inch covers and no 3.5-inch one; the floppy drive stands at slot.bay_35 with its front in front of the case's
    // front plane (the face of the blank covers); the board's second and fourth to sixth ISA slots hold no part.
    [TestCase]
    public async Task The_front_has_two_blank_covers_and_the_floppy_drive_stands_in_front_of_its_plane_and_the_other_slots_are_empty()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var bench = BenchOf(runner);
        var upper = Nodes.Find<MeshInstance3D>(bench.CaseBody, "bay_525_upper");
        var lower = Nodes.Find<MeshInstance3D>(bench.CaseBody, "bay_525_lower");
        AssertThat(Nodes.FindAll<MeshInstance3D>(bench.CaseBody, "bay_35", atLeast: 0).Count).OverrideFailureMessage("the case still has a blank 3.5-inch cover").IsEqual(0);
        var plane = OwnBox(upper).End.Z;
        AssertThat(OwnBox(lower).End.Z).IsEqual(plane);
        var floppy = OwnBox(Nodes.Find<MeshInstance3D>(runner, "floppy_drive"));
        AssertThat(floppy.End.Z > plane).OverrideFailureMessage($"the floppy drive's front ({floppy.End.Z}) is not in front of the case's front plane ({plane})").IsTrue();
        AssertThat(Nodes.Find<Node3D>(bench.CaseBody, "slot_bay_35").GetChildren().OfType<Node3D>().Count(n => n.SceneFilePath == MachineAssembly.ModelPath("base/floppy-drive/fd35"))).IsEqual(1);
        var board = bench.FittedParts.Single(node => node.SceneFilePath == MachineAssembly.ModelPath("base/motherboard/mb386"));
        foreach (var empty in EmptyIsaSlots)
        {
            var point = Nodes.Find<Node3D>(board, ModelNames.ToGodotName(empty));
            AssertThat(point.GetChildren().OfType<Node3D>().Count()).OverrideFailureMessage($"{empty} holds a part").IsEqual(0);
        }
    }
}
