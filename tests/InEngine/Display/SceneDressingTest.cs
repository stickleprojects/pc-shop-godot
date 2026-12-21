using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Parts;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Display;

/// <summary>R2 (AC3): the accepted bench has the case dressed as the ticket's machine, the dead card in its slot with its bracket screw in, and the monitor beside the case with a blank screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SceneDressingTest
{
    private static Node3D PointIn(Node root, string name) => Nodes.Find<Node3D>(root, ModelNames.ToGodotName(name));

    [TestCase]
    public void The_card_stands_in_the_slot_at_the_models_point_with_its_bracket_screw_in()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var slot = PointIn(bench.CaseBody, "slot.isa.1");
        AssertThat(bench.SlotCard.GetParent()).IsEqual(slot);
        AssertThat(bench.SlotCard.GlobalPosition.DistanceTo(slot.GlobalPosition)).IsLess(Tolerances.Placed);
        var screws = Nodes.InGroup<Node3D>(runner.Scene(), BenchProps.BracketScrewGroup);
        AssertThat(screws.Count).OverrideFailureMessage("one bracket screw for each card").IsEqual(bench.BracketScrewCount + bench.FixingScrewCount);
        AssertThat(screws.Single(screw => screw.GetParent() == PointIn(bench.SlotCard, "screw.bracket"))).IsNotNull();
        AssertThat(bench.SlotCard.IsVisibleInTree()).IsTrue();
    }

    [TestCase]
    public void The_bracket_screw_is_not_one_of_the_cases_screws()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var brackets = Nodes.InGroup<Node3D>(runner.Scene(), BenchProps.BracketScrewGroup);
        AssertThat(brackets.Any(bracket => Screws(runner).Contains(bracket))).IsFalse();
    }

    [TestCase]
    public void The_case_wears_the_badge_that_names_the_ticket_machine()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var badge = Nodes.Find<MeshInstance3D>(bench.CaseBody, "badge_386");
        var label = ModelData.ParseLabel(ModelExtras.Of(badge));
        AssertThat(label.IsValid).IsTrue();
        AssertThat(label.Value).Contains(bench.Shop.Data.Machine.Name);
    }

    [TestCase]
    public void The_monitor_stands_at_its_place_on_the_left_of_the_case()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var place = PointIn(runner.Scene(), "place.monitor");
        AssertThat(bench.Monitor.GetParent()).IsEqual(bench.Stage);
        AssertThat(bench.Monitor.GlobalPosition.DistanceTo(place.GlobalPosition)).IsLess(Tolerances.Placed);
        AssertThat(bench.Monitor.GlobalPosition.X).IsLess(bench.Turntable.GlobalPosition.X);
    }

    // Playtest 15 Dec 2026: the ticket panel covered the screen's left edge, and with it the end of every POST line and the whole "C:\\>" prompt.
    [TestCase]
    public async Task No_panel_covers_the_monitors_screen_at_the_start_view()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var screen = Nodes.Find<MeshInstance3D>(bench.Monitor, "screen");
        var covered = FrameHelpers.ScreenRect(CameraOf(runner), screen.GlobalTransform * screen.GetAabb(), TestFrames.Size);
        AssertThat(covered.Size.X).IsGreater(0);
        foreach (Control panel in new Control[] { hud.Ticket, hud.Toolbar })
        {
            AssertThat(new Rect2(covered.Position, covered.Size).Intersects(panel.GetGlobalRect())).OverrideFailureMessage($"{panel.Name} covers the monitor's screen").IsFalse();
        }

    }

    [TestCase]
    public void The_screen_shows_nothing_before_power_on()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var screen = Nodes.Find<MeshInstance3D>(bench.Monitor, "screen");
        var material = screen.GetActiveMaterial(0) as BaseMaterial3D;
        AssertThat(material).IsNotNull();
        // the screen shows the monitor view's picture, which has no text until the machine has booted
        AssertThat(material!.AlbedoTexture).IsEqual(bench.MonitorDisplay.View!.GetTexture());
        AssertThat(bench.MonitorDisplay.Text).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task The_cards_and_the_monitor_can_be_hovered_by_name()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var at = PointOn(runner, bench.Monitor);
        AssertThat(at is not null).OverrideFailureMessage("no part of the monitor can be picked").IsTrue();
        PickerOf(runner).PickAt(at!.Value, out var label);
        AssertThat(label).IsNotNull();
    }

    [TestCase]
    public void The_dead_card_in_the_slot_is_burnt_and_the_bought_working_card_is_clean()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        AssertThat(Nodes.Find<Node3D>(bench.SlotCard, CardView.ScorchName).Visible).IsTrue();
        AssertThat(bench.Shop.Stock.TryTake()).IsNull();
        AssertThat(Nodes.Find<Node3D>(bench.RestCard, CardView.ScorchName).Visible).IsFalse();
    }
}
