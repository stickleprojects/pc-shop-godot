using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Domain.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// Change 0036, M1 (AC3, AC4, AC5, AC7, AC10 for the two cards): the mouse takes the drive controller card and the graphics card out of the machine (screw first), is refused with the reason shown, shows each
/// in the parts box as its own model, and puts each back in its own slot. What the rules say is tested in core (<c>TakeOutTests</c>, <c>PartCarryTests</c>); here is only what the engine adds: the node, the screw, the box and the mouse.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TakeOutRefitTest
{
    private const string Controller = ChassisStates.ControllerConnector;
    private const string Graphics = ChassisStates.CardConnector;
    private const string ControllerModel = "base/drive-controller/dc16";
    private const string DriveBay = "slot.bay_35";
    private const int TwoCards = 2;
    private const int FirstInBox = 0;
    private const int SecondInBox = 1;

    private static bool HasBody(Node3D model, string bodyName) => Nodes.FindAll<Node3D>(model, bodyName, atLeast: 0).Count > 0;

    [TestCase]
    public async Task The_controller_card_has_a_bracket_screw_of_the_chassis_that_the_tray_counts()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        AssertThat(bench.BracketScrewCount).IsEqual(TwoCards);
        AssertThat(bench.BracketScrewAt(Controller).State).IsSame(chassis.BracketScrew(Controller));
        AssertThat(HudOf(runner).Tray.Tray.Capacity).IsEqual(Screws(runner).Count + bench.BracketScrewCount + bench.FixingScrewCount);
        await StartAt.CardScrewOut(runner, Controller);
        AssertThat(chassis.Secure(Controller)).IsEqual(Refusal.NotScrewedIn);
        AssertThat(chassis.Secure(Graphics)).IsNull();
    }

    [TestCase]
    public async Task Dragging_the_controller_card_up_with_its_screw_in_shows_why_and_leaves_it_in_its_slot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CoverOff(runner);
        var from = await ShowController(runner, bench.SlotCardAt(Controller)) ?? throw new System.InvalidOperationException("the controller card cannot be seen");
        await LiftCard(runner, from);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.BracketScrewIn.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNotNull();
        AssertThat(bench.SlotCardAt(Controller).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task With_the_power_on_the_controller_card_is_refused_and_the_reason_is_shown()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CardScrewOut(runner, Controller);
        await StartAt.PoweredOn(runner);
        var from = await ShowController(runner, bench.SlotCardAt(Controller)) ?? throw new System.InvalidOperationException("the controller card cannot be seen");
        await LiftCard(runner, from);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.PowerMustBeOff.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNotNull();
        AssertThat(bench.SlotCardAt(Controller).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task The_controller_card_dragged_into_the_box_lies_there_as_its_own_model_and_the_graphics_card_stays()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CardScrewOut(runner, Controller);
        await ShowWholeBench(runner);
        var from = await ShowController(runner, bench.SlotCardAt(Controller)) ?? throw new System.InvalidOperationException("the controller card cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNull();
        AssertThat(bench.SlotCardAt(Controller).Visible).IsFalse();
        AssertThat(bench.CarriedCardOf(ControllerModel).Visible).IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(1);
        AssertThat(HasBody(bench.BoxView.Cards[FirstInBox], ControllerBodyName)).OverrideFailureMessage("the box shows the controller card as another model").IsTrue();
        AssertThat(bench.Shop.Machine.CardIn(Graphics)).IsNotNull();
        AssertThat(bench.SlotCard.Visible).IsTrue();
    }

    [TestCase]
    public async Task Dragging_the_controller_card_from_the_box_to_its_slot_seats_it_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.ControllerInBox(runner);
        var unit = bench.Shop.Box.At(FirstInBox).Unit;
        await ShowWholeBench(runner); // the target is worked out in the view the drag is made in: a card goes to the connector nearest to where it is let go
        await DragBoxCardTo(runner, FirstInBox, OnSlotPlaneOver(runner, Controller));
        AssertThat(bench.Shop.Machine.CardIn(Controller)?.Unit).IsEqual(unit);
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(bench.SlotCardAt(Controller).Visible).IsTrue();
        AssertThat(bench.BoxView.Cards.Count).IsEqual(0);
        AssertThat(bench.Shop.Machine.Chassis.Secure(Controller)).IsEqual(Refusal.NotScrewedIn);
    }

    [TestCase]
    public async Task Both_cards_lie_in_the_box_as_their_own_models_and_each_goes_back_to_its_own_slot()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CardScrewOut(runner, Controller);
        await StartAt.CardScrewOut(runner, Graphics);
        await StartAt.SlotCardToBox(runner, Controller);
        await StartAt.SlotCardToBox(runner, Graphics);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(TwoCards);
        AssertThat(HasBody(bench.BoxView.Cards[FirstInBox], ControllerBodyName)).IsTrue();
        AssertThat(HasBody(bench.BoxView.Cards[SecondInBox], "vga_card")).IsTrue();
        var graphics = bench.Shop.Box.At(SecondInBox).Unit;
        await ShowWholeBench(runner);
        await DragBoxCardTo(runner, SecondInBox, OnSlotPlaneOver(runner, Graphics));
        AssertThat(bench.Shop.Machine.CardIn(Graphics)?.Unit).IsEqual(graphics);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.BoxView.Cards.Count).OverrideFailureMessage("the controller card is still the one lying in the box").IsEqual(1);
        AssertThat(HasBody(bench.BoxView.Cards[FirstInBox], ControllerBodyName)).IsTrue();
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNull();
    }

    [TestCase]
    public async Task A_card_let_go_over_a_drive_bay_is_refused_with_the_reason_and_stays_in_the_hand_until_a_click_fits_it_back()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CardScrewOut(runner, Controller);
        var from = await ShowController(runner, bench.SlotCardAt(Controller)) ?? throw new System.InvalidOperationException("the controller card cannot be seen");
        await DragCard(runner, from, OnSlotPlaneOver(runner, DriveBay));
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the refused card is not in the hand").IsNotNull();
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(bench.SlotCardAt(Controller).Visible).IsFalse();
        AssertThat(bench.CarriedCardOf(ControllerModel).Visible).OverrideFailureMessage("the card in the hand is not drawn").IsTrue();
        await ClickAt(runner, OnSlotPlaneOver(runner, Controller));
        AssertThat(bench.Cards.Carry.Carried).IsNull();
        AssertThat(bench.Shop.Machine.CardIn(Controller)).IsNotNull();
        AssertThat(bench.SlotCardAt(Controller).Visible).IsTrue();
        AssertThat(bench.CarriedCardOf(ControllerModel).Visible).IsFalse();
    }
}
