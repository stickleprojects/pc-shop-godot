using System.Threading.Tasks;
using GdUnit4;
using PcShop.Core;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;
using static PcShop.Tests.CardHelpers;
using static PcShop.Tests.CoverHelpers;

namespace PcShop.Tests;

/// <summary>
/// R13 (AC17): the whole loop through injected mouse events only, from the game's own start: accept, power on, cover off with the
/// screwdriver, screws out, the card pulled and binned, a working card taken, fitted and screwed, power on, hand back.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FullLoopTest
{
    [TestCase]
    public async Task The_whole_loop_played_with_the_mouse_alone_ends_with_the_ticket_closed_and_the_pay_in_the_till()
    {
        var runner = ISceneRunner.Load(GameScene);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var hud = HudOf(runner);

        await Click(runner, hud.Ticket.Accept);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);

        // the dead card: a blank screen and the video beep
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(data.CueFor(BeepKind.VideoFault));
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();

        await UndoCoverScrewsByHand(runner);
        await DragCoverOff(runner);
        AssertThat(CoverOf(runner).State.IsOff).IsTrue();
        await UndoBracketScrew(runner);
        await BinTheSlotCard(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Empty);
        await FitBoughtCard(runner);
        await DoUpBracketScrew(runner);
        AssertThat(bench.Shop.Machine.Slot.State).IsEqual(SlotState.Fitted);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price));

        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
        AssertThat(bench.Sound.Log.Entries[^1].Cue).IsEqual(data.CueFor(BeepKind.GoodBoot));

        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Closed));
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(data.StartMoney - data.Card.Price + data.Pay));
        runner.Dispose();
    }
}
