using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Chassis;
using PcShop.Core.Checks;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Domain.Parts;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

// Change 0036, milestone 3: the power supply, the motherboard and the case come out and go back like the other parts; the empty desk takes the case first; a machine is rebuilt from the bin
// by hand, in a valid order; a job can start taken apart; the bin's list names each part by kind and where it was.
public class RebuildTests
{
    private const double Hold = ScrewState.DefaultHoldSeconds;
    private const int SupplyScrews = 4;
    private const int BoardScrews = 6;
    private const int PartsInTheMachine = 8; // the two cards, the disk, the cage, the floppy drive, the supply, the board and the case
    private const double StartUpSeconds = 5;
    private const int ShippedCardScrews = 2;
    private const int FitCallsInCarry = 1; // the drop on the slot: a refused part stays in the hand, so there is no put back
    private const int DiskIndexInTheBin = 2; // taken out third: after the two cards
    private const int DriveScrews = 6; // the cage, the disk and the floppy drive, two each
    private const int AllScrews = TestMachines.ShippedCoverScrews + ShippedCardScrews + DriveScrews + SupplyScrews + BoardScrews;

    private static readonly Place Supply = Chassis.Chassis.SupplyPlace;
    private static readonly Place Board = Chassis.Chassis.BoardPlace;
    private static readonly Place Desk = Chassis.Chassis.DeskPlace;
    private static readonly Place Graphics = Chassis.Chassis.IsaPlace("slot.isa.1");
    private static readonly Place Controller = Chassis.Chassis.IsaPlace("slot.isa.3");
    private static readonly Place Cage = new("drive-5.25", "slot.bay_525_upper");
    private static readonly Place Disk = new("drive-3.5", "slot.drive_35", "slot.bay_525_upper");
    private static readonly Place Floppy = new("drive-3.5", "slot.bay_35");

    // The order a player can take the machine apart in: cards, the disk then the cage, the floppy drive, the supply, then the board.
    private static readonly Place[] StripOrder = [Graphics, Controller, Disk, Cage, Floppy, Supply, Board];

    // The order a player can build it again in, after the case is on the desk: the board, the supply, the cage, its disk, the floppy drive, the cards.
    private static readonly Place[] BuildOrder = [Board, Supply, Cage, Disk, Floppy, Graphics, Controller];

    private static Shop Open() => TestMachines.Open(ShopTests.Shipped());

    private static Shop OpenApart() => TestMachines.OpenApart();

    private static IReadOnlyList<ScrewState> ScrewsAt(Chassis.Chassis chassis, Place place) =>
        place.Takes == Motherboard.IsaTakes ? [chassis.BracketScrew(place.Point)] : chassis.ScrewsOf(place);

    private static void Unscrew(Chassis.Chassis chassis, Place place)
    {
        foreach (var screw in ScrewsAt(chassis, place))
        {
            screw.Hold(Hold);
        }
    }

    private static void Screw(Chassis.Chassis chassis, Place place)
    {
        foreach (var screw in ScrewsAt(chassis, place))
        {
            screw.Refit(Hold);
        }
    }

    private static IPart Out(Shop shop, Place place)
    {
        Unscrew(shop.Machine.Chassis, place);
        Assert.Null(shop.Machine.Chassis.TakeOut(place, out var part));
        return part!;
    }

    private static Dictionary<Place, IPart> TakeEverythingOut(Shop shop)
    {
        shop.Machine.OpenChassis();
        var taken = new Dictionary<Place, IPart>();
        foreach (var place in StripOrder)
        {
            taken[place] = Out(shop, place);
        }

        return taken;
    }

    [Fact]
    public void The_shipped_parts_data_gives_the_supply_and_the_board_their_screws_the_board_what_is_in_its_way_and_the_case_the_desk()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.Equal(SupplyScrews, chassis.ScrewsOf(Supply).Count);
        Assert.Equal(BoardScrews, chassis.ScrewsOf(Board).Count);
        Assert.Equal(AllScrews, chassis.Screws.Count);
        Assert.Contains("isa", TestParts.Catalogue.Find("base/motherboard/mb386").Value.WayKinds);
        Assert.Empty(TestParts.Catalogue.Find("base/power-supply/abc1").Value.WayKinds);
        Assert.Equal(Desk.Takes, chassis.Fits);
        Assert.Equal("power-supply", chassis.PowerSupply!.Fits);
        Assert.Equal("motherboard", chassis.Motherboard!.Fits);
        Assert.Equal(Supply, chassis.PlaceOf(chassis.PowerSupply));
        Assert.Equal(Board, chassis.PlaceOf(chassis.Motherboard));
        Assert.Equal(Desk, chassis.PlaceOf(chassis));
        Assert.Same(chassis, chassis.PartAt(Desk));
        Assert.True(chassis.IsFitted(chassis.Unit));
        Assert.Equal(StripOrder.Length, chassis.FittedPlaces().Count());
        Assert.Equal(PartsInTheMachine, StripOrder.Length + 1);
        Assert.Throws<ArgumentException>(() => chassis.AddInTheWay(Board, ["isa"]));
        chassis.AddInTheWay(Cage, []);
    }

    [Fact]
    public void The_supply_is_held_by_its_screws_comes_out_once_all_are_out_and_doing_them_up_holds_it_again()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.OpenChassis();
        var screws = chassis.ScrewsOf(Supply);
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Supply, out var held));
        Assert.Null(held);
        screws[0].Hold(Hold);
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Supply, out _));
        Unscrew(chassis, Supply);
        var supply = chassis.PowerSupply;
        Assert.Null(chassis.TakeOut(Supply, out var part));
        Assert.Same(supply, part);
        Assert.Null(chassis.PowerSupply);
        Assert.Null(chassis.PartAt(Supply));
        Assert.Null(chassis.PlaceOf(part!));
        Assert.False(chassis.IsFitted(part!.Unit));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(Supply, out _));
        Assert.Null(chassis.Fit(Supply, part));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Supply, part));
        Assert.Same(supply, chassis.PowerSupply);
        Assert.All(screws, screw => screw.Refit(Hold));
        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Supply, out _));
    }

    [Fact]
    public void The_supply_is_refused_with_the_cover_on_or_the_power_on_and_allowed_with_them_off()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.OpenChassis();
        Unscrew(chassis, Supply);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.TakeOut(Supply, out _));
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.TakeOut(Supply, out _));
        shop.Machine.PowerOff();
        Assert.Null(chassis.TakeOut(Supply, out var part));
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.Fit(Supply, part!));
    }

    [Fact]
    public void The_board_is_held_by_every_other_part_still_fitted_and_then_by_its_screws()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.OpenChassis();
        Unscrew(chassis, Board);
        foreach (var place in StripOrder.Where(place => place != Board))
        {
            Assert.Equal(Refusal.InTheWay, chassis.TakeOut(Board, out var held));
            Assert.Null(held);
            Out(shop, place);
        }

        foreach (var screw in chassis.ScrewsOf(Board))
        {
            screw.Refit(Hold);
        }

        Assert.Equal(Refusal.ScrewIn, chassis.TakeOut(Board, out _));
        Unscrew(chassis, Board);
        var board = chassis.Motherboard;
        Assert.Null(chassis.TakeOut(Board, out var part));
        Assert.Same(board, part);
        Assert.Null(chassis.Motherboard);
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(Board, out _));
        Assert.Equal("another part is in the way: take it out first", Refusal.InTheWay.Reason());
        Assert.Null(chassis.Fit(Board, part!));
        Assert.Same(board, chassis.Motherboard);
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Board, part!));
    }

    [Fact]
    public void The_board_is_refused_with_the_cover_on_or_the_power_on_and_fitting_it_with_the_power_on_is_refused()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.OpenChassis();
        shop.Machine.PowerOn();
        Assert.Equal(Refusal.PowerMustBeOff, chassis.TakeOut(Board, out _));
        shop.Machine.PowerOff();
        var taken = TakeEverythingOut(shop);
        shop.Machine.CloseChassis();
        Assert.Equal(Refusal.CoverMustBeOff, chassis.Fit(Board, taken[Board]));
        shop.Machine.OpenChassis();
        Assert.Null(chassis.Fit(Supply, taken[Supply]));
        shop.Machine.PowerOn();
        Assert.True(shop.Machine.IsPoweredOn);
        Assert.Equal(Refusal.PowerMustBeOff, chassis.Fit(Board, taken[Board]));
        Assert.Null(chassis.Motherboard);
    }

    [Fact]
    public void The_machine_is_dead_with_no_supply_and_has_no_picture_with_no_board()
    {
        var shop = Open();
        var machine = shop.Machine;
        var taken = TakeEverythingOut(shop);
        machine.PowerOn();
        Assert.False(machine.IsPoweredOn);
        Assert.Null(machine.PowerSupply);
        Assert.Null(machine.Chassis.Fit(Supply, taken[Supply]));
        machine.PowerOn();
        Assert.True(machine.IsPoweredOn);
        machine.Advance(StartUpSeconds);
        Assert.Null(machine.Chassis.Motherboard);
        Assert.False(machine.HasPicture);
        Assert.False(machine.BootedSinceChange);
        Assert.False(machine.Chassis.PartsHeld);
    }

    [Theory]
    [InlineData("cpu-socket", "slot.cpu")]
    [InlineData("memory-30pin", "slot.memory.1")]
    [InlineData("fan", "slot.fan")]
    public void The_cpu_the_memory_and_the_fan_are_refused_for_take_out_and_fitting_with_a_reason_and_stay_on_their_parent(string takes, string point)
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        shop.Machine.OpenChassis();
        var place = new Place(takes, point);
        Assert.Equal(Refusal.StaysOnParent, chassis.TakeOut(place, out var part));
        Assert.Null(part);
        Assert.Equal(Refusal.WrongKind, chassis.Fit(place, Card.Working(TestMachines.NewUnit())));
        Assert.Equal("that part stays where it is fitted", Refusal.StaysOnParent.Reason());
        Assert.NotNull(chassis.Motherboard!.PartIn("slot.cpu"));
        Assert.NotNull(chassis.Motherboard.PartIn("slot.memory.1"));
        Assert.NotNull(chassis.PowerSupply!.FanId);
    }

    [Theory]
    [InlineData("cpu-socket", "slot.cpu")]
    [InlineData("memory-30pin", "slot.memory.1")]
    [InlineData("fan", "slot.fan")]
    public void A_part_of_another_kind_let_go_on_a_socket_is_refused_as_the_wrong_kind_and_the_carry_leaves_it_in_the_hand(string takes, string point)
    {
        var shop = Open();
        shop.Machine.OpenChassis();
        var place = new Place(takes, point);
        foreach (var from in new[] { Controller, Floppy, Disk })
        {
            var carry = new PartCarry(shop);
            Unscrew(shop.Machine.Chassis, from);
            Assert.Null(carry.TryLiftFromMachine(from));
            var result = carry.Drop(CarryDrop.Choose(false, false, 0), place);
            Assert.Equal(CarryPlace.Hand, result.Now);
            Assert.Equal(Refusal.WrongKind, result.Refusal);
            Assert.NotNull(carry.Carried);
            Assert.Null(carry.Drop(CarryTarget.Box, place).Refusal);
        }
    }

    [Theory]
    [InlineData(0)] // the power supply
    [InlineData(1)] // the motherboard
    public void A_machine_handed_back_with_the_supply_or_the_board_loose_or_missing_is_left_undone_and_with_it_held_is_not(int which)
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var place = which == 0 ? Supply : Board;
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        ScrewsAt(chassis, place)[0].Hold(Hold);
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        ScrewsAt(chassis, place)[0].Refit(Hold);
        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
        var stripped = StripOrder.Take(Array.IndexOf(StripOrder, place) + 1).ToArray();
        shop.Machine.OpenChassis();
        var taken = stripped.ToDictionary(each => each, each => Out(shop, each));
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.Equal(HandBackProblem.LeftUndone, CriterionCheck.CardSecure.Problem());
        foreach (var each in BuildOrder.Where(taken.ContainsKey))
        {
            Assert.Null(chassis.Fit(each, taken[each]));
            Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
            Screw(chassis, each);
        }

        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
    }

    [Fact]
    public void A_machine_handed_back_with_the_case_off_the_desk_is_left_undone_until_it_is_back_with_its_parts()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        var taken = TakeEverythingOut(shop);
        Assert.Null(chassis.TakeOut(Desk, out _));
        Assert.False(chassis.IsOnDesk);
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        Assert.Equal(HandBackProblem.LeftUndone, CriterionCheck.CardSecure.Problem());
        Assert.Null(chassis.Fit(Desk, chassis));
        Assert.False(HandBackFacts.From(shop.Machine).CardSecure);
        foreach (var place in BuildOrder)
        {
            Assert.Null(chassis.Fit(place, taken[place]));
            Screw(chassis, place);
        }

        Assert.True(HandBackFacts.From(shop.Machine).CardSecure);
    }

    [Fact]
    public void The_case_comes_off_the_desk_only_when_empty_and_nothing_fits_before_it_is_back()
    {
        var shop = Open();
        var chassis = shop.Machine.Chassis;
        Assert.Equal(Refusal.CoverMustBeOff, chassis.TakeOut(Desk, out _));
        shop.Machine.OpenChassis();
        Assert.Equal(Refusal.InTheWay, chassis.TakeOut(Desk, out var held));
        Assert.Null(held);
        var taken = TakeEverythingOut(shop);
        Assert.Null(chassis.TakeOut(Desk, out var part));
        Assert.Same(chassis, part);
        Assert.False(chassis.IsOnDesk);
        Assert.Null(chassis.PartAt(Desk));
        Assert.Null(chassis.PlaceOf(chassis));
        Assert.False(chassis.IsFitted(chassis.Unit));
        Assert.Equal(Refusal.SlotEmpty, chassis.TakeOut(Desk, out _));
        Assert.Equal(Refusal.NoCase, chassis.TakeOut(Graphics, out _));
        foreach (var (place, taken1) in taken)
        {
            Assert.Equal(Refusal.NoCase, chassis.Fit(place, taken1));
        }

        Assert.Equal(Refusal.WrongKind, chassis.Fit(Desk, taken[Graphics]));
        Assert.Equal(Refusal.WrongKind, chassis.Fit(Desk, taken[Board]));
        Assert.Null(chassis.Fit(Desk, chassis));
        Assert.Equal(Refusal.SlotTaken, chassis.Fit(Desk, chassis));
        Assert.True(chassis.IsOnDesk);
        Assert.Equal("there is no case on the desk: put the case on it first", Refusal.NoCase.Reason());
        Assert.Null(chassis.Fit(Board, taken[Board]));
    }

    [Fact]
    public void A_job_that_starts_taken_apart_has_an_empty_desk_every_part_in_the_bin_and_every_screw_out()
    {
        var shop = OpenApart();
        var chassis = shop.Machine.Chassis;
        Assert.False(chassis.IsOnDesk);
        Assert.Equal(PartsInTheMachine, shop.Box.Count);
        Assert.Empty(chassis.FittedPlaces());
        Assert.All(chassis.Screws, screw => Assert.True(screw.IsOut));
        Assert.False(chassis.PartsHeld);
        Assert.Null(chassis.PowerSupply);
        Assert.Null(chassis.Motherboard);
        Assert.Equal(PartsInTheMachine, Enumerable.Range(0, shop.Box.Count).Select(index => shop.Box.At(index).Unit).Distinct().Count());
        Assert.Contains(Enumerable.Range(0, shop.Box.Count).Select(index => shop.Box.At(index)), part => part.Unit == chassis.Unit);
        Assert.True(shop.Data.Machine.StartsApart);
        Assert.False(Open().Data.Machine.StartsApart);
    }

    [Fact]
    public void A_machine_rebuilt_from_the_bin_by_the_players_drops_in_a_valid_order_ends_where_it_began_and_boots_as_it_did()
    {
        var original = Open();
        var places = new Dictionary<string, Place> { [original.Machine.Chassis.ModelId] = Desk };
        foreach (var place in original.Machine.Chassis.FittedPlaces())
        {
            places[original.Machine.Chassis.PartAt(place)!.ModelId] = place;
        }

        original.Machine.PowerOn();
        original.Machine.Advance(StartUpSeconds);

        var shop = OpenApart();
        var chassis = shop.Machine.Chassis;
        var carry = new PartCarry(shop);
        UnitId Find(string modelId) => Enumerable.Range(0, shop.Box.Count).Select(index => shop.Box.At(index)).Single(part => part.ModelId == modelId).Unit;
        CarryResult Drop(string modelId, Place place)
        {
            Assert.Null(carry.TryLiftFromBox(Find(modelId)));
            var result = carry.Drop(CarryTarget.Slot, place);
            if (result.Now == CarryPlace.Hand)
            {
                // a refused part stays in the hand: put it into the bin to take the next
                carry.Drop(CarryTarget.Box, place);
            }

            return result;
        }

        // nothing fits before the case: the board is refused and stays in the hand; put in the bin it keeps its label
        var board = places.Single(entry => entry.Value == Board).Key;
        var refused = Drop(board, Board);
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.NoCase), refused);
        Assert.Equal(Board, shop.Box.WasIn(Find(board)));
        Assert.Equal(new CarryResult(CarryPlace.Slot, null), Drop(chassis.ModelId, Desk));
        Assert.Equal(PartsInTheMachine - 1, shop.Box.Count);

        // a card dropped on the supply's slot is the wrong kind of slot
        var graphics = places.Single(entry => entry.Value == Graphics).Key;
        Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.WrongKind), Drop(graphics, Supply));

        // the cover is still off: the case came back as it went out. Parts go in, each where it was, in a valid order.
        foreach (var place in BuildOrder)
        {
            var model = places.Single(entry => entry.Value == place).Key;
            if (place == Cage)
            {
                // the disk has no cage to go in yet
                Assert.Equal(new CarryResult(CarryPlace.Hand, Refusal.NoHolder), Drop(places.Single(entry => entry.Value == Disk).Key, Disk));
            }

            Assert.Null(Drop(model, place).Refusal);
            Assert.Equal(place, chassis.PlaceOf(chassis.PartAt(place)!));
        }

        Assert.Equal(0, shop.Box.Count);
        Assert.False(chassis.PartsHeld);
        foreach (var place in BuildOrder)
        {
            Screw(chassis, place);
        }

        shop.Machine.CloseChassis();
        Assert.True(chassis.PartsHeld);
        Assert.True(chassis.AllScrewsIn);
        shop.Machine.PowerOn();
        shop.Machine.Advance(StartUpSeconds);
        Assert.Equal(original.Machine.ShowedPictureSinceChange, shop.Machine.ShowedPictureSinceChange);
        Assert.Equal(original.Machine.BootedSinceChange, shop.Machine.BootedSinceChange);
        Assert.Equal(original.Machine.IsPoweredOn, shop.Machine.IsPoweredOn);
        Assert.Equal(places.Count, chassis.FittedPlaces().Count() + 1);

        // the machine check, run on the machine as it was rebuilt, finds what it finds on the one that came in
        var conditions = MachineConditions.Standard(MachineRules.Parse(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "machine_rules.json"))).Value, TestParts.ShippedModel, TestParts.Ranges);
        var cameIn = MachineTree.Of(original.Machine.Chassis, TestParts.Catalogue)!.Problems(conditions);
        Assert.Equal(cameIn.Select(problem => problem.ToString()), MachineTree.Of(chassis, TestParts.Catalogue)!.Problems(conditions).Select(problem => problem.ToString()));
        Assert.DoesNotContain(cameIn, problem => problem.Severity == Severity.Error);
    }

    [Fact]
    public void The_bin_s_rows_name_each_part_by_its_kind_and_where_it_was_with_one_counted_row_for_the_loose_screws()
    {
        var shop = OpenApart();
        var rows = BinList.Rows(shop.Box, shop.Machine.Chassis);
        Assert.Equal(PartsInTheMachine + 1, rows.Count);
        Assert.Equal(
            [
                "graphics card (was in slot 1)",
                "drive controller (was in slot 3)",
                "hard disk (was in drive 35 of bay 525 upper)",
                "drive cage (was in bay 525 upper)",
                "floppy drive (was in bay 35)",
                "power supply (was in power supply)",
                "motherboard (was in motherboard)",
                "case (was on the desk)",
            ],
            rows.Take(PartsInTheMachine).Select(row => row.Text));
        Assert.All(rows.Take(PartsInTheMachine), row => Assert.Equal(1, row.Count));
        Assert.All(rows.Take(PartsInTheMachine), row => Assert.NotNull(row.Unit));
        var screws = rows[^1];
        Assert.Equal(new BinRow($"{AllScrews} loose screws", null, AllScrews), screws);
        Assert.Equal("hard disk", BinList.Label(shop.Box.At(DiskIndexInTheBin), null));
    }

    [Fact]
    public void A_single_loose_screw_is_named_in_the_singular_and_a_bin_with_no_screw_out_has_no_screw_row()
    {
        var shop = Open();
        Assert.Empty(BinList.Rows(shop.Box, shop.Machine.Chassis));
        shop.Machine.OpenChassis();
        var cover = shop.Machine.Chassis.CoverScrews;
        Assert.Equal(cover.Count, BinList.Rows(shop.Box, shop.Machine.Chassis).Single().Count);
        shop.Machine.CloseChassis();
        var card = shop.Machine.Chassis.BracketScrew(Graphics.Point);
        card.Hold(Hold);
        Assert.Equal(new BinRow("1 loose screw", null, 1), Assert.Single(BinList.Rows(shop.Box, shop.Machine.Chassis)));
    }

    [Fact]
    public void The_bin_remembers_where_a_part_was_until_it_is_taken_out_and_forgets_it_when_put_in_without_a_place()
    {
        var shop = Open();
        shop.Machine.OpenChassis();
        var part = Out(shop, Floppy);
        shop.Box.Put(part, Floppy);
        Assert.Equal(Floppy, shop.Box.WasIn(part.Unit));
        shop.Box.TakeById(part.Unit);
        Assert.Null(shop.Box.WasIn(part.Unit));
        shop.Box.Put(part, Floppy);
        shop.Box.TakeAt(0);
        shop.Box.Put(part);
        Assert.Null(shop.Box.WasIn(part.Unit));
        shop.Box.Put(part, Floppy);
        shop.Box.TakeAt(1);
        shop.Box.Put(part);
        Assert.Null(shop.Box.WasIn(part.Unit));
    }

    // R17: nothing fits a part by itself. The only calls that fit a part are the player's drop in PartCarry, and the machine's forwarding of it.
    [Fact]
    public void No_call_path_fits_a_part_except_the_player_s_drop()
    {
        var root = Path.Combine(ShopTests.RepoRoot(), "src");
        var calls = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => File.ReadLines(file).Any(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && (line.Contains(".Fit(", StringComparison.Ordinal) || line.Contains("TryFit(", StringComparison.Ordinal))))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(["Machine.cs", "PartCarry.cs"], calls);
        var carry = File.ReadAllText(Path.Combine(root, "Core", "Parts", "PartCarry.cs"));
        Assert.Equal(FitCallsInCarry, carry.Split(".Fit(").Length - 1);
    }
}
