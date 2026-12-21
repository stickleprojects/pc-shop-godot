using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using PcShop.Game.Jobs;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Playtest.PlayerHands;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using CoreChassis = PcShop.Core.Chassis.Chassis;

namespace PcShop.Tests.Playtest;

/// <summary>
/// The feature playtest of change 0036, the whole machine: the shipped first job's machine stripped part by part to the parts bin with the screwdriver and the mouse, the dead card thrown on the bin and
/// a bought one put in, everything rebuilt from the list in the order the machine allows, every screw done up by hand, the cover back on, the machine switched on and booted, and the job handed back
/// and accepted. Hand back refuses while one screw is left undone. Outside <c>make test</c> (category Playtest).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Playtest")]
public class WholeMachinePlaytest
{
    private static PartKind KindAt(Place place) => PartKind.At(place);

    // The cover fetched and slid back on as CoverHelpers.CloseCaseByHand does, and then each cover screw done up with the playtest's own hands, which turn the case in finer steps and tilt it.
    private static async Task CloseTheCase(ISceneRunner runner)
    {
        var cover = CoverHelpers.CoverOf(runner);
        await ZoomOutFully(runner);
        await CoverHelpers.FetchCover(runner);
        var aside = await ShowPart(runner, cover.Cover) ?? throw new System.InvalidOperationException("no view of the case shows the cover beside it");
        await CoverHelpers.DragCover(runner, aside, -1.0);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(cover.State.IsClosed).OverrideFailureMessage("the cover did not slide back onto the case").IsTrue();
        await DoUpScrews(runner, CaseHoles(runner).Select(Nodes.ScrewViewOfHole));
    }

    [TestCase]
    public async Task The_first_jobs_machine_stripped_to_the_bin_and_rebuilt_from_the_list_boots_and_is_handed_back_and_accepted()
    {
        using var real = ShopDataPath.Use(ShopLoader.DefaultDataPath);
        using var runner = SceneRunners.Load(GameScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        var hud = HudOf(runner);
        await AcceptJob(runner);
        var atStart = Stances(bench);
        await OpenTheCase(runner);

        // strip it: every part out, in the order the machine allows
        var order = new[] { PartKind.GraphicsPlace, PartKind.ControllerPlace, PartKind.DiskPlace, PartKind.CagePlace, PartKind.FloppyPlace, CoreChassis.SupplyPlace, CoreChassis.BoardPlace, CoreChassis.DeskPlace };
        var units = new Dictionary<Place, UnitId>();
        foreach (var place in order)
        {
            var kind = KindAt(place);
            units[place] = await TakeOutByHand(runner, place, kind.Body, kind.Large);
        }

        AssertThat(bench.Shop.Box.Count).IsEqual(order.Length);
        AssertThat(hud.BinList.PartButtons.Count).OverrideFailureMessage("the list does not show every part").IsEqual(order.Length);
        AssertThat(hud.BinList.Texts.Any(text => text.Contains(BinList.LooseScrewsWord))).OverrideFailureMessage("the list does not show the loose screws").IsTrue();
        AssertThat(chassis.IsOnDesk).IsFalse();
        AssertThat(chassis.Motherboard).IsNull();
        await PressHandBack(runner);
        AssertThat(PartsSecureMark(runner)).IsEqual(CriterionMark.NotMet);

        // the dead card goes on the bin panel; a bought one takes its place later
        await LiftFromBin(runner, units[PartKind.GraphicsPlace], KindAt(PartKind.GraphicsPlace).Body, large: false);
        await MoveTo(runner, BinPoint(runner));
        await Release(runner);
        AssertThat(bench.Shop.Box.Find(units[PartKind.GraphicsPlace])).OverrideFailureMessage("the dead card is still in the parts bin").IsNull();

        // rebuild from the list: the case, the board, the supply, the cage and its disk, the floppy, the controller card
        foreach (var place in order.AsEnumerable().Reverse().Where(place => place != PartKind.GraphicsPlace))
        {
            var kind = KindAt(place);
            await MoveTo(runner, BenchPoints.EmptyBench);
            AssertThat(hud.BinList.ButtonOf(units[place])).OverrideFailureMessage($"the {kind.Name} has no row in the list; rows: {string.Join(" | ", hud.BinList.Texts)}; box has {bench.Shop.Box.Count}; hand={bench.Cards.Carry.Carried?.ModelId}; disk fitted={chassis.PartAt(PartKind.DiskPlace)?.ModelId}; cage fitted={chassis.PartAt(PartKind.CagePlace)?.ModelId}; ctrl={chassis.PartAt(PartKind.ControllerPlace)?.ModelId}").IsNotNull();
            await PickFromList(runner, units[place]);
            await RefitFromBin(runner, units[place], kind.Body, kind.RightSlot, kind.Large);
            AssertThat(chassis.PartAt(place)?.Unit).OverrideFailureMessage($"the {kind.Name} did not go back: {hud.Message.Text.Text}").IsEqual(units[place]);
        }

        // the bought card, from the stock to the connector
        await FitBoughtCard(runner);
        AssertThat(chassis.PartAt(PartKind.GraphicsPlace)).OverrideFailureMessage("the bought card was not fitted").IsNotNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        foreach (var (place, stance) in atStart.Where(pair => pair.Key != PartKind.GraphicsPlace))
        {
            AssertThat(StanceOf(bench, place).Basis.IsEqualApprox(stance.Basis)).OverrideFailureMessage($"the part at '{place.Point}' is turned after the rebuild").IsTrue();
            AssertThat(StanceOf(bench, place).Position.DistanceTo(stance.Position)).OverrideFailureMessage($"the part at '{place.Point}' is not where it was").IsLess(Tolerances.Placed);
        }

        // every screw but one done up: Hand back refuses; then the last, and it passes the parts line
        var screws = order.SelectMany(place => ScrewsAt(bench, place)).ToList();
        var last = screws[^1];
        await DoUpScrews(runner, screws.Take(screws.Count - 1));
        await PressHandBack(runner);
        AssertThat(PartsSecureMark(runner)).OverrideFailureMessage("Hand back passed with one screw undone").IsEqual(CriterionMark.NotMet);
        await DoUpScrews(runner, [last]);
        await PressHandBack(runner);
        AssertThat(PartsSecureMark(runner)).OverrideFailureMessage("Hand back refused with every screw done up").IsEqual(CriterionMark.Met);

        // the cover back on, the machine switched on and booted, and the job handed back
        await TiltToStart(runner);
        await CloseTheCase(runner);
        await ClickPowerSwitch(runner);
        await WaitForChecks(runner);
        AssertThat(bench.Shop.Machine.BootedSinceChange).OverrideFailureMessage("the rebuilt machine did not boot").IsTrue();
        await PressHandBack(runner);
        AssertThat(bench.Shop.Job.State).OverrideFailureMessage($"the job was not accepted at hand back: '{hud.Message.Text.Text}'").IsEqual(JobState.Closed);
    }
}
