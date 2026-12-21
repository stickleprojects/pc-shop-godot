using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Domain.Chassis;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Playtest.PlayerHands;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Playtest;

/// <summary>
/// The feature playtest of change 0036, one kind of part at a time, played as Kieron plays it (21 Dec 2026): the cover's screws and the part's own undone with the screwdriver, the part pulled out and
/// let go over the parts box, found in the parts bin's list with its label, brought up from the list, turned with the mouse and Q, E and Z, carried from the bin and let go over sockets of another
/// kind (each refused, with its reason on the message line, the part staying in the hand), then dropped on its own slot: it must be fitted, stand as it stood at the job's start (not turned), overlap
/// no more of the parts around it than it did, be held by screws that the screwdriver does up, and Hand back must refuse while a screw is undone or a part is missing and pass once all is back. The
/// rules are core's; this plays them through the camera and the mouse, with no <c>StartAt</c> for the thing under test. Outside <c>make test</c> (category Playtest): <c>make playtest-suite</c>.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Playtest")]
public class PartPlaytest
{
    private static async Task Play(PartKind kind)
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        var atStart = Stances(bench);
        var overlapAtStart = OverlapOf(bench, kind.Place);

        await OpenTheCase(runner);
        var unit = UnitAt(bench, kind.Place);
        foreach (var place in kind.Before)
        {
            await TakeOutByHand(runner, place, BodyOf(place), place == CoreChassisBoard);
        }

        await TakeOutByHand(runner, kind.Place, kind.Body, kind.Large);

        // in the bin, and the list says what it is
        AssertThat(chassis.PartAt(kind.Place)).OverrideFailureMessage($"the {kind.Name} is still fitted").IsNull();
        var row = HudOf(runner).BinList.ButtonOf(unit) ?? throw new System.InvalidOperationException($"the {kind.Name} has no row in the parts bin's list");
        var part = bench.Shop.Box.Find(unit)!;
        AssertThat(row.Text).OverrideFailureMessage("the row does not carry the part's label").IsEqual(BinList.Label(part, bench.Shop.Box.WasIn(unit)));
        AssertThat(row.Text).Contains(PartName.KindOf(part));

        // Hand back with the part missing: the parts line refuses
        await PressHandBack(runner);
        AssertThat(PartsSecureMark(runner)).OverrideFailureMessage($"Hand back passed with the {kind.Name} in the bin").IsEqual(CriterionMark.NotMet);

        // from the list, turned in the hand view
        await PickFromList(runner, unit);

        // carried from the bin over sockets of the wrong kind: each refused, the part stays in the hand
        await LiftFromBin(runner, unit, kind.Body, kind.Large);
        AssertThat(bench.Cards.Carry.Carried?.Unit).OverrideFailureMessage("the part was not lifted from the bin").IsEqual(unit);
        if (kind.Place != PcShop.Core.Chassis.Chassis.DeskPlace)
        {
            AssertThat(bench.SlotHints.Lit.Count).OverrideFailureMessage("at the default hint level no slot lights while a part is carried").IsGreater(0);
        }

        var binCount = bench.Shop.Box.Count;
        var first = true;
        foreach (var wrong in kind.Wrong)
        {
            var at = OnSlotPlaneOver(runner, wrong);
            if (first)
            {
                await MoveTo(runner, at);
                await Release(runner);
                first = false;
            }
            else
            {
                await ClickAt(runner, at);
            }

            AssertThat(ShowsARefusal(runner)).OverrideFailureMessage($"the {kind.Name} let go over '{wrong}' gave no refusal on the message line (it says '{HudOf(runner).Message.Text.Text}')").IsTrue();
            AssertThat(bench.Cards.Carry.Carried?.Unit).OverrideFailureMessage($"the {kind.Name} let go over '{wrong}' did not stay in the hand").IsEqual(unit);
            AssertThat(bench.Shop.Box.Count).OverrideFailureMessage($"the {kind.Name} let go over '{wrong}' went to the bin").IsEqual(binCount - 1);
            AssertThat(chassis.PartAt(kind.Place)).IsNull();
        }

        // on its own slot
        await ClickAt(runner, Over(runner, kind.RightSlot));
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage($"the {kind.Name} is still in the hand after a drop on its slot: {HudOf(runner).Message.Text.Text}").IsNull();
        AssertThat(chassis.PartAt(kind.Place)?.Unit).OverrideFailureMessage($"the {kind.Name} was not fitted in its slot").IsEqual(unit);
        AssertThat(NodeAt(bench, kind.Place).IsVisibleInTree()).OverrideFailureMessage($"the {kind.Name} is not drawn in its slot").IsTrue();
        await runner.SimulateFrames(TestFrames.SettleFrames);

        // not turned, not moved, and in no more of the parts around it than at the start
        var now = NodeAt(bench, kind.Place);
        AssertThat(now.GlobalBasis.IsEqualApprox(atStart[kind.Place].Basis)).OverrideFailureMessage($"the {kind.Name} is turned in its slot: {now.GlobalBasis} instead of {atStart[kind.Place].Basis}").IsTrue();
        AssertThat(now.GlobalPosition.DistanceTo(atStart[kind.Place].Position)).OverrideFailureMessage($"the {kind.Name} is not where it was").IsLess(Tolerances.Placed);
        AssertThat(OverlapOf(bench, kind.Place)).OverrideFailureMessage($"the {kind.Name} overlaps the parts around it more than at the start").IsLess(overlapAtStart + OverlapSlack);

        // what came out before it goes back, in the reverse order; every screw is still out
        foreach (var place in kind.Before.Reverse())
        {
            var other = bench.Shop.Box.Find(UnitIn(bench, place));
            await RefitFromBin(runner, other!.Unit, BodyOf(place), SlotOf(place), place == CoreChassisBoard);
            AssertThat(chassis.PartAt(place)).OverrideFailureMessage($"the part at '{place.Point}' did not go back: {HudOf(runner).Message.Text.Text}").IsNotNull();
        }

        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        await PressHandBack(runner);
        var screws = kind.Before.Append(kind.Place).SelectMany(place => ScrewsAt(bench, place)).ToList();
        AssertThat(PartsSecureMark(runner)).OverrideFailureMessage("Hand back passed with screws still undone").IsEqual(screws.Count == 0 ? CriterionMark.Met : CriterionMark.NotMet);
        await DoUpScrews(runner, screws);
        await PressHandBack(runner);
        AssertThat(PartsSecureMark(runner)).OverrideFailureMessage("Hand back refused with every part back and every screw done up").IsEqual(CriterionMark.Met);
        AssertThat(chassis.PartsHeld).IsTrue();
        foreach (var (place, stance) in atStart)
        {
            AssertThat(NodeAt(bench, place).GlobalBasis.IsEqualApprox(stance.Basis)).OverrideFailureMessage($"the part at '{place.Point}' is turned after the rebuild").IsTrue();
        }
    }

    private static readonly Place CoreChassisBoard = PcShop.Core.Chassis.Chassis.BoardPlace;

    private static PartKind KindAt(Place place) => PartKind.At(place);

    private static string BodyOf(Place place) => KindAt(place).Body;

    private static string SlotOf(Place place) => KindAt(place).RightSlot;

    [TestCase]
    public async Task The_graphics_card_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PartKind.GraphicsPlace));

    [TestCase]
    public async Task The_drive_controller_card_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PartKind.ControllerPlace));

    [TestCase]
    public async Task The_hard_disk_in_its_cage_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PartKind.DiskPlace));

    [TestCase]
    public async Task The_floppy_drive_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PartKind.FloppyPlace));

    [TestCase]
    public async Task The_drive_cage_with_its_disk_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PartKind.CagePlace));

    [TestCase]
    public async Task The_power_supply_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PcShop.Core.Chassis.Chassis.SupplyPlace));

    [TestCase]
    public async Task The_motherboard_with_the_cards_drives_and_supply_out_first_is_taken_out_carried_refused_and_refitted_as_it_stood() => await Play(KindAt(PcShop.Core.Chassis.Chassis.BoardPlace));

    [TestCase]
    public async Task The_case_with_everything_out_first_is_taken_off_the_desk_carried_refused_and_put_back_as_it_stood() => await Play(KindAt(PcShop.Core.Chassis.Chassis.DeskPlace));
}
