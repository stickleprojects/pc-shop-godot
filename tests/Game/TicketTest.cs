using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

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
        var runner = ISceneRunner.Load(GameScene);
        var data = ShopLoader.Load();
        var ticket = HudOf(runner).Ticket;
        AssertThat(ticket.Customer.Text).IsEqual(data.Customer);
        AssertThat(ticket.Machine.Text).Contains(data.Machine.Name);
        AssertThat(ticket.Machine.Text).Contains(data.Machine.Year.ToString(CultureInfo.InvariantCulture));
        AssertThat(ticket.Complaint.Text).IsEqual(data.Complaint);
        AssertThat(ticket.Pay.Text).Contains(Wallet.Pounds(data.Pay));
        AssertThat(ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Offered));
        AssertThat(ticket.Accept.Visible).IsTrue();
        runner.Dispose();
    }

    [TestCase]
    public async Task Before_accepting_no_machine_is_on_the_bench_and_nothing_of_it_can_be_picked()
    {
        var runner = ISceneRunner.Load(GameScene);
        var bench = BenchOf(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Turntable.IsVisibleInTree()).IsFalse();
        AssertThat(bench.Monitor.IsVisibleInTree()).IsFalse();
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Offered);
        var camera = CameraOf(runner);
        foreach (var part in new[] { bench.CaseBody, bench.Monitor })
        {
            var centre = MeshBox(part).GetCenter();
            AssertThat(PickerOf(runner).PickAt(camera.UnprojectPosition(centre), out _)).IsNull();
        }

        runner.Dispose();
    }

    [TestCase]
    public void There_is_no_counter_or_walk_in_scene()
    {
        var scenes = DirAccess.GetFilesAt(ScenesDir).Select(f => f.ToLowerInvariant());
        AssertThat(scenes.Any(f => CounterWords.Any(f.Contains))).OverrideFailureMessage("a counter or walk-in scene exists").IsFalse();
    }

    [TestCase]
    public async Task Accepting_the_ticket_puts_the_machine_and_the_monitor_on_the_bench()
    {
        var runner = ISceneRunner.Load(GameScene);
        var bench = BenchOf(runner);
        var ticket = HudOf(runner).Ticket;
        await Click(runner, ticket.Accept);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Accepted));
        AssertThat(ticket.Accept.Visible).IsFalse();
        AssertThat(bench.Turntable.IsVisibleInTree()).IsTrue();
        AssertThat(bench.Monitor.IsVisibleInTree()).IsTrue();
        AssertThat(PointOn(runner, bench.CaseBody) is not null).OverrideFailureMessage("no part of the case can be picked after accepting").IsTrue();
        AssertThat(PointOn(runner, bench.Monitor) is not null).OverrideFailureMessage("the monitor cannot be picked after accepting").IsTrue();
        runner.Dispose();
    }

    [TestCase]
    public void The_ticket_offers_the_one_job()
    {
        var runner = ISceneRunner.Load(GameScene);
        var ticket = HudOf(runner).Ticket;
        AssertThat(Nodes.FindAll<Button>(ticket, "*").Count).IsEqual(TicketButtons);
        AssertThat(ticket.HandBack.Visible).IsFalse();
        AssertThat(Nodes.FindAll<PanelContainer>(HudOf(runner), "Ticket").Count).IsEqual(1);
        runner.Dispose();
    }
}
