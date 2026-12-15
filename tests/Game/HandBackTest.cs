using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;

namespace PcShop.Tests;

/// <summary>R10, R3 (AC11): after the working card is fitted and the machine has booted, the ticket's Hand back button pays the job and closes the ticket, and a second hand-back is not possible.</summary>
[TestSuite]
[RequireGodotRuntime]
public class HandBackTest
{
    [TestCase]
    public async Task Handing_back_a_booted_machine_pays_the_job_closes_the_ticket_and_cannot_be_done_twice()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var hud = HudOf(runner);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney));
        AssertThat(hud.Ticket.HandBack.Visible).IsTrue();

        await SwapCard(runner);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();

        var view = CameraOf(runner).View!;
        var (distance, elevation, yaw) = (view.Distance, view.Elevation, view.Yaw);
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        // the view stays where it was: handing back does not zoom out
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.IsEasing).IsFalse();
        AssertThat(view.Distance).IsEqual(distance);
        AssertThat(view.Elevation).IsEqual(elevation);
        AssertThat(view.Yaw).IsEqual(yaw);
        var paid = data.StartMoney - data.Card.Price + data.Pay;
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Closed));
        AssertThat(hud.Ticket.HandBack.Visible).IsFalse();
        AssertThat(hud.Ticket.Accept.Visible).IsFalse();
        AssertThat(hud.Message.Visible).IsFalse();

        // a second go: the button is gone, a click where it was does nothing, and Core refuses too
        await Click(runner, hud.Ticket.HandBack);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
        AssertThat(bench.Shop.Job.TryHandBack(bench.Shop.Machine, bench.Shop.Wallet)).IsEqual(Refusal.NoOpenJob);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(paid));
    }

    [TestCase]
    public async Task A_working_card_fitted_but_never_powered_on_since_is_not_handed_back()
    {
        using var runner = SceneRunners.Load(MainScene);
        var bench = BenchOf(runner);
        var hud = HudOf(runner);
        await SwapCard(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hud.Message.Text.Text).IsEqual(Refusal.DoesNotBoot.Reason());
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(bench.Shop.Data.StartMoney - bench.Shop.Data.Card.Price));
    }
}
