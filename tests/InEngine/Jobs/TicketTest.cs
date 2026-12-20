using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Jobs;
using PcShop.Game.Jobs;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Jobs;

/// <summary>R1 (AC1, AC2, AC19): the game starts at the job ticket with no machine on the bench, and accepting the ticket puts the machine there.</summary>
[TestSuite]
[RequireGodotRuntime]
public class TicketTest
{
    private const string ScenesDir = "res://scenes";

    // The ticket's buttons: Accept and Hand back, one shown at a time, the one job's two steps.
    private const int TicketButtons = 2;

    // Words that would name a counter or walk-in scene (R1 says there is none).
    private static readonly string[] CounterWords = { "counter", "walk" };

    [TestCase]
    public void The_ticket_shows_the_customer_the_machine_the_complaint_and_the_pay_from_the_data()
    {
        using var runner = SceneRunners.Load(GameScene);
        var data = ShopLoader.Load();
        var ticket = HudOf(runner).Ticket;
        AssertThat(ticket.Customer.Text).IsEqual(data.Customer);
        AssertThat(ticket.Machine.Text).Contains(data.Machine.Name);
        AssertThat(ticket.Machine.Text).Contains(data.Machine.Year.ToString(CultureInfo.InvariantCulture));
        AssertThat(ticket.Complaint.Text).IsEqual(data.Complaint);
        AssertThat(ticket.Pay.Text).Contains(Wallet.Pounds(data.Pay));
        AssertThat(ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Offered));
        AssertThat(ticket.Accept.Visible).IsTrue();
    }

    private static void AssertListed(ISceneRunner runner, ShopData data)
    {
        var lines = HudOf(runner).Ticket.Criteria;
        AssertThat(lines.Count).IsEqual(data.Criteria.Count);
        AssertThat(HudOf(runner).Ticket.Marks.Count).IsEqual(data.Criteria.Count);
        AssertThat(lines.Select(line => line.Text).ToArray()).IsEqual(data.Criteria.Select(criterion => criterion.Words).ToArray());
        AssertThat(lines.All(line => line.IsVisibleInTree())).OverrideFailureMessage("a criterion line is hidden").IsTrue();
    }

    [TestCase]
    public async Task The_ticket_lists_a_line_for_each_criterion_with_the_data_s_words_before_and_after_accepting()
    {
        using var runner = SceneRunners.Load(GameScene);
        var data = ShopLoader.Load();
        AssertListed(runner, data);
        await AcceptJob(runner);
        AssertListed(runner, data);
    }

    [TestCase]
    public async Task The_ticket_lists_the_shorter_list_of_another_job()
    {
        using var alt = ShopDataPath.Use(ShopDataPath.AltShop);
        using var runner = SceneRunners.Load(GameScene);
        var data = ShopLoader.Load();
        AssertThat(data.Criteria.Count).IsLess(ShopDataPath.TestJob().Criteria.Count);
        AssertListed(runner, data);
        await AcceptJob(runner);
        AssertListed(runner, data);
    }

    [TestCase]
    public async Task Before_accepting_no_machine_is_on_the_bench_and_nothing_of_it_can_be_picked()
    {
        using var runner = SceneRunners.Load(GameScene);
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Turntable.IsVisibleInTree()).IsFalse();
        AssertThat(bench.Monitor.IsVisibleInTree()).IsFalse();
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Offered);
        // the view waits zoomed right out, not moving, until the job is accepted
        var view = CameraOf(runner).View!;
        AssertThat(view.Distance).IsEqual(view.Limits.ZoomOut);
        AssertThat(view.IsMoving).IsFalse();
        var camera = CameraOf(runner);
        foreach (var part in new[] { bench.CaseBody, bench.Monitor })
        {
            var centre = MeshBox(part).GetCenter();
            AssertThat(PickerOf(runner).PickAt(camera.UnprojectPosition(centre), out _)).IsNull();
        }

    }

    [TestCase]
    public void There_is_no_counter_or_walk_in_scene()
    {
        var scenes = DirAccess.GetFilesAt(ScenesDir).Select(f => f.ToLowerInvariant());
        AssertThat(scenes.Any(f => CounterWords.Any(f.Contains))).OverrideFailureMessage("a counter or walk-in scene exists").IsFalse();
    }

    [TestCase]
    public async Task Accepting_the_ticket_puts_the_machine_and_the_monitor_on_the_bench_and_moves_the_view_in_to_the_start_view()
    {
        using var runner = SceneRunners.Load(GameScene);
        var bench = BenchOf(runner);
        var ticket = HudOf(runner).Ticket;
        var view = CameraOf(runner).View!;
        var start = StartViewOf(runner);

        // the move is held at its start, so that what the click did can be looked at before it runs out
        CameraOf(runner).SetProcess(false);
        await Click(runner, ticket.Accept);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Accepted));
        AssertThat(ticket.Accept.Visible).IsFalse();
        AssertThat(bench.Turntable.IsVisibleInTree()).IsTrue();
        AssertThat(bench.Monitor.IsVisibleInTree()).IsTrue();
        AssertThat(view.IsMoving).OverrideFailureMessage("accepting the job did not start the move in").IsTrue();
        AssertThat(view.Distance).IsEqual(view.Limits.ZoomOut);

        await FinishMoveIn(runner);
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);
        AssertThat(view.Elevation).IsEqualApprox(start.Elevation, Tolerances.Computed);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
        AssertThat(PointOn(runner, bench.CaseBody) is not null).OverrideFailureMessage("no part of the case can be picked after accepting").IsTrue();
        AssertThat(PointOn(runner, bench.Monitor) is not null).OverrideFailureMessage("the monitor cannot be picked after accepting").IsTrue();
    }

    [TestCase]
    public async Task Accepting_the_ticket_ends_the_move_at_the_start_view_after_the_player_zoomed_and_turned_before_it()
    {
        using var runner = SceneRunners.Load(GameScene);
        var view = CameraOf(runner).View!;
        var start = StartViewOf(runner);
        runner.SetMousePosition(BenchPoints.EmptyBench);
        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        await TurnBy(runner, SideTurnDegrees);
        AssertThat(view.Distance).IsLess(view.Limits.ZoomOut);
        AssertThat(view.Yaw).IsNotEqual(start.Yaw);

        await AcceptJob(runner);
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);
        AssertThat(view.Elevation).IsEqualApprox(start.Elevation, Tolerances.Computed);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
    }

    [TestCase]
    public void The_ticket_offers_the_one_job()
    {
        using var runner = SceneRunners.Load(GameScene);
        var ticket = HudOf(runner).Ticket;
        AssertThat(Nodes.FindAll<Button>(ticket, "*").Count).IsEqual(TicketButtons);
        AssertThat(ticket.HandBack.Visible).IsFalse();
        AssertThat(Nodes.FindAll<PanelContainer>(HudOf(runner), "Ticket").Count).IsEqual(1);
    }
}
