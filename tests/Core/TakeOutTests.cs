using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using PcShop.Core.Bios;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0036, milestone 1: a part has a hidden id and goes out of and back into a place of the chassis, the drive controller card first, then the graphics card.
public class TakeOutTests
{
    private const string ControllerConnector = "slot.isa.3";
    private const string FreeConnector = "slot.isa.2";
    private const string DriveBay = "slot.bay_525_upper";
    private const string DriveBayTakes = "drive-5.25";
    private const double Hold = ScrewState.DefaultHoldSeconds;
    private const int CardsInPlay = 3; // the dead card, the controller card and the one bought from stock
    private const int FirstId = 7;
    private const int ShippedBracketScrews = 2; // the graphics card's and the controller card's
    private const int DriveScrews = 6; // the cage's, the disk's and the floppy drive's, two each (change 0036, M2)
    private const int ShippedScrews = ShippedBracketScrews + 5 + DriveScrews + 10; // and the cover's five, the supply's 4 and the board's 6 (M3)
    private const int LinesBeyondScript = 2; // the count's line and the prompt
    private const string ControllerLine = "Drive controller ... found";

    private static readonly Place Controller = Chassis.Chassis.IsaPlace(ControllerConnector);
    private static readonly Place Graphics = Chassis.Chassis.IsaPlace(TestMachines.CardConnector);
    private static readonly Place Free = Chassis.Chassis.IsaPlace(FreeConnector);

    // The shipped machine with its cover off and the power off: the inside can be reached.
    private static Shop Open()
    {
        var shop = TestMachines.Open(ShopTests.Shipped());
        shop.Machine.OpenChassis();
        return shop;
    }

    private static void UndoControllerScrew(Shop shop) => shop.Machine.Chassis.BracketScrew(ControllerConnector).Hold(Hold);

    private static IPart OutOfController(Shop shop)
    {
        UndoControllerScrew(shop);
        Assert.Null(shop.Machine.Chassis.TakeOut(Controller, out var part));
        return part!;
    }

    [Fact]
    public void Two_parts_of_one_model_have_different_ids_and_the_shipped_machines_cards_each_have_their_own()
    {
        var ids = new UnitIds();
        Assert.NotEqual(Card.Working(ids.Next()).Unit, Card.Working(ids.Next()).Unit);
        var shop = Open();
        var graphics = shop.Machine.Chassis.Motherboard!.CardIn(TestMachines.CardConnector)!;
        var controller = shop.Machine.Chassis.Motherboard.CardIn(ControllerConnector)!;
        shop.Stock.TryTake();
        var bought = shop.RestPlace.Card!;
        Assert.Equal(CardsInPlay, new[] { graphics.Unit, controller.Unit, bought.Unit }.Distinct().Count());
        Assert.Equal(new UnitId(FirstId), new UnitIds(FirstId).Next());
    }

    [Fact]
    public void A_part_keeps_its_id_and_its_fault_when_it_is_moved_from_one_place_to_another()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var dead = chassis.Motherboard!.CardIn(TestMachines.CardConnector)!;
        shop.Machine.Unscrew();
        Assert.Null(chassis.TakeOut(Graphics, out var out1));
        Assert.Null(chassis.Fit(Free, out1!));
        var moved = Assert.IsType<Card>(chassis.Motherboard.CardIn(FreeConnector));
        Assert.Same(dead, moved);
        Assert.Equal(dead.Unit, moved.Unit);
        Assert.False(moved.IsWorking);
        Assert.Equal(Free, chassis.PlaceOf(moved));
    }

    [Fact]
    public void Two_parts_of_one_model_with_different_faults_keep_each_their_own_when_moved_in_turn_between_slots()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var dead = Assert.IsType<Card>(chassis.Motherboard!.CardIn(TestMachines.CardConnector));
        var other = new Card(CardKind.Vga, [new OtherFault()]) { Unit = TestMachines.NewUnit() };
        Assert.Equal(dead.ModelId, other.ModelId);
        Assert.Null(chassis.Fit(Free, other));
        shop.Machine.Unscrew();
        Assert.Null(chassis.TakeOut(Graphics, out var first));
        Assert.Null(chassis.TakeOut(Free, out var second));
        Assert.Null(chassis.Fit(Free, first!));
        Assert.Null(chassis.Fit(Graphics, second!));
        AssertHolds(shop, Free, dead);
        AssertHolds(shop, Graphics, other);
        Assert.Null(chassis.TakeOut(Free, out first));
        Assert.Null(chassis.TakeOut(Graphics, out second));
        Assert.Null(chassis.Fit(Graphics, first!));
        Assert.Null(chassis.Fit(Free, second!));
        AssertHolds(shop, Graphics, dead);
        AssertHolds(shop, Free, other);
    }

    // The part at the place is the very one, found by its id, with its own faults.
    private static void AssertHolds(Shop shop, Place place, Card expected)
    {
        var found = Assert.IsType<Card>(shop.Machine.Chassis.PartAt(place));
        Assert.Equal(expected.Unit, found.Unit);
        Assert.Same(expected, found);
        Assert.Equal(expected.Faults, found.Faults);
        Assert.Equal(place, shop.Machine.Chassis.PlaceOf(found));
    }

    [Fact]
    public void A_card_moved_to_a_connector_the_machine_had_no_card_in_is_not_held_until_its_new_bracket_screw_is_in_and_comes_out_only_once_that_is_undone()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.Unscrew();
        Assert.Null(chassis.TakeOut(Graphics, out var card));
        Assert.Throws<ArgumentException>(() => chassis.BracketScrew(FreeConnector));
        Assert.Null(chassis.Fit(Free, card!));
        var screw = chassis.BracketScrew(FreeConnector);
        Assert.True(screw.IsOut);
        Assert.Equal(ShippedBracketScrews, chassis.BracketScrewCount);
        screw.Refit(Hold);
        Assert.False(screw.IsOut);
        Assert.Equal(Refusal.BracketScrewIn, chassis.TakeOut(Free, out _));
        screw.Hold(Hold);
        Assert.Null(chassis.TakeOut(Free, out var again));
        Assert.Same(card, again);
        Assert.Null(chassis.Motherboard!.CardIn(FreeConnector));
        Assert.Null(chassis.Fit(Free, card!));
        Assert.Same(screw, chassis.BracketScrew(FreeConnector));
    }

    [Fact]
    public void A_card_in_another_connector_left_unscrewed_is_left_undone_at_hand_back_and_screwed_in_is_not_and_an_empty_connector_it_left_counts_for_nothing()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var spare = Card.Working(TestMachines.NewUnit());
        Assert.Null(chassis.Fit(Free, spare));
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.False(chassis.PartsHeld);
        Assert.Contains(chassis.BracketScrew(FreeConnector), chassis.Screws);
        chassis.BracketScrew(FreeConnector).Refit(Hold);
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        chassis.BracketScrew(FreeConnector).Hold(Hold);
        Assert.Null(chassis.TakeOut(Free, out _));
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.DoesNotContain(chassis.BracketScrew(FreeConnector), chassis.Screws);
        Assert.Equal(ShippedScrews, chassis.Screws.Count);
    }

    [Fact]
    public void The_saved_shape_of_a_part_gives_back_its_id_and_faults_through_the_serialiser()
    {
        var shop = Open();
        foreach (var part in new IPart[] { shop.Machine.CardIn(TestMachines.CardConnector)!, shop.Machine.CardIn(ControllerConnector)!, Card.Working(TestMachines.NewUnit()) })
        {
            var json = JsonSerializer.Serialize(PartShape.Of(part));
            var back = JsonSerializer.Deserialize<PartShape>(json)!.ToPart();
            Assert.Equal(part.Unit, back.Unit);
            Assert.Equal(part.ModelId, back.ModelId);
            Assert.Equal(part.GetType(), back.GetType());
            Assert.Equal(part is Card a ? a.Faults.Count : 0, back is Card b ? b.Faults.Count : 0);
            Assert.Equal(part is Card { LooksBurnt: true }, back is Card { LooksBurnt: true });
        }
    }

    [Fact]
    public void A_shape_of_a_part_the_game_cannot_save_or_load_is_refused()
    {
        Assert.Throws<ArgumentException>(() => PartShape.Of(new LooseDisk()));
        Assert.Throws<ArgumentNullException>(() => PartShape.Of(null!));
        Assert.Throws<InvalidOperationException>(() => new PartShape { Unit = 1, Model = "base/power-supply/abc1" }.ToPart());
        Assert.Throws<InvalidOperationException>(() => new PartShape { Unit = 1, Model = "base/graphics-card/vga16", Faults = ["no-such-fault"] }.ToPart());
        Assert.Equal("dead-card", CardFaults.IdOf(new DeadCardFault()));
        Assert.Throws<ArgumentException>(() => CardFaults.IdOf(new OtherFault()));
    }

    [Fact]
    public void The_text_a_player_reads_for_a_part_has_its_place_and_kind_and_never_its_id()
    {
        var shop = Open();
        var graphics = shop.Machine.CardIn(TestMachines.CardConnector)!;
        var controller = shop.Machine.CardIn(ControllerConnector)!;
        Assert.Equal("the graphics card in slot 1", PartName.In(graphics, Graphics));
        Assert.Equal("the drive controller in slot 3", PartName.In(controller, Controller));
        Assert.Equal("the drive controller", PartName.Of(controller));
        Assert.Equal("bay 525 upper", PartName.PlaceWords(new Place(DriveBayTakes, DriveBay)));
        Assert.Equal("slot", PartName.PlaceWords(new Place(Motherboard.IsaTakes, "slot.isa")));
        var unit = Card.Working(TestMachines.NewUnit());
        var number = unit.Unit.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.DoesNotContain(number, PartName.In(unit, Graphics), StringComparison.Ordinal);
        Assert.DoesNotContain(number, PartName.Of(unit), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DriveBayTakes, false)]
    [InlineData("fan", false)]
    [InlineData(Motherboard.IsaTakes, true)]
    public void A_part_goes_only_in_a_slot_of_the_kind_it_fits(string slotTakes, bool fits)
    {
        var card = Card.Working(TestMachines.NewUnit());
        Assert.Equal(fits, SlotFit.Refusal(slotTakes, card.ModelId, card.Fits) is null);
        var shop = Open();
        var refusal = shop.Machine.Chassis.Fit(new Place(slotTakes, FreeConnector), card);
        Assert.Equal(fits ? null : Refusal.WrongKind, refusal);
    }

    [Fact]
    public void A_refusal_by_kind_names_the_part_and_the_slot_s_kind()
    {
        Assert.Contains("base/graphics-card/vga16 fits 'isa'", SlotFit.Refusal("fan", "base/graphics-card/vga16", "isa")!, StringComparison.Ordinal);
        Assert.Contains("fits no slot", SlotFit.Refusal("isa", "base/x/y", null)!, StringComparison.Ordinal);
    }

    [Fact]
    public void A_card_dropped_on_a_drive_bay_is_refused_with_its_reason_and_the_bay_is_as_it_was_and_the_card_stays_in_the_hand()
    {
        var shop = Open();
        var carry = new PartCarry(shop);
        shop.Stock.TryTake();
        Assert.Null(carry.TryLiftFromRest());
        var result = carry.Drop(CarryTarget.Slot, new Place(DriveBayTakes, DriveBay));
        Assert.Equal(Refusal.WrongKind, result.Refusal);
        Assert.Equal(CarryPlace.Hand, result.Now);
        Assert.NotNull(carry.Carried);
        Assert.Contains("kind of slot", Refusal.WrongKind.Reason(), StringComparison.Ordinal);
        Assert.Null(shop.Machine.CardIn(FreeConnector));
    }

    [Fact]
    public void The_controller_card_is_held_by_its_bracket_screw_and_comes_out_once_the_screw_is_undone()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.Equal(Refusal.BracketScrewIn, chassis.TakeOut(Controller, out var held));
        Assert.Null(held);
        Assert.NotNull(shop.Machine.CardIn(ControllerConnector));
        UndoControllerScrew(shop);
        Assert.Null(chassis.TakeOut(Controller, out var part));
        Assert.IsType<DriveControllerCard>(part);
        Assert.Null(shop.Machine.CardIn(ControllerConnector));
        Assert.Null(chassis.PlaceOf(part!));
    }

    [Fact]
    public void Taking_a_part_out_or_fitting_it_is_refused_with_the_cover_on_or_the_power_on_and_allowed_with_them_off()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        UndoControllerScrew(shop);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.TakeOut(Controller, out _));
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.TakeOut(Controller, out _));
        shop.Machine.PowerOff();
        Assert.Null(chassis.TakeOut(Controller, out var part));
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.Fit(Controller, part!));
        shop.Machine.PowerOff();
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.Fit(Controller, part!));
        shop.Machine.OpenChassis();
        Assert.Null(chassis.Fit(Controller, part!));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Controller, part!));
        Assert.Equal(Controller, chassis.PlaceOf(part!));
    }

    [Fact]
    public void Doing_the_screw_up_holds_the_refitted_controller_card_again()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var part = OutOfController(shop);
        Assert.Null(chassis.Fit(Controller, part));
        chassis.BracketScrew(ControllerConnector).Refit(Hold);
        Assert.Equal(Refusal.BracketScrewIn, chassis.TakeOut(Controller, out _));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(new Place(Motherboard.IsaTakes, "slot.isa.4"), out _));
    }

    [Fact]
    public void A_chassis_with_no_motherboard_has_no_place_for_a_card_and_says_so()
    {
        var bare = TestMachines.NoBoardChassis();
        bare.DragCover(bare.Cover.Travel);
        Assert.Equal(Refusal.NoMotherboard, bare.TakeOut(Controller, out _));
        Assert.Equal(Refusal.NoMotherboard, bare.Fit(Controller, Card.Working(TestMachines.NewUnit())));
        Assert.Null(bare.PlaceOf(Card.Working(TestMachines.NewUnit())));
        Assert.Throws<ArgumentNullException>(() => bare.PlaceOf(null!));
        Assert.Throws<ArgumentNullException>(() => bare.Fit(Controller, null!));
        Assert.Throws<ArgumentException>(() => Chassis.Chassis.IsaPlace(string.Empty));
    }

    [Fact]
    public void A_part_that_is_not_a_card_is_refused_for_a_card_slot_whatever_it_says_it_fits()
    {
        var shop = Open();
        Assert.Equal(Refusal.WrongKind, shop.Machine.Chassis.Fit(Free, new LooseDisk { FitsKind = Motherboard.IsaTakes }));
    }

    [Fact]
    public void A_missing_controller_card_drops_its_start_up_line_and_the_other_lines_stay()
    {
        var shop = Open();
        var board = shop.Machine.Chassis.Motherboard!;
        var screen = new PostScreen(shop.Data.Post, () => board.HasDriveController);
        var seconds = shop.Data.Post.CountSeconds + (shop.Data.Post.LineSeconds * (shop.Data.Post.Lines.Count + LinesBeyondScript));
        var with = screen.LinesAt(seconds);
        Assert.Contains(ControllerLine, with);
        var part = OutOfController(shop);
        var without = new PostScreen(shop.Data.Post, () => board.HasDriveController).LinesAt(seconds);
        Assert.DoesNotContain(ControllerLine, without);
        Assert.Equal(with.Where(line => line != ControllerLine), without);
        Assert.Null(shop.Machine.Chassis.Fit(Controller, part));
        Assert.Contains(ControllerLine, screen.LinesAt(seconds));
    }

    [Fact]
    public void Without_the_controller_line_the_disk_led_follows_the_disk_line_one_place_earlier()
    {
        var shop = Open();
        var script = shop.Data.Post;
        var disk = script.DiskLineIndex!.Value;
        Assert.True(script.ControllerLineIndex < disk);
        var missing = new PostScreen(script, () => false);
        var fitted = new PostScreen(script, () => true);
        var diskLineAppears = script.CountSeconds + ((disk + 1) * script.LineSeconds);
        Assert.True(fitted.DiskLedLitAt(diskLineAppears));
        Assert.False(fitted.DiskLedLitAt(diskLineAppears - script.LineSeconds));
        Assert.True(missing.DiskLedLitAt(diskLineAppears - script.LineSeconds));
        Assert.Equal(fitted.Rows - 1, missing.Rows);
    }

    [Fact]
    public void A_machine_handed_back_without_its_controller_card_or_with_it_loose_is_left_undone_and_with_every_card_held_is_not()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        UndoControllerScrew(shop);
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.Equal(HandBackProblem.LeftUndone, CriterionCheck.CardSecure.Problem());
        Assert.Null(chassis.TakeOut(Controller, out var part));
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.Null(chassis.Fit(Controller, part!));
        chassis.BracketScrew(ControllerConnector).Refit(Hold);
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
    }

    [Fact]
    public void Where_a_part_is_comes_from_the_chassis_and_the_board_alone_and_no_other_core_type_holds_a_place()
    {
        var holders = typeof(Chassis.Chassis).Assembly.GetTypes()
            .Where(type => type != typeof(PartCarry) && type != typeof(PartsBox) && !type.IsNested) // the bin's label says where a part was, for its list; the owners say where it is
            .Where(type => type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly).Any(field => field.FieldType.IsAssignableTo(typeof(Place)) || (field.FieldType.IsGenericType && field.FieldType.GetGenericArguments().Contains(typeof(Place)))))
            .Select(type => type.Name);
        Assert.Empty(holders);
        var shop = Open();
        var part = OutOfController(shop);
        Assert.Null(shop.Machine.Chassis.PlaceOf(part));
        Assert.Null(shop.Machine.Chassis.Fit(Free, part));
        Assert.Equal(Free, shop.Machine.Chassis.PlaceOf(part));
    }

    [Fact]
    public void The_bracket_screws_are_the_chassis_s_one_for_each_card_the_machine_came_with()
    {
        var shop = Open();
        Assert.Equal(ShippedBracketScrews, shop.Machine.Chassis.BracketScrewCount);
        Assert.Equal(ShippedScrews, shop.Machine.Chassis.Screws.Count);
    }

    private sealed class LooseDisk : IPart
    {
        public string? FitsKind { get; init; } = "drive-3.5";

        public UnitId Unit { get; } = TestMachines.NewUnit();

        public string ModelId => "base/hard-disk/hd40";

        public string? Fits => FitsKind;
    }

    private sealed class OtherFault : CardFault
    {
        public override PcShop.Domain.Bios.StageAnswer Apply(PcShop.Domain.Bios.StageAnswer healthy) => healthy;
    }
}
