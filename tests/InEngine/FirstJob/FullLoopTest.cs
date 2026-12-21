using System;
using System.Diagnostics;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Jobs;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using static PcShop.Tests.Support.CoverHelpers;

namespace PcShop.Tests.FirstJob;

/// <summary>
/// R11 (AC22): the whole loop through injected mouse events only, from the game's own start: accept; the power switch by the hand
/// and by the screwdriver; the screwdriver put down by a right-click; the cover's screws, the cover and the bracket screw; the dead card
/// into the parts box; a working card taken, fitted and screwed; power on; the box's card to the bin; a first hand back with the case still open (refused, the
/// cover and the screws crossed); the cover fetched and slid on and every screw done up with the screwdriver; hand back and be paid, every line ticked. Along the way the
/// three power signs (R11, AC18) are read from the lamps and the fan as the game draws and plays them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FullLoopTest
{
    // R11 (AC24): a first-time player finishes the first job in under five minutes; the scripted player stands in for one.
    private const int FirstJobMinutes = 5;
    private static readonly TimeSpan FirstJobTime = TimeSpan.FromMinutes(FirstJobMinutes);

    // What the player can see and hear of the power: the case LED, the fan's whirr and the monitor's light.
    private static void AssertSigns(ISceneRunner runner, bool ledLit, bool fanWhirrs, Color monitorLight, string when)
    {
        var bench = BenchOf(runner);
        AssertThat(PowerLights.ColourOf(bench.Lights.PowerLed)).OverrideFailureMessage($"the case LED {when}").IsEqual(ledLit ? PowerLights.Green : PowerLights.Dark);
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage($"the fan {when}").IsEqual(fanWhirrs);
        AssertThat(PowerLights.ColourOf(bench.MonitorDisplay.Lamp)).OverrideFailureMessage($"the monitor light {when}").IsEqual(monitorLight);
    }

    [TestCase]
    public async Task The_whole_loop_played_with_the_mouse_alone_ends_with_the_ticket_closed_and_the_pay_in_the_till() => await PlayWholeLoop(cables: false);

    // Change 0038 (AC9, M3): the same first job at a hint level that has cables: the cables are in the machine all the way through and the mouse still reaches everything else.
    [TestCase]
    public async Task The_whole_loop_played_at_a_cable_level_ends_with_the_ticket_closed_and_the_pay_in_the_till() => await PlayWholeLoop(cables: true);

    private static async Task PlayWholeLoop(bool cables)
    {
        using var level = cables ? CableLevel.On() : null;
        // what the game must pay, from the data file itself and not from the running game
        // the real first job, named explicitly: every other in-engine test runs on the fixed test job (0021 R5)
        using var real = ShopDataPath.Use(ShopLoader.DefaultDataPath);
        AssertThat(ShopLoader.DataPath).OverrideFailureMessage("the first-job test must run on the shipped first job, not the test job").IsEqual("res://data/first_job.json");
        var parsed = ShopData.Parse(Godot.FileAccess.GetFileAsString(ShopLoader.DefaultDataPath), ShopLoader.Catalogue());
        var shipped = parsed.IsValid ? parsed.Value : throw new InvalidOperationException(parsed.Error);
        using var runner = SceneRunners.Load(GameScene);
        var bench = BenchOf(runner);
        var data = bench.Shop.Data;
        var hud = HudOf(runner);
        AssertThat(data.StartMoney).IsEqual(shipped.StartMoney);

        await AcceptJob(runner);
        var playTime = Stopwatch.StartNew();
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);

        AssertSigns(runner, ledLit: false, fanWhirrs: false, PowerLights.Amber, "before the first power-on");

        // the switch by the hand: the dead card gives a blank screen and the video beep
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        // the real start-up delay: the checks, and so the beep, come only after it
        await WaitForChecks(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsFalse();
        AssertThat(bench.Sound.Log.Entries[^1].Cue).IsEqual(shipped.CueFor(BeepKind.VideoFault));
        AssertSigns(runner, ledLit: true, fanWhirrs: true, PowerLights.Amber, "with the dead card, powered on");
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
        AssertSigns(runner, ledLit: false, fanWhirrs: false, PowerLights.Amber, "after the first power-off");

        // the switch by the screwdriver, which a right-click then puts down
        await ChooseScrewdriver(runner);
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        await ClickPowerSwitch(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsFalse();
        await Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench);
        AssertThat(hud.Toolbar.State.Selected).IsEqual(Tool.Hand);

        await UndoCoverScrewsByHand(runner);
        await DragCoverOff(runner);
        AssertThat(CoverOf(runner).State.IsOff).IsTrue();
        await UndoBracketScrew(runner);
        // pulling the card out opens the close view on it (AC20): the one time it opens in the loop, put down at once
        var hand = HandViewOf(runner);
        await DragSlotCardToBox(runner);
        AssertThat(hand.IsOpen).OverrideFailureMessage("pulling the card out did not open the close view").IsTrue();
        await PutDownHeldPart(runner);
        AssertThat(hand.IsOpen).OverrideFailureMessage("the close view stayed open").IsFalse();
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Empty);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        await FitBoughtCard(runner);
        await DoUpBracketScrew(runner);
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(shipped.StartMoney - shipped.Card.Price));

        await ClickPowerSwitch(runner);
        await WaitForChecks(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).IsTrue();
        AssertThat(bench.Sound.Log.Entries[^1].Cue).IsEqual(shipped.CueFor(BeepKind.GoodBoot));
        AssertSigns(runner, ledLit: true, fanWhirrs: true, PowerLights.Green, "after the good boot");

        await DragBoxCardTo(runner, 0, BinPoint(runner));
        AssertThat(bench.Shop.Box.Count).IsEqual(0);

        // the machine is left running: the signs still follow it after the card in the box is binned
        AssertSigns(runner, ledLit: true, fanWhirrs: true, PowerLights.Green, "still running before hand-back");
        // a first hand back with the cover off and the screws in the tray: the machine works, so the customer says something was left undone
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Accepted);
        AssertThat(data.NotDoneReplies[HandBackProblem.LeftUndone]).Contains(hud.Message.Text.Text);
        AssertThat(MarkOf(runner, CriterionCheck.ShowsPicture)).IsEqual(CriterionMark.Met);
        AssertThat(MarkOf(runner, CriterionCheck.CardSecure)).IsEqual(CriterionMark.Met);
        AssertThat(MarkOf(runner, CriterionCheck.CoverOn)).IsEqual(CriterionMark.NotMet);
        AssertThat(MarkOf(runner, CriterionCheck.CoverScrewsIn)).IsEqual(CriterionMark.NotMet);

        // the cover back on and the screws back in, through the mouse
        await CloseCaseByHand(runner);
        AssertThat(CoverOf(runner).State.IsClosed).IsTrue();
        AssertThat(hud.Tray.Tray.Count).IsEqual(0);
        AssertThat(MarkOf(runner, CriterionCheck.CoverScrewsIn)).OverrideFailureMessage("the mark changed without a press").IsEqual(CriterionMark.NotMet);
        await Click(runner, hud.Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(MarkOf(runner, CriterionCheck.CoverScrewsIn)).IsEqual(CriterionMark.Met);
        AssertThat(MarkOf(runner, CriterionCheck.CoverOn)).IsEqual(CriterionMark.Met);
        AssertThat(bench.Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(hud.Ticket.State.Text).IsEqual(ShopText.StateLine(JobState.Closed));
        AssertThat(hud.Money.Text.Text).IsEqual(Wallet.Pounds(shipped.StartMoney - shipped.Card.Price + shipped.Pay));
        AssertThat(hand.TakeUps).OverrideFailureMessage("the close view opened more than once in the first job").IsEqual(1);
        AssertThat(playTime.Elapsed.TotalSeconds).OverrideFailureMessage($"the first job took {playTime.Elapsed}").IsLess(FirstJobTime.TotalSeconds);
    }
}
